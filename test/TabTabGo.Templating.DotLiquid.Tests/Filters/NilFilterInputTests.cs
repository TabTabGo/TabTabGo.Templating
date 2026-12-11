using Newtonsoft.Json.Linq;
using TabTabGo.Templating.Liquid.Filters;
using Xunit;

namespace TabTabGo.Templating.DotLiquid.Tests.Filters;

/// <summary>
/// Nil input to the JSON-path filters and to <c>SelectMany</c> ended in a NullReferenceException on 8.0.6, rendered as
/// "Liquid error: Object reference not set…". From 8.0.7 a nil input matches nothing (spec §12.31 E2 C and C′).
/// </summary>
[Collection("liquid-static")]
public class NilFilterInputTests
{
    [Fact]
    public void JSelectToken_NullInput_ReturnsNull()
    {
        Assert.Null(JObjectFilters.JSelectToken(null!, "$.a"));
    }

    [Fact]
    public void JSelectTokenByProperty_NullInput_ReturnsNull()
    {
        Assert.Null(JObjectFilters.JSelectTokenByProperty(null!, "a"));
    }

    [Fact]
    public void JSelectTokenValue_NullInput_ReturnsNull()
    {
        Assert.Null(JObjectFilters.JSelectTokenValue(null!, "$.a"));
    }

    [Fact]
    public void JSelectTokenValues_NullInput_ReturnsEmptyList()
    {
        Assert.Empty(JObjectFilters.JSelectTokenValues(null!, "$.a"));
    }

    [Fact]
    public void JSelectTokenValuesByProperty_NullInput_ReturnsEmptyList()
    {
        Assert.Empty(JObjectFilters.JSelectTokenValuesByProperty(null!, "$.", "a"));
    }

    [Fact]
    public void SelectMany_NullArray_ReturnsNull()
    {
        Assert.Null(CollectionFilters.SelectMany(null!, "x"));
    }

    [Theory]
    [InlineData("JSelectToken: '$.a'")]
    [InlineData("JSelectTokenByProperty: 'a'")]
    [InlineData("JSelectTokenValue: '$.a'")]
    [InlineData("JSelectTokenValues: '$.a'")]
    [InlineData("JSelectTokenValuesByProperty: '$.', 'a'")]
    [InlineData("SelectMany: 'x'")]
    public void RenderString_NilFilterInput_RendersEmpty(string filter)
    {
        var engine = new Liquid.TemplatingEngine();
        engine.Initialize();
        var data = JObject.Parse("""{ "nothing": null }""");

        var result = engine.RenderString("[{{ nothing | " + filter + " }}]", data);

        Assert.DoesNotContain("Liquid error", result);
        Assert.Equal("[]", result);
    }
}
