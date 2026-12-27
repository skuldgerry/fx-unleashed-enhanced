using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using User.FXProRpmSync;
using static FeatureTests;

static class RateRecoveryTests
{
    private sealed class Sink : IScreenSink
    {
        public List<string> Sent = new List<string>();
        public void Cmd(string cmd) => Sent.Add(cmd);
        public void Flush() { }
    }

    public static void Run()
    {
        var a = new DashAutoRate();
        double now = 0;
        int Rate(double step, int count, int want = 60, bool enabled = true)
        {
            int current = 0;
            for (int i = 0; i < count; i++) current = a.Observe(want, enabled, now += step, step);
            return current;
        }
        Check("dash rate: one slow window is transient", Rate(.05, 78) == 60);
        Check("dash rate: two slow windows still lower the rate", Rate(.05, 47) == 30 && a.Lowered);
        Check("dash rate: no early retry", Rate(1.0 / 30, 300) == 30);
        Check("dash rate: a stable dash can recover after startup", Rate(1.0 / 30, 77) == 60 && !a.Lowered);
        Check("dash rate: after a failed retry it backs off", Rate(.05, 140) == 30 && Rate(1.0 / 30, 370) == 30);
        Check("dash rate: disabling automatic reduction takes effect now", Rate(.05, 1, 60, false) == 60 && !a.Lowered);
        Check("dash rate: never raises a requested 30 or 10", Rate(.033, 1200, 30) == 30 && Rate(.1, 250, 10) == 10);
        a.Reset();
        Check("dash rate: sustained overload cannot look like recovery", Rate(.05, 132) == 30 && Rate(.09, 500) == 30);
        a.Reset();
        Check("dash rate: changing dashes clears a reduction", !a.Lowered && Rate(1.0 / 60, 800) == 60);

        var p = new AnimatedPicture { Width = 790, Height = 460, ClockHz = 60 };
        for (int i = 0; i < 384; i++)
            p.Frames.Add(new AnimFrame { Ms = 17, Tiles = { new AnimTile { X = i, Y = 4, W = 1, H = 2, Colour = 2 } } });
        p.Wrap = new AnimFrame { Tiles = { new AnimTile { X = 0, Y = 4, W = 1, H = 2, Colour = 2 } } };
        var copy = JsonConvert.DeserializeObject<AnimatedPicture>(JsonConvert.SerializeObject(p));
        Check("saver clock: 60 Hz preserves a 6.4 s loop after serialisation",
            copy.ClockHz == 60 && Math.Abs(copy.LoopSeconds - 6.4) < 1e-8 && Math.Abs(copy.StepsPerSecond - 60) < .001);
        var player = new GifSaver(copy, 10, 20) { Quiet = true, UseTiles = true };
        long startSteps = GifSaver.TimedSteps, startLate = GifSaver.TimedBehind, startDelay = GifSaver.TotalDelayUs;
        player.Start();
        var sink = new Sink();
        player.Step(sink, 0);
        sink.Sent.Clear();
        bool grid = player.Timed;
        for (int i = 1; i <= 768; i++)
        {
            player.Step(sink, i / 60.0 + .0005);
            grid &= player.Current == i % 384 && sink.Sent.Count == i && player.NextStepAt > i / 60.0;
        }
        Check("saver clock: one patch per step through two complete wraps", grid && sink.Sent[383] == "fill 10,24,1,2,2");
        sink.Sent.Clear();
        player.Step(sink, 13.12);
        Check("saver clock: no burst after a stall", sink.Sent.Count == 1 && player.Current == 1);
        Check("saver clock: previews leave the counters alone", startSteps == GifSaver.TimedSteps && startDelay == GifSaver.TotalDelayUs);
        player.Quiet = false;
        player.Step(sink, 13.14);
        Check("saver clock: a dependent patch can be late without being skipped",
            player.Current == 2 && GifSaver.TimedSteps == startSteps + 1 && GifSaver.TimedBehind == startLate + 1 &&
            GifSaver.TotalDelayUs > startDelay + 200000 && GifSaver.PeakDelayUs > 200000);
        player.UseTiles = false;
        Check("saver clock: without RAM the high-resolution timer switches off", !player.Timed);
        GifSaver.Forget(copy);
        p.ClockHz = 30;
        Check("saver clock: supports a 30 Hz grid", Math.Abs(p.StepsPerSecond - 30) < .001);
        p.ClockHz = 0;
        Check("saver clock: legacy dwell unchanged and optional field omitted",
            Math.Abs(p.FrameSeconds(p.Frames[0]) - .03) < 1e-8 && !JsonConvert.SerializeObject(p).Contains("ClockHz"));
        p.ClockHz = 100000;
        Check("saver clock: invalid rate cannot remove the legacy delay", !p.UsesClock && p.FrameSeconds(p.Frames[0]) >= .03);

        var card = new DriverCard { ShowNumber = true, Number = "7", NumberColor = "#FFC040", Look = DriverNumberLook.Sweep };
        var driver = new DriverNumberSaver(card) { UseTiles = true };
        driver.Start();
        driver.Step(sink, 0, 10000);
        sink.Sent.Clear();
        var moving = 0;
        for (int ms = 1; ms <= 2000; ms++)
        {
            int calls = sink.Sent.Count;
            driver.Step(sink, ms / 1000.0);
            if (sink.Sent.Count > calls) moving++;
        }
        var widths = sink.Sent.Select(c => int.Parse(c.Substring(5).Split(',')[2])).ToList();
        Check("saver clock: smooth two-second sweep", moving == 120 && driver.NextAnimationAt > 2);
        Check("saver clock: each pixel lights up and clears once", widths.Sum() == 760 && widths.Max() <= 5);
        driver.Step(sink, 3.4);
        Check("saver clock: resumes on time after a pause", driver.NextAnimationAt > 3.4 && driver.NextAnimationAt < 3.42);
        card.Look = DriverNumberLook.Pulse;
        driver = new DriverNumberSaver(card) { UseTiles = true };
        driver.Start();
        driver.Step(sink, 0, 10000);
        sink.Sent.Clear();
        for (int i = 1; i <= 150; i++) driver.Step(sink, i / 60.0);
        Check("saver clock: pulse shades change only when needed", sink.Sent.Distinct().Count() >= 24 && sink.Sent.Count <= 58);
        card.Look = DriverNumberLook.Flat;
        driver = new DriverNumberSaver(card) { UseTiles = true };
        driver.Start();
        driver.Step(sink, 0, 10000);
        Check("saver clock: a flat card needs no fast timer", !driver.NextAnimationAt.HasValue);
    }
}
