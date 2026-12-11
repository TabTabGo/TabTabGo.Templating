using System;
using TabTabGo.Templating.Liquid.Filters;
using Xunit;

namespace TabTabGo.Templating.DotLiquid.Tests.Filters;

/// <summary>
/// The <c>FullPath</c> filter under a host file system whose <c>Root</c> is null renders what 8.0.5 rendered: nothing for
/// an empty input, and the Path.Combine error for any other input. A direct call on an empty input returns "" where 8.0.5
/// returned null (the return type stays string, as on v10).
/// </summary>
[Collection("liquid-static")]
public class FullPathNullRootTests
{
    [Fact]
    public void FullPath_NullRootEmptyInput_RendersEmpty()
    {
        var output = RenderWithNullRoot("[{{ '' | FullPath }}]");

        Assert.Equal("[]", output);
    }

    [Fact]
    public void FullPath_NullRootEmptyInputDirectCall_ReturnsEmptyString()
    {
        var result = WithNullRoot(() => ValueFilters.FullPath(""));

        Assert.Equal("", result);
    }

    [Fact]
    public void FullPath_NullRootNamedInput_RendersPathCombineError()
    {
        var output = RenderWithNullRoot("{{ 'a.txt' | FullPath }}");

        Assert.Equal("Liquid error: Value cannot be null. (Parameter 'path1')", output);
    }

    private static string RenderWithNullRoot(string template) => WithNullRoot(() =>
    {
        var engine = new Liquid.TemplatingEngine();
        engine.Initialize();
        return engine.RenderString(template, new { });
    });

    private static string WithNullRoot(Func<string> action)
    {
        var previous = global::DotLiquid.Template.FileSystem;
        global::DotLiquid.Template.FileSystem = new Liquid.EnhancedLocalFileSystem(null!); // deliberate null: the case under test
        try
        {
            return action();
        }
        finally
        {
            global::DotLiquid.Template.FileSystem = previous;
        }
    }
}
