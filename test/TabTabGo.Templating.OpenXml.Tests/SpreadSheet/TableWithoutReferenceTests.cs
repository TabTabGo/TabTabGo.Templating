using System.Globalization;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using TabTabGo.Templating.TestKit;
using Engine = TabTabGo.Templating.OpenXml.SpreadSheet.TemplatingEngine;

namespace TabTabGo.Templating.OpenXml.Tests.SpreadSheet;

/// <summary>
/// Spec §12.31 GAP B: a table that cannot be positioned (a row without a row index, a template cell without a cell reference, or
/// a cell without a reference in a row the table would move) is left as is, like a table template row without a row index; the
/// fixed cells are still rendered. On 10.0.0 each of these templates ended in a NullReferenceException.
/// </summary>
public sealed class TableWithoutReferenceTests : IDisposable
{
    private const string ItemsMacro = "{%$.items::n%}";

    private readonly TempDir _dir = new();

    public void Dispose() => _dir.Dispose();

    /// <summary>
    /// A1 holds a fixed macro; the table A3:B4 has the template row A4 (<c>{%$.items::n%}</c>) and B4 (static text); row 6 below the
    /// table holds a footer. <paramref name="mutate"/> then removes one reference from the saved file.
    /// </summary>
    private string Template(Action<SheetData> mutate)
    {
        var path = TemplateBuilder.Create().Sheet("S")
            .Text("A1", "{%$.title%}")
            .Text("A3", "Name").Text("B3", "Note")
            .Text("A4", ItemsMacro).Text("B4", "x")
            .Text("A6", "Footer")
            .Table("T", "A3:B4")
            .Save(_dir, Guid.NewGuid().ToString("N") + ".xlsx");

        using var document = SpreadsheetDocument.Open(path, true);
        mutate(document.WorkbookPart!.WorksheetParts.Single().Worksheet!.GetFirstChild<SheetData>()!);
        return path;
    }

    private static object Data(int itemCount) =>
        new { title = "T", items = Enumerable.Range(0, itemCount).Select(i => new { n = ((char)('a' + i)).ToString() }).ToArray() };

    private static byte[] Render(string path, object data)
    {
        using var result = (MemoryStream)new Engine().Render(path, data);
        var bytes = result.ToArray();
        XlsxGolden.AssertValid(bytes);
        return bytes;
    }

    private static Cell Cell(SheetData sheetData, string reference) =>
        sheetData.Descendants<Cell>().Single(c => c.CellReference?.Value == reference);

    private static string Text(byte[] workbook, string reference)
    {
        using var stream = new MemoryStream(workbook);
        using var document = SpreadsheetDocument.Open(stream, false);
        var cell = Cell(document.WorkbookPart!.WorksheetParts.Single().Worksheet!.GetFirstChild<SheetData>()!, reference);
        if (cell.DataType?.Value == CellValues.SharedString)
        {
            var index = int.Parse(cell.CellValue!.Text, CultureInfo.InvariantCulture);
            return document.WorkbookPart.SharedStringTablePart!.SharedStringTable!.Elements<SharedStringItem>().ElementAt(index).InnerText;
        }

        return cell.InlineString?.Text?.Text ?? cell.CellValue?.Text ?? string.Empty;
    }

    private static string TableRef(byte[] workbook)
    {
        using var stream = new MemoryStream(workbook);
        using var document = SpreadsheetDocument.Open(stream, false);
        return document.WorkbookPart!.WorksheetParts.Single().TableDefinitionParts.Single().Table!.Reference!.Value!;
    }

    private static void AssertTableLeftAndFixedCellsRendered(byte[] bytes)
    {
        Assert.Equal("T", Text(bytes, "A1"));
        Assert.Equal(ItemsMacro, Text(bytes, "A4"));
        Assert.Equal("A3:B4", TableRef(bytes));
    }

    [Fact]
    public void Render_TemplateCellWithoutReference_LeavesTableAndRendersFixedCells()
    {
        // RenderSession.cs:207 on 10.0.0 (BuildCell reads the template cell's reference)
        var path = Template(sheetData => Cell(sheetData, "B4").CellReference = null);

        var bytes = Render(path, Data(3));

        AssertTableLeftAndFixedCellsRendered(bytes);
    }

    [Fact]
    public void Render_RowWithoutIndexInSheetWithTable_LeavesTableAndRendersFixedCells()
    {
        // RenderSession.cs:148 on 10.0.0 (the rows below the template row are found by row index)
        var path = Template(sheetData => sheetData.Elements<Row>().Single(r => r.RowIndex?.Value == 6).RowIndex = null);

        var bytes = Render(path, Data(3));

        AssertTableLeftAndFixedCellsRendered(bytes);
    }

    [Fact]
    public void Render_CellWithoutReferenceBelowGrowingTable_LeavesTableAndRendersFixedCells()
    {
        // RenderSession.cs:270 on 10.0.0 (ShiftRow rewrites the references of the rows below a table that grows)
        var path = Template(sheetData => Cell(sheetData, "A6").CellReference = null);

        var bytes = Render(path, Data(3));

        AssertTableLeftAndFixedCellsRendered(bytes);
    }

    [Fact]
    public void Render_CellWithoutReferenceBelowTableThatDoesNotGrow_StillExpands()
    {
        // Rendered on 10.0.0 (no row moves, so the reference is never read); the GAP B check must not change it.
        var path = Template(sheetData => Cell(sheetData, "A6").CellReference = null);

        var bytes = Render(path, Data(1));

        Assert.Equal("T", Text(bytes, "A1"));
        Assert.Equal("a", Text(bytes, "A4"));
        Assert.Equal("x", Text(bytes, "B4"));
        Assert.Equal("A3:B4", TableRef(bytes));
    }
}
