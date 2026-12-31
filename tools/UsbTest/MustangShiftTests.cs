using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

// Synthetic mirrored row. The three clocks below deliberately have different periods.
static class MustangShiftTests
{
    const string Id = "fordmustanggt3", G = "#00FF00", B = "#0000FF", W = "#FFFFFF";
    const string Dark = "...............", Flash = "..BBBBB.BBBBB..", Neutral = "......B.B......";
    static readonly double[] Positions = Enumerable.Range(0, 10).Select(i => i / 9.0).ToArray();

    static JObject Curve(int start)
    {
        int shift = start + 800;
        return JObject.FromObject(new
        {
            range = new[] { start, shift },
            leds = Positions.Select((p, i) => new
            {
                pos = p,
                stages = new object[] {
                    new object[] { start + Math.Min(i, 9 - i) * 200, G },
                    new object[] { shift, B }
                }.Skip(i == 4 || i == 5 ? 1 : 0)
            }),
            blink = new[] { new { rpm = shift, pos = Positions, period = .5, frames = new object[] {
                new { s = .25, leds = Enumerable.Repeat(B, 10) }, new { s = .25, leds = new string[10] } } } }
        });
    }

    static CarLightsRecord Car(Action<JObject> edit = null, string id = Id)
    {
        var row = Curve(7200);
        var gears = new JObject();
        for (int i = 1; i <= 6; ++i) gears[i.ToString()] = Curve(i == 6 ? 7450 : 7200);
        row["gears"] = gears;
        edit?.Invoke(row);
        var pit = Positions.Select((_, i) => i < 3 || i > 6 ? W : null).ToArray();
        return CarLightsDatabase.ParseCar(JObject.FromObject(new
        {
            carId = id, rev = row,
            limiter = new { onBar = true, leds = Positions.Select((p, i) => new { pos = p, colour = pit[i] }),
                blink = new { period = .25, frames = new object[] {
                    new { s = .125, leds = pit }, new { s = .125, leds = new string[10] } } } }
        }));
    }

    static RpmLayout Layout(CarLightsRecord car, bool exact = true, bool gears = true) =>
        RpmLayout.FromProfile(CarLightsDatabase.ToProfile(car.Rev, car.CarId, out _), gears, exact);

