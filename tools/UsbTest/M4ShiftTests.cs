using System;
using System.Collections.Generic;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

// The test rows are synthetic, with a different white threshold in each gear.
static class M4ShiftTests
{
    const string Key = "IRacing | bmwm4gt3";
    const string G = "#00FF00", B = "#0097FF", R = "#FF0000", W = "#FFFFFF";
    const string Dark = "...............", Green = ".GG.GGG........", Both = ".GG.GGGBBB.BB..",
        Solid = ".RR.RRRRRR.RR..", Pair = "......WW.......";
    static readonly double[] Positions = { 0, .1, .255, .35, .45, .55, .65, .745, .9, 1 };

    static CarRev Row(int start, int delta)
    {
        var row = new CarRev { Low = start, High = start + 600 + delta, Steps = 4 };
        for (int i = 0; i < Positions.Length; ++i)
            row.Lights.Add(new CarRevLight { Pos = Positions[i],
                Stages = { (start + (i < 5 ? 0 : 300), i < 5 ? G : B), (start + 600, R),
                    (row.High, i == 4 || i == 5 ? W : null) } });
        return row;
    }

    public static void Run()
    {
        var rev = Row(5800, 130);
        rev.Gears = new Dictionary<string, CarRev>();
        int j = 0;
        foreach (var k in new[] { "R", "N", "1", "2", "3", "4", "5", "6" })
        {
            rev.Gears[k] = Row(5100 + 100 * j, 100 + 17 * j);
            ++j;
        }
        RpmLayout Layout(CarRev r) => RpmLayout.FromProfile(KnownRevPhases.Profile(Key, r), true, true);
        var builtIn = Layout(null);
        var measured = Layout(rev);
        M4PitTests.Run(measured);
        var p = LightPresets.Find("synthwave").Clone();
        p.Rev.UseCarData = p.UseGameLimiter = true;
        p.RevTint = 0;
        p.Extras = new RevExtrasOptions { PitSpeed = true, BrakeBias = true };
        p.Alerts.Clear();
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Abs, Color = "#FFB000", BlinkHz = 0,
            Groups = { LedGroup.SideLeft, LedGroup.SideRight } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.RevLimiter, Color = "#FF00FF", BlinkHz = 0,
            Groups = { LedGroup.Rev } });
        var engine = new LightEngine(WheelModel.FxPro);
        var pit = new LimiterLook { Style = LimiterStyle.Solid, FromGame = true, Colors = new List<string> { G, B } };
        string Top(RpmLayout layout, string gear, int rpm, bool limiter = false, bool lane = false, bool bb = false)
        {
            var m = LightMoment.Of(limiter ? CarState.PitLimiter : CarState.Driving, 0, pit);
            m.Extras = new RevExtrasInput { PitSpeedKmh = 60, BiasShown = bb };
            var f = engine.Render(p, new DashValues { Running = true, EngineOn = true, Rpm = rpm, GearKey = gear, MaxRpm = 7250,
                Redline = 6887, SpeedKmh = lane ? 59 : 97, InPitLane = lane, PitLimiter = limiter, AbsActive = true }, layout, .1, false, m);
            var wheel = WheelModel.FxPro;
            if (!wheel.Leds(LedGroup.SideLeft).Concat(wheel.Leds(LedGroup.SideRight)).All(i => f[i].R == 255 && f[i].G == 176 && f[i].B == 0))
                return "sides";
            return new string(wheel.Leds(LedGroup.Rev).Select(i => (f[i].R << 16 | f[i].G << 8 | f[i].B) switch {
                0 => '.', 0x00FF00 => 'G', 0x0097FF => 'B', 0xFF0000 => 'R', 0xFFFFFF => 'W', _ => '?'
            }).ToArray());
        }
        void Edges(RpmLayout layout, string gear, int green, int blue, int red, int white, string label)
        {
            var thresholds = new[] { green, blue, red, white };
            var steps = new[] { Dark, Green, Both, Solid, Pair };
            for (int i = 0; i < thresholds.Length; i++)
            {
                string before = Top(layout, gear, thresholds[i] - 1), after = Top(layout, gear, thresholds[i]);
                Check("M4 " + label + " " + gear + " at " + thresholds[i], before == steps[i] && after == steps[i + 1], before + " -> " + after);
            }
        }
        Edges(builtIn, "1", 5477, 6037, 6597, 7157, "fallback");
        Edges(builtIn, "2", 5947, 6347, 6747, 7147, "fallback");
        Edges(builtIn, "6", 6200, 6700, 7200, 7245, "fallback");
        foreach (var kv in rev.Gears)
            Edges(measured, kv.Key, kv.Value.Low, kv.Value.Low + 300, kv.Value.Low + 600, kv.Value.High, "record");
        Edges(measured.Offset(70), "2", 5470, 5770, 6070, 6221, "offset");
        Edges(CarOverride.Calibrate(measured, new Dictionary<string, int> { ["2"] = 6200 }), "2", 5600, 5900, 6200, 6351, "calibration");
        Check("M4: explicit post-shift edit replaces the pair", Top(new CarOverride { After = new List<RevPhase>() }.Apply(measured, null), "2", 6800) == Solid);
        Check("M4: same pit display moving in the lane, same driving lights with the switch off",
            Top(measured, "1", 5350, true, true) == Top(measured, "1", 5350, true)
            && Top(measured, "1", 5350, true) != Green && Top(measured, "1", 5350, false, true) == Green);
        Check("M4: BB pointer gives way at the first green", Top(measured, "1", 5300, false, false, true) == Green);
        Check("M4: copying a layout leaves the default curve intact", measured.After[0].AboveShiftRpm == 130 &&
            measured.ForGear("1").After[0].AboveShiftRpm == 134 && measured.After[0].AboveShiftRpm == 130);
        rev.Gears["3"].Lights[2].Stages.RemoveAt(2);
        Check("M4: incomplete gear data uses the complete fallback", Top(Layout(rev), "2", 6000) == Green);
        rev.Gears["3"] = Row(5500, 168);
        rev.Gears["5"].Lights[3].Stages[1] = (6325, R);
        Check("M4: conflicting red thresholds do not mix profiles", Top(Layout(rev), "1", 5400) == Dark);
        Check("M4: unrelated models never inherit M4 stages", KnownRevPhases.Profile("IRacing | mclaren720sgt3", rev) == null);
    }
}
