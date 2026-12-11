using System;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Xunit;
using Engine = TabTabGo.Templating.OpenXml.SpreadSheet.TemplatingEngine;

namespace TabTabGo.Templating.OpenXml.Tests.SpreadSheet;

/// <summary>
/// A template file that lacks a part or an element the engine reads ended in a NullReferenceException on 8.0.5; from 8.0.6
/// it throws an InvalidOperationException naming what is missing (spec §12.28 D6).
/// </summary>
public sealed class TemplateStructureTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ttg-xlsx-" + Guid.NewGuid().ToString("N"));

    public TemplateStructureTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Render_ValidTemplate_Renders()
    {
        var path = Build(withTable: true);

        using var output = (Stream)new Engine().Render(path, new { Name = "n", Items = new[] { new { Name = "a" } } });

        Assert.True(output.Length > 0);
    }

    [Fact]
    public void Render_NoSharedStringTablePart_ThrowsInvalidOperationException()
    {
        var path = Build(mutate: (workbook, _) => workbook.DeletePart(workbook.SharedStringTablePart!));

        AssertMissing(path, "shared string table");
    }

    [Fact]
    public void Render_WorkbookWithoutSheets_ThrowsInvalidOperationException()
    {
        var path = Build(mutate: (workbook, _) => workbook.Workbook.RemoveAllChildren<Sheets>());

        AssertMissing(path, "sheets");
    }

    [Fact]
    public void Render_WorksheetWithoutSheetData_ThrowsInvalidOperationException()
    {
        var path = Build(mutate: (_, worksheet) => worksheet.Worksheet.RemoveAllChildren<SheetData>());

        AssertMissing(path, "sheetData");
    }

    [Fact]
    public void Render_SharedStringCellWithoutValue_ThrowsInvalidOperationException()
    {
        var path = Build(mutate: (_, worksheet) => worksheet.Worksheet.Descendants<Cell>().First().CellValue = null);

        AssertMissing(path, "A1");
    }

    [Fact]
    public void Render_EmptyMacro_ThrowsInvalidOperationException()
    {
        var path = Build(mutate: (workbook, _) =>
            workbook.SharedStringTablePart!.SharedStringTable.Elements<SharedStringItem>().First().Text!.Text = "{%%}");

        AssertMissing(path, "A1");
    }

    [Fact]
    public void Render_WorkbookWithoutCalculationProperties_ThrowsInvalidOperationException()
    {
        var path = Build(mutate: (workbook, _) => workbook.Workbook.RemoveAllChildren<CalculationProperties>());

        AssertMissing(path, "calcPr");
    }

    [Fact]
    public void Render_TableWithoutReference_ThrowsInvalidOperationException()
    {
        var path = Build(withTable: true, mutate: (_, worksheet) => worksheet.TableDefinitionParts.First().Table.Reference = null);

        AssertMissing(path, "ref");
    }

    [Fact]
    public void Render_TableSheetWithoutDimension_ThrowsInvalidOperationException()
    {
        var path = Build(withTable: true, mutate: (_, worksheet) => worksheet.Worksheet.RemoveAllChildren<SheetDimension>());

        AssertMissing(path, "dimension");
    }

    [Fact]
    public void Render_NoWorkbookPart_ThrowsInvalidOperationException()
    {
        var path = Path.Combine(_dir, Guid.NewGuid().ToString("N") + ".xlsx");
        using (var document = SpreadsheetDocument.Create(path, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = document.AddWorkbookPart();
            workbookPart.Workbook = new Workbook();
            document.DeletePart(workbookPart);
        }

        AssertMissing(path, "workbook");
    }

    [Fact]
    public void Render_EmptyWorkbookPart_ThrowsInvalidOperationException()
    {
        var path = Path.Combine(_dir, Guid.NewGuid().ToString("N") + ".xlsx");
        using (var document = SpreadsheetDocument.Create(path, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = document.AddWorkbookPart();
            workbookPart.AddNewPart<SharedStringTablePart>().SharedStringTable = new SharedStringTable(
                new SharedStringItem(new Text("{%Name%}")));
        }

        AssertMissing(path, "workbook");
    }

    [Fact]
    public void Render_EmptySharedStringTablePart_ThrowsInvalidOperationException()
    {
        var path = Build(mutate: (workbook, _) =>
        {
            workbook.DeletePart(workbook.SharedStringTablePart!);
            workbook.AddNewPart<SharedStringTablePart>();
        });

        AssertMissing(path, "shared string table");
    }

    [Fact]
    public void Render_EmptyWorksheetPart_ThrowsInvalidOperationException()
    {
        var path = Build(mutate: (workbook, _) =>
        {
            var empty = workbook.AddNewPart<WorksheetPart>();
            workbook.Workbook.GetFirstChild<Sheets>()!.GetFirstChild<Sheet>()!.Id = workbook.GetIdOfPart(empty);
        });

        AssertMissing(path, "worksheet");
    }

    [Fact]
    public void Render_EmptyTablePart_ThrowsInvalidOperationException()
    {
        var path = Build(withTable: true, mutate: (_, worksheet) =>
        {
            var tablePart = worksheet.TableDefinitionParts.First();
            var id = worksheet.GetIdOfPart(tablePart);
            worksheet.DeletePart(tablePart);
            worksheet.AddNewPart<TableDefinitionPart>(id);
        });

        AssertMissing(path, "table");
    }

    [Fact]
    public void Render_TableRowWithoutIndex_ThrowsInvalidOperationExceptionAsBefore()
    {
        // 8.0.5 already threw InvalidOperationException here (the SDK's implicit conversion of a null row index).
        var path = Build(withTable: true, mutate: (_, worksheet) => worksheet.Worksheet.Descendants<Row>().Last().RowIndex = null);

        Assert.Throws<InvalidOperationException>(() => new Engine().Render(path, new { Name = "n", Items = new[] { new { Name = "a" } } }));
    }

    [Fact]
    public void Render_TableCellWithoutReference_ThrowsArgumentNullExceptionAsBefore()
    {
        // 8.0.5 already threw ArgumentNullException here (Utility.GetColumnName passed the null reference to Regex.Match).
        var path = Build(withTable: true, mutate: (_, worksheet) => worksheet.Worksheet.Descendants<Cell>().Last().CellReference = null);

        Assert.Throws<ArgumentNullException>(() => new Engine().Render(path, new { Name = "n", Items = new[] { new { Name = "a" } } }));
    }

    private static void AssertMissing(string path, string expectedInMessage)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => new Engine().Render(path, new { Name = "n", Items = new[] { new { Name = "a" } } }));

        Assert.Contains(expectedInMessage, ex.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Builds a valid template: A1 holds the macro <c>{%Name%}</c>; with <paramref name="withTable"/> the sheet also holds a
    /// table A2:A3 whose template row A3 is <c>{%Items::Name%}</c>. <paramref name="mutate"/> then removes one piece.
    /// </summary>
    private string Build(bool withTable = false, Action<WorkbookPart, WorksheetPart>? mutate = null)
    {
        var path = Path.Combine(_dir, Guid.NewGuid().ToString("N") + ".xlsx");
        using var document = SpreadsheetDocument.Create(path, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook);
        var workbookPart = document.AddWorkbookPart();
        workbookPart.Workbook = new Workbook(new Sheets(), new CalculationProperties());
        workbookPart.AddNewPart<SharedStringTablePart>().SharedStringTable = new SharedStringTable(
            new SharedStringItem(new Text("{%Name%}")),
            new SharedStringItem(new Text("Header")),
            new SharedStringItem(new Text("{%Items::Name%}")));

        var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
        var sheetData = new SheetData(new Row(SharedCell("A1", 0)) { RowIndex = 1 });
        worksheetPart.Worksheet = new Worksheet(new SheetDimension { Reference = withTable ? "A1:A3" : "A1" }, sheetData);
        if (withTable)
        {
            sheetData.Append(new Row(SharedCell("A2", 1)) { RowIndex = 2 }, new Row(SharedCell("A3", 2)) { RowIndex = 3 });
            var tablePart = worksheetPart.AddNewPart<TableDefinitionPart>();
            tablePart.Table = new Table(
                new AutoFilter { Reference = "A2:A3" },
                new TableColumns(new TableColumn { Id = 1, Name = "Header" }) { Count = 1 })
            {
                Id = 1,
                Name = "Items",
                DisplayName = "Items",
                Reference = "A2:A3",
            };
            worksheetPart.Worksheet.Append(new TableParts(new TablePart { Id = worksheetPart.GetIdOfPart(tablePart) }) { Count = 1 });
        }

        workbookPart.Workbook.GetFirstChild<Sheets>()!.Append(
            new Sheet { Id = workbookPart.GetIdOfPart(worksheetPart), SheetId = 1, Name = "Data" });

        mutate?.Invoke(workbookPart, worksheetPart);
        return path;
    }

    private static Cell SharedCell(string reference, int index) =>
        new() { CellReference = reference, DataType = CellValues.SharedString, CellValue = new CellValue(index.ToString()) };
}