    public static void Run()
    {
        var car = Car();
        var layout = Layout(car);
        var pit = CarLightsDatabase.ToLimiter(car);
        var model = WheelModel.FxPro;
        var engine = new LightEngine(model);
        var p = LightPresets.Find("synthwave").Clone();
        p.Rev.UseCarData = p.UseGameLimiter = true;
        p.RevTint = 0;
        p.Extras = new RevExtrasOptions { PitSpeed = true, BrakeBias = true };
        p.Alerts.Clear();
        var alert = new AlertRule { Trigger = AlertTrigger.RevLimiter, Color = "#FF0020", BlinkHz = 0,
            Groups = { LedGroup.Rev, LedGroup.ButtonsLeft } };
        p.Alerts.Add(alert);
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Abs, Color = "#FFB000", BlinkHz = 0,
            Groups = { LedGroup.SideLeft, LedGroup.SideRight } });

        bool bias = false;
        double now = .1, speed = 200;
        LedColor[] Draw(string key, int rpm, double clock, RpmLayout custom, bool limit, bool lane, bool reversed)
        {
            var m = LightMoment.Of(limit ? CarState.PitLimiter : CarState.Driving, 0, pit);
            m.Extras = new RevExtrasInput { PitSpeedKmh = 60, BiasShown = bias };
            return engine.Render(p, new DashValues { Running = true, EngineOn = true, AbsActive = true, MaxRpm = 8250,
                Rpm = rpm, GearKey = key, SpeedKmh = lane ? 59 : speed, InPitLane = lane, PitLimiter = limit, SessionTime = clock },
                custom ?? layout, now, reversed, m);
        }
        char Code(LedColor c) => (c.R << 16 | c.G << 8 | c.B) switch {
            0 => '.', 0x00FF00 => 'G', 0x0000FF => 'B', 0xFFFFFF => 'W', 0xFF0020 => 'R', _ => '?'
        };
        string Top(int rpm, double time = 1.1, string gear = "1", RpmLayout custom = null, bool limit = false, bool lane = false, bool reverse = false)
        {
            var f = Draw(gear, rpm, time, custom, limit, lane, reverse);
            return new string(model.Leds(LedGroup.Rev).Select(i => Code(f[i])).ToArray());
        }
        var steps = new[] { Dark, "..G.........G..", "..GG.......GG..", "..GGG.....GGG..", "..GGGG...GGGG..", Flash };
        foreach (var key in new[] { "1", "2", "3", "4", "5", "6" })
        {
            int start = key == "6" ? 7450 : 7200;
            Check("Mustang: both sides of all thresholds in gear " + key, Enumerable.Range(0, 5).All(i =>
                Top(start + 200 * i - 1, gear: key) == steps[i] && Top(start + 200 * i, gear: key) == steps[i + 1]));
        }
        Check("Mustang: the generic warning cannot fill a dark half or light a gap",
            Top(8152, 1.49) == Dark && Top(8152, 1.5) == Flash && Top(8152, 1.75) == Dark && Top(8200, 1.8, "6") == steps[4]);
        Check("Mustang: the first pair and the flash follow offsets and calibration",
            Top(7299, custom: layout.Offset(100)) == Dark && Top(7300, custom: layout.Offset(100)) == steps[1] &&
            Top(8099, custom: layout.Offset(100)) == steps[4] && Top(8100, custom: layout.Offset(100)) == Flash &&
            Top(8300, gear: "6", custom: CarOverride.Calibrate(layout, new Dictionary<string, int> { ["6"] = 8300 })) == Flash);
        Check("Mustang: 3 + 3 white lights on both halves of the pit cycle",
            Top(3900, 1.01, limit: true, lane: true) == "..WWW.....WWW.." && Top(3900, 1.125, limit: true) == Dark &&
            Top(3900, 1.25, limit: true) == "..WWW.....WWW.." && Top(3900, lane: true) == Dark);
        Check("Mustang: neutral in the pits and on track, reverse, reversed bar",
            Top(1500, gear: "N") == Neutral && Top(1500, gear: "R") == Dark && Top(1500, 1.02, "N", limit: true) == "..WWW.B.B.WWW.." &&
            Top(1500, 1.14, "N", limit: true) == Neutral && Top(7200, reverse: true) == steps[1] && Top(8152, reverse: true) == Flash);
        var f = Draw("2", 8152, 1.1, null, false, false, false);
        Check("Mustang: ABS keeps both sides",
            model.Leds(LedGroup.SideLeft).Concat(model.Leds(LedGroup.SideRight)).All(i => f[i].R == 255 && f[i].G == 176 && f[i].B == 0));
        Check("Mustang: rev limiter still reaches the six assigned buttons",
            model.AlertLeds(LedGroup.ButtonsLeft).Count(i => Code(f[i]) == 'R') == 6);
        string At(double at, string key, int rpm, double clock = 1.1)
        {
            now = at;
            return Top(rpm, clock, key);
        }
        Check("Mustang: no neutral or green flicker during a rolling shift",
            At(1, "3", 6500) == Dark && At(1.02, "N", 6500) == Dark &&
            At(1.11, "N", 7500) == Dark && At(1.13, "2", 7500) == steps[2]);
        Check("Mustang: the flash clock survives an upshift and a held neutral lights",
            At(2, "2", 8050) == Flash && At(2.02, "N", 8050) == Flash &&
            At(2.05, "N", 8050, 1.35) == Dark && At(2.149, "N", 3000) == Dark && At(2.151, "N", 3000) == Neutral);
        At(3, "1", 5000);
        speed = 0;
        Check("Mustang: neutral is immediate at rest", At(3.01, "N", 1500) == Neutral);
        speed = 200;
        At(4, "1", 5000);
        Check("Mustang: a limiter clears the shift window", Top(1500, 1.02, "N", limit: true) == "..WWW.B.B.WWW..");
        At(5, "1", 5000);
        Check("Mustang: changing cars clears the shift window",
            Top(1500, gear: "N", custom: Layout(car, false)) != Neutral && At(5.01, "N", 1500) == Neutral);
        At(6, "1", 5000);
        Check("Mustang: a clock reset cannot suppress neutral", At(.1, "N", 1500) == Neutral);
        bias = true;
        Check("Mustang: bias pointer yields to first green", Top(7100).Contains("?") && Top(7200) == steps[1]);
        bias = false;
        engine.ForcedAlert = alert;
        Check("Mustang: explicit alert preview still works", Top(1000) == new string('R', 15));
        engine.ForcedAlert = null;
        p.Rev.UseCarData = false;
        Check("Mustang: opt out leaves generic alert enabled", Top(8152) == new string('R', 15));
        p.Rev.UseCarData = true;
        Check("Mustang: default curve and standard mapping",
            Top(8000, gear: "6", custom: Layout(car, gears: false)) == Flash && Layout(car, false).GameCycles == null &&
            Layout(car, false).Rpm.All(v => v > 0) && Layout(Car(id: "other")).GameCycles == null);
        Check("Mustang: incomplete records keep the fallback",
            Layout(Car(x => ((JObject)x["gears"]).Remove("6"))).GameCycles == null &&
            Layout(Car(x => x["gears"]["6"]["blink"][0]["pos"][1] = .41)).GameCycles == null &&
            Layout(Car(x => x["blink"][0]["rpm"] = 7700)).GameCycles == null &&
            Layout(Car(x => x["leds"][1]["stages"][0][0] = 7200)).GameCycles == null &&
            Layout(Car(x => x["blink"][0]["frames"][0]["leds"][1] = G)).GameCycles == null);
    }
}
