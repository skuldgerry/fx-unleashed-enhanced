using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

// Synthetic six-lamp car. Exercise the parser, position mapping, clocks and alert priority together.
static class FixedShiftTests
{
    const string Id = "ferrari296gt3", G = "#00FF00", Y = "#FFFF00", R = "#FF0000", W = "#FFFFFF";
    const string Dark = "...............", Solid = "....RRRRRR.....";
    static readonly double[] Positions = { 0, .2, .4, .6, .8, 1 };

    static object[] Frames(double dt, string colour) => new object[] {
        new { s = dt, leds = Enumerable.Repeat(colour, 6).ToArray() },
        new { s = dt, leds = new string[6] }
    };

    static JObject Curve(int first, int step, int delay)
    {
        int shift = first + step * 6;
        return JObject.FromObject(new
        {
            range = new[] { first, shift },
            leds = Positions.Select((p, i) => new
            {
                pos = p,
                stages = new object[] {
                    new object[] { first + i * step, i < 2 ? G : i < 4 ? Y : R },
                    new object[] { shift, R }
                }.Take(i < 4 ? 2 : 1)
            }),
            blink = new[] { new { rpm = shift + delay, pos = Positions, period = .5, frames = Frames(.25, R) } }
        });
    }

    static CarLightsRecord Car(Action<JObject> edit = null, string id = Id)
    {
        var row = Curve(6700, 100, 100);
        row["gears"] = new JObject { ["2"] = Curve(6800, 100, 20), ["6"] = Curve(6650, 200, 100) };
        edit?.Invoke(row);
        return CarLightsDatabase.ParseCar(JObject.FromObject(new
        {
            carId = id, rev = row,
            limiter = new { onBar = true, leds = Positions.Select(p => new { pos = p, colour = W }),
                blink = new { period = 1.0, frames = Frames(.5, W) } }
        }));
    }

    static RpmLayout Layout(CarLightsRecord car, bool exact = true, bool gears = true) =>
        RpmLayout.FromProfile(CarLightsDatabase.ToProfile(car.Rev, car.CarId, out _), gears, exact);

    public static void Run()
    {
        var car = Car();
        var layout = Layout(car);
        var pit = CarLightsDatabase.ToLimiter(car);
        Ferrari296PitTests.Run(layout, pit.Clone());
        var engine = new LightEngine(WheelModel.FxPro);
        var p = LightPresets.Find("synthwave").Clone();
        p.Rev.UseCarData = p.UseGameLimiter = true;
        p.RevTint = 0;
        p.Extras = new RevExtrasOptions { PitSpeed = true, BrakeBias = true };
        p.Alerts.Clear();
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Abs, Color = "#FFB000", BlinkHz = 0,
            Groups = { LedGroup.SideLeft, LedGroup.SideRight } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.RevLimiter, Color = "#FF00FF", BlinkHz = 0,
            Groups = { LedGroup.Rev } });
        bool adjustBias = false;
        LedColor[] Draw(string key, int rpm, double clock, RpmLayout custom, bool limit, bool lane)
        {
            var m = LightMoment.Of(limit ? CarState.PitLimiter : CarState.Driving, 0, pit);
            m.Extras = new RevExtrasInput { PitSpeedKmh = 60, BiasShown = adjustBias };
            return engine.Render(p, new DashValues { Running = true, EngineOn = true, AbsActive = true, MaxRpm = 8000,
                Rpm = rpm, GearKey = key, SpeedKmh = lane ? 59 : 200, InPitLane = lane, PitLimiter = limit, SessionTime = clock },
                custom ?? layout, .1, false, m);
        }
        char Code(LedColor c) => (c.R << 16 | c.G << 8 | c.B) switch {
            0 => '.', 0x00FF00 => 'G', 0xFFFF00 => 'Y', 0xFF0000 => 'R', 0xFFFFFF => 'W', _ => '?'
        };
        string Top(int rpm, double clock = 1.3, string key = "1", RpmLayout custom = null, bool limit = false, bool lane = false)
            => new string(Draw(key, rpm, clock, custom, limit, lane).Skip(23).Take(15).Select(Code).ToArray());

        Check("fixed row: six lamps exactly, in order", Top(6699) == Dark && Enumerable.Range(1, 6).All(k =>
            Top(6600 + 100 * k) == "...." + "GGYYRR".Substring(0, k).PadRight(11, '.')));
        Check("fixed row: solid before timed red", Top(7300) == Solid && Top(7399) == Solid &&
            Top(7400) == Dark && Top(7400, 1.1) == Solid && Top(7400, 1.5) == Solid);
        Check("fixed row: twenty rpm interval", Top(7399, key: "2") == "....GGYYRR....." &&
            Top(7400, key: "2") == Solid && Top(7419, key: "2") == Solid && Top(7420, key: "2") == Dark);
        Check("fixed row: distinct sixth gear and generic alert priority", Top(7800, key: "6") == "....GGYYRR....." &&
            Top(7850, key: "6") == Solid && Top(7950, key: "6") == Dark && Top(8050, 1.1, "6") == Solid);
        Check("fixed row: offset preserves the interval", Top(7410, custom: layout.Offset(100)) == Solid &&
            Top(7500, custom: layout.Offset(100)) == Dark);
        var calibrated = CarOverride.Calibrate(layout, new Dictionary<string, int> { ["2"] = 7300 });
        Check("fixed row: calibration moves both steps", Top(7319, key: "2", custom: calibrated) == Solid &&
            Top(7320, key: "2", custom: calibrated) == Dark);
        Check("fixed row: all 15 pit lamps and dark half, on the game clock",
            Top(7300, 1.1, limit: true, lane: true) == new string('W', 15) && Top(7300, 1.5, limit: true) == Dark);
        Check("fixed row: driving down the lane with limiter off", Top(7300, lane: true) == Solid);
        foreach (bool limit in new[] { false, true })
        {
            var f = Draw("2", 7400, 1.1, null, limit, true);
            Check("fixed row: ABS keeps both sides, limiter " + limit, WheelModel.FxPro.Leds(LedGroup.SideLeft)
                .Concat(WheelModel.FxPro.Leds(LedGroup.SideRight)).All(i => f[i].R == 255 && f[i].G == 176 && f[i].B == 0));
        }
        adjustBias = true;
        Check("fixed row: bias pointer yields to the first shift lamp in each gear",
            Top(6699).Contains("?") && Top(6700) == "....G.........." &&
            Top(6700, key: "2").Contains("?") && Top(6800, key: "2") == "....G.........." &&
            Top(6650, key: "6") == "....G.........." && Top(6750, custom: layout.Offset(100)).Contains("?"));
        adjustBias = false;
        Check("fixed row: default curve without gears", Top(7300, key: "6", custom: Layout(car, gears: false)) == Solid);
        Check("fixed row: SimPro and other car mappings", Layout(car, false).Rpm.All(x => x > 0) &&
            Layout(Car(id: "other")).GameCycles == null && Layout(Car(id: "other")).Rpm.All(x => x > 0));
        Check("fixed row: malformed gear or incomplete cycle uses the generic mapper",
            Layout(Car(x => x["gears"]["6"]["blink"][0]["pos"][1] = .42)).GameCycles == null &&
            Layout(Car(x => x["blink"][0]["rpm"] = 7300)).GameCycles == null &&
            Layout(Car(x => x["blink"][0]["frames"][0]["leds"][1] = G)).GameCycles == null);
    }
}
