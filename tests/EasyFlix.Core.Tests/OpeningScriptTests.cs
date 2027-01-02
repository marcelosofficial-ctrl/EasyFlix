using EasyFlix.Core.Brand;

namespace EasyFlix.Core.Tests;

/// <summary>The rules of the opening, checked on every millisecond of it.</summary>
public sealed class OpeningScriptTests
{
    private const double Slow = 3000;
    private static IEnumerable<double> Until(double end) => Enumerable.Range(0, (int)end).Select(ms => (double)ms);

    [Fact]
    public void TheMarkIsWhole_BeforeTheDiveMayBegin()
    {
        foreach (var line in Mark.Lines)
        {
            Assert.Equal(0, OpeningScript.Drawn(line.Index, 0));
            Assert.Equal(1, OpeningScript.Drawn(line.Index, OpeningScript.DiveAt));
        }
        // One after the other, from the top.
        Assert.All(Until(OpeningScript.DiveAt), ms => Assert.All(Mark.Lines.Skip(1), line => Assert.True(OpeningScript.Drawn(line.Index, ms) <= OpeningScript.Drawn(line.Index - 1, ms))));
    }

    [Fact]
    public void NothingFlashes_AlsoWhenTheLibraryTakesLong()
    {
        // What has come on stays on. While it waits a soft shine runs over the mark, never over much of it at once.
        Assert.All(Until(Slow), ms => Assert.All(Mark.Lines, line => Assert.True(OpeningScript.Drawn(line.Index, ms + 1) >= OpeningScript.Drawn(line.Index, ms))));
        var shine = Until(Slow).Select(ms => Mark.Lines.Average(line => OpeningScript.Shine(line.Index, ms))).ToList();
        Assert.True(shine.Max() < 0.25);
        Assert.True(shine.Zip(shine.Skip(1)).Max(pair => Math.Abs(pair.First - pair.Second)) < 0.002);
        Assert.True(shine.Max() > 0.05);
        Assert.Equal(0, shine.Take((int)OpeningScript.DiveAt).Max());
    }

    [Fact]
    public void TheColoursComeApart_OnlyInWhatComesClose()
    {
        Assert.Equal(0, OpeningScript.Split(1));
        Assert.All(Until(200), step => Assert.True(OpeningScript.Split(1 + (step + 1) / 10) >= OpeningScript.Split(1 + step / 10)));
        Assert.Equal(1, OpeningScript.Split(20));
    }

    [Fact]
    public void TheLinesLieFlatInTheMark_WhenTheDiveBegins()
    {
        Assert.Equal(0, OpeningScript.Camera(0));
        Assert.All(Mark.Threads, thread => Assert.Equal(1, OpeningScript.Near(thread.Depth, 0)!.Value, 9));
        foreach (var line in Mark.Lines)
        {
            var threads = Mark.Threads.Where(thread => thread.Line == line.Index).ToList();
            Assert.Equal(line.Top, threads.Min(thread => thread.Top), 9);
            Assert.Equal(line.Top + line.Height, threads.Max(thread => thread.Top + thread.Height), 9);
            Assert.Equal(line.Height, threads.Sum(thread => thread.Height), 9);
        }
    }

    [Fact]
    public void TheCameraOnlyFliesForward_AndPassesEveryLine()
    {
        Assert.All(Until(OpeningScript.DiveMs), ms => Assert.True(OpeningScript.Camera(ms + 1) > OpeningScript.Camera(ms)));
        Assert.All(Mark.Threads, thread => Assert.Null(OpeningScript.Near(thread.Depth, OpeningScript.Camera(OpeningScript.DiveMs))));
        // They go by one after another, and do not vanish together.
        var left = Until(OpeningScript.DiveMs).Select(ms => Mark.Threads.Count(thread => OpeningScript.Near(thread.Depth, OpeningScript.Camera(ms)) is not null)).ToList();
        Assert.True(left.Zip(left.Skip(1)).Max(pair => pair.First - pair.Second) <= Mark.Threads.Count / 10);
    }

    [Fact]
    public void TheWayIn_IsOpenInTheMiddleFromTheFirstMoment()
    {
        foreach (var ms in Until(OpeningScript.DiveMs).Skip(1))
        {
            var near = OpeningScript.Near(0, OpeningScript.Camera(ms));
            if (near is null) return;
            Assert.True(near >= 1);
            var middle = Mark.Opening(near.Value, ms).Where(row => row.Top <= 0.001 && row.Top + row.Height >= -0.001).ToList();
            Assert.NotEmpty(middle);
            Assert.All(middle, row => Assert.True(row.Left < 0 && row.Right > 0));
        }
        Assert.Fail("The way in never opened completely.");
    }

    [Fact]
    public void TheMark_IsAnEWhoseArmsEndOnAPlay()
    {
        Assert.Equal(11, Mark.Lines.Count);
        Assert.Equal([3, 7], Mark.Lines.Where(line => line.Right <= Mark.Spine + 1e-9 && line.Index is > 0 and < 10).Select(line => line.Index));
        Assert.Equal(5, Mark.Lines.MaxBy(line => line.Right)!.Index);
        Assert.All(Mark.Lines, line => Assert.Equal(Mark.Left, line.Left));
        Assert.Equal(-Mark.Lines[0].Top, Mark.Lines[^1].Top + Mark.Lines[^1].Height, 9);
    }
}
