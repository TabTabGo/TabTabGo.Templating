using System;
using System.Diagnostics;
using System.Threading;
using TabTabGo.Templating.TestKit;
using Xunit;

namespace TabTabGo.Templating.DotLiquid.Tests;

/// <summary>
/// The v8 line has no render time limit (limits are v10+). 8.0.6 moves the render <c>Context</c> from DotLiquid's obsolete
/// timeout constructor to its <see cref="CancellationToken"/> overload; a slow render must still complete in full.
/// </summary>
[Collection("liquid-static")]
public class RenderTimeLimitTests
{
    [Fact]
    public void Render_SlowFilter_CompletesWithFullOutputAndNoTimeout()
    {
        using var dir = new TempDir();
        var path = dir.Write("slow.liquid", "start-{{ 'x' | SlowEcho }}-end");
        var engine = new Liquid.TemplatingEngine();
        engine.RegisterFilter(typeof(SlowFilter));
        var stopwatch = Stopwatch.StartNew();

        var output = engine.Render(path, new { });

        stopwatch.Stop();
        Assert.Equal("start-x-end", output);
        Assert.True(stopwatch.ElapsedMilliseconds >= 190, $"the filter did not block ({stopwatch.ElapsedMilliseconds} ms)");
    }

    /// <summary>A test-only filter that blocks the render thread for about 200 ms.</summary>
    public static class SlowFilter
    {
        /// <summary>Returns <paramref name="input"/> after blocking for about 200 ms.</summary>
        public static string? SlowEcho(string? input)
        {
            Thread.Sleep(200);
            return input;
        }
    }
}
