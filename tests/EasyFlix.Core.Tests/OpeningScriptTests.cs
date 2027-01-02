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
    public void EveryLineFlaresAsItArrives_AlsoOnAQuickStart()
    {
        foreach (var line in Mark.Lines)
        {
            Assert.Equal(0, OpeningScript.Light(line.Index, 0));
            Assert.InRange(Until(OpeningScript.DiveAt).Max(ms => OpeningScript.Light(line.Index, ms)), 0.15, 1);
        }
    }

    [Fact]
    public void TheRoomStaysDark_HoweverManyLinesShine()
    {
        var most = Until(Slow).Max(ms => Mark.Lines.Sum(line => OpeningScript.Light(line.Index, ms)));
        Assert.InRange(most, 1, 2);
    }

    [Fact]
    public void WhileTheLibraryTakesLong_TheLightRunsDownTheMark()
    {
        // The brightest line is further down every time, until the next wave begins at the top.
        var brightest = Until(Slow).Skip(900).Where(ms => Mark.Lines.Max(line => OpeningScript.Light(line.Index, ms)) > 0.5)
            .Select(ms => Mark.Lines.MaxBy(line => OpeningScript.Light(line.Index, ms))!.Index).ToList();
        var back = brightest.Zip(brightest.Skip(1)).Where(pair => pair.Second < pair.First).ToList();
        Assert.Equal(Mark.Lines.Select(line => line.Index), brightest.Distinct().Order());
        Assert.InRange(back.Count, 1, 3);
        Assert.All(back, pair => Assert.Equal((Mark.Lines.Count - 1, 0), pair));
    }

    [Fact]
    public void NothingFlashes_AlsoWhenTheLibraryTakesLong()
    {
        Assert.All(Until(Slow), ms => Assert.All(Mark.Lines, line => Assert.True(OpeningScript.Drawn(line.Index, ms + 1) >= OpeningScript.Drawn(line.Index, ms))));
        // The light fills the whole window, so it may swell at most three times in any second, and never jumps.
        var room = Until(Slow).Select(ms => Mark.Lines.Average(line => OpeningScript.Light(line.Index, ms))).ToList();
        Assert.True(room.Zip(room.Skip(1)).Max(pair => Math.Abs(pair.First - pair.Second)) < 0.02);
        // A flash is a rise and a fall by a tenth of full light or more (WCAG 2.3.1).
        List<int> swells = [];
        var (low, high, rising) = (room[0], room[0], false);
        for (var ms = 0; ms < room.Count; ms++)
        {
            (low, high) = (Math.Min(low, room[ms]), Math.Max(high, room[ms]));
            if (!rising && room[ms] - low >= 0.1) (rising, high) = (true, room[ms]);
            else if (rising && high - room[ms] >= 0.1)
            {
                (rising, low) = (false, room[ms]);
                swells.Add(ms);
            }
        }
        Assert.NotEmpty(swells);
        Assert.All(swells, ms => Assert.InRange(swells.Count(other => other >= ms && other < ms + 1000), 1, 3));
    }

    [Fact]
    public void WhenTheCameraSetsOff_TheLightStaysAndFades()
    {
        // The glow of the waiting is all there at first, and the light of the dive comes in on top of it from nothing.
        Assert.Equal(1, OpeningScript.LightLeft(0));
        Assert.Equal(0, OpeningScript.DiveLight(0));
        Assert.Equal(0, OpeningScript.LightLeft(200));
        for (var dive = 0.0; dive < 300; dive += 16) Assert.InRange(OpeningScript.LightLeft(dive) - OpeningScript.LightLeft(dive + 16), 0, 0.16);
    }

    [Fact]
    public void TheLightOfTheDive_SwellsOnceAndLeavesNothingBehind()
    {
        var light = Until(OpeningScript.DiveMs + 1).Select(OpeningScript.DiveLight).ToList();
        var top = light.IndexOf(light.Max());
        Assert.Equal(1, light[top], 2);
        Assert.Equal(0, light[^1]);
        Assert.Equal(light[..top].Order(), light[..top]);
        Assert.Equal(light[top..].OrderDescending(), light[top..]);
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
