using System;
using Newtonsoft.Json.Linq;
using TabTabGo.Templating.TestKit;
using Xunit;

namespace TabTabGo.Templating.DotLiquid.Tests;

/// <summary>
/// Null inputs that ended in a NullReferenceException on 8.0.5 and have an explicit outcome from 8.0.6 (spec §12.28 D6).
/// </summary>
[Collection("liquid-static")]
public class EngineNullInputTests
{
    [Fact]
    public void Render_NullSourceData_ThrowsArgumentNullException()
    {
        using var dir = new TempDir();
        var path = dir.Write("plain.liquid", "text");
        var engine = new Liquid.TemplatingEngine();

        var ex = Assert.Throws<ArgumentNullException>(() => engine.Render(path, null!));

        Assert.Equal("sourceData", ex.ParamName);
    }

    [Fact]
    public void RenderString_NullSourceData_ThrowsArgumentNullException()
    {
        var engine = new Liquid.TemplatingEngine();

        var ex = Assert.Throws<ArgumentNullException>(() => engine.RenderString("text", null!));

        Assert.Equal("sourceData", ex.ParamName);
    }

    [Fact]
    public void RenderString_JsonArrayWithConstructor_ThrowsInvalidCastException()
    {
        // A JSON array item that is neither an object, an array nor a value (a Json.NET constructor such as new Date(1))
        // now fails the same way a constructor property value already did.
        var engine = new Liquid.TemplatingEngine();
        var data = JObject.Parse("{\"items\":[new Date(1)]}");

        Assert.Throws<InvalidCastException>(() => engine.RenderString("{{ items }}", data));
    }
}
