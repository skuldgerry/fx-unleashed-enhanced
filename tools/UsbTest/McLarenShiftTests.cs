using System;
using System.Collections.Generic;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

// Synthetic 720S records use independent blue and red/blue thresholds.
static class McLarenShiftTests
{
    const string Key = "IRacing | mclaren720sgt3";
    const string G = "#00FF00", Y = "#FFC000", O = "#FF4B01", R = "#FF0000", B = "#0857FF";
    const string Final = ".RB.RBRRBR.BR..", Blue = ".BB.BBBBBB.BB..";
    static readonly double[] Positions = { 0, .1, .255, .35, .45, .55, .65, .745, .9, 1 };

    static CarRev Row(int start, int delta)
    {
        var row = new CarRev { Low = start, High = start + 800 + delta, Steps = 10 };
        var ramp = new[] { G, G, Y, Y, O, O, R, R };
        for (int i = 0; i < Positions.Length; ++i)
        {
            var lamp = new CarRevLight { Pos = Positions[i] };
            if (i < 8) lamp.Stages.Add((start + i * 100, ramp[i]));
            lamp.Stages.Add((start + 800, B));
            if ("RBRBRRBRBR"[i] == 'R') lamp.Stages.Add((row.High, R));
            row.Lights.Add(lamp);
        }
        return row;
    }

    public static void Run()
    {
        var rev = Row(5800, 130);
        rev.Gears = new Dictionary<string, CarRev>();
        int j = 0;
        foreach (var k in new[] { "R", "N", "1", "2", "3", "4", "5", "6" })
        {
            rev.Gears[k] = Row(5100 + 100 * j, k == "6" ? 10 : 120 + 17 * j);
            ++j;
        }
        var profile = KnownRevPhases.Profile(Key, rev);
        Check("720S: complete record is recognised", profile != null);
        if (profile == null) return;
        var measured = RpmLayout.FromProfile(profile, true, true);
        McLarenPitTests.Run(measured);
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
            var f = engine.Render(p, new DashValues { Running = true, EngineOn = true, Rpm = rpm, GearKey = gear, MaxRpm = 8000,
                Redline = 7600, SpeedKmh = lane ? 59 : 97, InPitLane = lane, PitLimiter = limiter, AbsActive = true }, layout, .1, false, m);
            var wheel = WheelModel.FxPro;
            if (!wheel.Leds(LedGroup.SideLeft).Concat(wheel.Leds(LedGroup.SideRight)).All(i => f[i].R == 255 && f[i].G == 176 && f[i].B == 0))
                return "sides";
            return new string(wheel.Leds(LedGroup.Rev).Select(i => (f[i].R << 16 | f[i].G << 8 | f[i].B) switch {
                0 => '.', 0x00FF00 => 'G', 0x0857FF => 'B', 0xFF0000 => 'R', 0xFFC000 => 'Y', 0xFF4B01 => 'O', _ => '?'
            }).ToArray());
        }
        string[] expected = {
            "...............", ".G.............", ".GG............", ".GG.Y..........", ".GG.YY.........",
            ".GG.YYO........", ".GG.YYOO.......", ".GG.YYOOR......", ".GG.YYOORR.....", Blue, Final
        };
        foreach (var kv in rev.Gears)
        {
            int low = kv.Value.Low;
            for (int k = 0; k < 10; ++k)
            {
                int rpm = k == 9 ? kv.Value.High : low + k * 100;
                string a = Top(measured, kv.Key, rpm - 1), b = Top(measured, kv.Key, rpm);
                Check("720S " + kv.Key + " at " + rpm, a == expected[k] && b == expected[k + 1], a + " -> " + b);
            }
        }
        Check("720S: repeated mapping leaves the measured slots intact",
            Top(RpmLayout.FromProfile(profile, true, true), "5", 7900) == Final);
        Check("720S: a forward shift preserves the final interval", Top(measured.Offset(70), "6", 6679) == Blue &&
            Top(measured.Offset(70), "6", 6680) == Final);
        var tuned = CarOverride.Calibrate(measured, new Dictionary<string, int> { ["6"] = 6700 });
        Check("720S: calibration keeps a ten RPM final interval", Top(tuned, "6", 6709) == Blue && Top(tuned, "6", 6710) == Final);
        Check("720S: the user can disable the final stage",
            Top(new CarOverride { After = new List<RevPhase>() }.Apply(measured, null), "2", 7300) == Blue);
        Check("720S: explicit alternate stages retain the user's full row",
            Top(new CarOverride { After = new List<RevPhase> { new RevPhase { Look = PhaseLook.Alternate, Color1 = R, Color2 = B } } }
                .Apply(measured, null), "2", 7300) == "RBRBRBRBRBRBRBR");
        Check("720S: pit lane alone never overrides the shift row", Top(measured, "1", 5500, false, true) == expected[3] &&
            Top(measured, "1", 5500, true, true) != expected[3]);
        Check("720S: the first lamp takes priority over bias", Top(measured, "1", 5300, false, false, true) == expected[1]);
        Check("720S: skip unrelated cars and missing data", KnownRevPhases.Profile("LMU | mclaren720sgt3", rev) == null &&
            KnownRevPhases.Profile(Key, null) == null && KnownRevPhases.For(Key).Single().AboveSteps == 1);
        rev.Gears["3"].Lights[8].Stages[0] = (6500, G);
        Check("720S: reject conflicting shift colours", KnownRevPhases.Profile(Key, rev) == null);
        rev.Gears["3"] = Row(5500, 188);
        rev.Gears["3"].Lights[1].Stages.Add((rev.Gears["3"].High, R));
        Check("720S: reject a changed alternate pattern", KnownRevPhases.Profile(Key, rev) == null);
        rev.Gears["3"] = Row(5500, 188);
        rev.Gears["5"].Lights.RemoveAt(0);
        Check("720S: reject missing lamps", KnownRevPhases.Profile(Key, rev) == null);
        rev.Gears["5"] = Row(5700, 222);
        rev.Gears.Remove("6");
        Check("720S: reject incomplete gear sets", KnownRevPhases.Profile(Key, rev) == null);
    }
}
