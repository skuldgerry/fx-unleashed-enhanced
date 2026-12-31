using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

// Mirrored synthetic rows with the same lamp counts and different clocks.
// The 992 starts dark, while the AMG starts with the entire row lit.
static class MirroredFlashTests
{
    const string Amg = "mercedesamgevogt3", Porsche = "porsche992rgt3";
    const string G = "#00FF00", B = "#0000FF", R = "#FF0000", Y = "#FFFF00";
    const string Dark = "...............", Generic = "LLLLLLLLLLLLLLL";

    static CarLightsRecord Car(string id, Action<JObject> edit = null)
    {
        bool amg = id == Amg;
        int n = amg ? 10 : 16;
        var pos = Enumerable.Range(0, n).Select(i =>
            amg ? (i + (i >= 2 ? 1 : 0) + (i >= 8 ? 1 : 0)) / 11.0 : i / 15.0).ToArray();
        string colour = amg ? R : B;
        JObject Row(int shift)
        {
            int start = shift - n * 50;
            var lit = Enumerable.Repeat(colour, n).ToArray();
            var dark = new string[n];
            return JObject.FromObject(new
            {
                range = new[] { start, shift }, steps = n / 2 + 1,
                leds = pos.Select((p, i) => new
                {
                    pos = p,
                    stages = amg && (i == 4 || i == 5)
                        ? new object[] { new object[] { shift - 100, colour } }
                        : new object[] { new object[] { start + Math.Min(i, n - 1 - i) * 100, G }, new object[] { shift, colour } }
                }),
                blink = new[] { new { rpm = shift, pos, period = .5, frames = new object[] {
                    new { s = .25, leds = amg ? lit : dark }, new { s = .25, leds = amg ? dark : lit } } } }
            });
        }
        var rev = Row(7000);
        var gears = new JObject();
        for (int i = 1; i <= 6; ++i) gears[i.ToString()] = Row(7000 + i * 100);
        rev["gears"] = gears;
        edit?.Invoke(rev);
        var record = new JObject { ["carId"] = id, ["rev"] = rev };
        if (amg)
        {
            var a = pos.Select((_, i) => i < 2 || i > 7 ? null : i % 2 == 0 ? B : Y).ToArray();
            record["limiter"] = JObject.FromObject(new
            {
                onBar = true, leds = pos.Select((p, i) => new { pos = p, colour = a[i] }),
                blink = new { period = .5, frames = new object[] {
                    new { s = .25, leds = a }, new { s = .25, leds = a.Reverse() } } }
            });
        }
        return CarLightsDatabase.ParseCar(record);
    }

    static RpmLayout Layout(CarLightsRecord car, bool usb = true) =>
        RpmLayout.FromProfile(CarLightsDatabase.ToProfile(car.Rev, car.CarId, out _), true, usb);

    public static void Run()
    {
        var model = WheelModel.FxPro;
        var e = new LightEngine(model);
        var p = LightPresets.Find("synthwave").Clone();
        p.Rev.UseCarData = p.UseGameLimiter = true;
        p.RevTint = 0;
        p.Extras = new RevExtrasOptions { PitSpeed = true };
        p.Alerts.Clear();
        var alert = new AlertRule { Trigger = AlertTrigger.RevLimiter, Color = "#FF0020", BlinkHz = 0,
            Groups = { LedGroup.Rev, LedGroup.ButtonsLeft } };
        p.Alerts.Add(alert);
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Abs, Color = "#FFB000", BlinkHz = 0,
            Groups = { LedGroup.SideLeft, LedGroup.SideRight } });
        char Code(LedColor c) => (c.R << 16 | c.G << 8 | c.B) switch {
            0 => '.', 0x00FF00 => 'G', 0x0000FF => 'B', 0xFF0000 => 'R', 0xFFFF00 => 'Y',
            0xFF0020 => 'L', 0xFFB000 => 'A', _ => '?'
        };
        foreach (var id in new[] { Amg, Porsche })
        {
            var car = Car(id);
            var layout = Layout(car);
            bool amg = id == Amg;
            var pit = CarLightsDatabase.ToLimiter(car);
            LedColor[] frame = null;
            bool bias = false;
            double maxRpm = 7100;
            string Top(int rpm, double clock, string gear = "1", bool limit = false, RpmLayout map = null)
            {
                var m = LightMoment.Of(limit ? CarState.PitLimiter : CarState.Driving, 0, pit);
                m.Extras = new RevExtrasInput { PitSpeedKmh = 60, BiasShown = bias };
                frame = e.Render(p, new DashValues { Running = true, EngineOn = true, AbsActive = true, MaxRpm = maxRpm,
                    Rpm = rpm, GearKey = gear, SpeedKmh = limit ? 59 : 200, InPitLane = limit, PitLimiter = limit, SessionTime = clock },
                    map ?? layout, .13, false, m);
                return new string(model.Leds(LedGroup.Rev).Select(i => Code(frame[i])).ToArray());
            }
            string solid = amg ? ".RR.RRRRRR.RR.." : "BBBBBBBBBBBBBBB";
            double light = amg ? 1 : 1.25, off = amg ? 1.25 : 1;
            for (int i = 1; i <= 6; ++i)
            {
                int shift = 7000 + i * 100;
                string gear = i.ToString();
                Check(id + ": both halves and both sides of the threshold in " + gear,
                    Top(shift - 1, light, gear) == (amg ? ".GG.GGRRGG.GG.." : "GGGGGGGGGGGGGGG") &&
                    Top(shift, light, gear) == solid && Top(shift, off, gear) == Dark);
            }
            Check(id + ": button and side alerts survive the dark half",
                model.AlertLeds(LedGroup.ButtonsLeft).Count(i => Code(frame[i]) == 'L') == 6 &&
                model.Leds(LedGroup.SideLeft).Concat(model.Leds(LedGroup.SideRight)).All(i => Code(frame[i]) == 'A'));
            Check(id + ": changing the shift point preserves the clock",
                Top(7200, light, map: layout.Offset(100)) == solid && Top(7200, off, map: layout.Offset(100)) == Dark);
            // Keep the entire sequence below the generic near-shift guard for this test.
            p.Extras.BrakeBias = bias = true;
            maxRpm = 10000;
            int first = amg ? 6600 : 6300;
            Check(id + ": BB pointer gives way at the first pair and returns below it",
                Top(first - 1, light).Contains("A") && Top(first, light).Count(c => c == 'G') == 2 &&
                Top(first, light).Count(c => c != '.') == 2 && Top(first - 1, light).Contains("A"));
            Check(id + ": BB pointer uses the current gear and its offset",
                Top(first + 499, light, "6").Contains("A") && Top(first + 500, light, "6").Count(c => c == 'G') == 2 &&
                Top(first + 99, light, map: layout.Offset(100)).Contains("A") &&
                Top(first + 100, light, map: layout.Offset(100)).Count(c => c == 'G') == 2);
            Check(id + ": BB pointer does not fill the dark half of the flash",
                Top(7100, light) == solid && Top(7100, off) == Dark);
            Check(id + ": BB pointer stays available for an ordinary layout",
                Top(first + 120, light, map: Layout(car, false)).Contains("A"));
            p.Extras.BrakeBias = bias = false;
            maxRpm = 7100;
            if (amg)
            {
                Check("AMG: five pairs and both gaps preserved",
                    Enumerable.Range(0, 5).All(i => Top(6600 + 100 * i, light).Count(c => c != '.') == (i + 1) * 2));
                Check("AMG: six alternating pit lamps",
                    Top(4500, 1, limit: true) == "....BYBYBY....." && Top(4500, 1.25, limit: true) == "....YBYBYB.....");
            }
            else
            {
                var old = p.Limiter;
                p.Limiter = new LimiterLook { Style = LimiterStyle.Solid, Colors = new System.Collections.Generic.List<string> { R } };
                string expected = Top(6600, 1);
                Check("992: limiter leaves live shift lights and dark intervals on the rev bar",
                    expected.Contains("G") && expected.Contains(".") && Top(6600, 1, limit: true) == expected &&
                    Top(4500, 1, limit: true) == Dark && Top(7100, light, limit: true) == solid &&
                    Top(7100, off, limit: true) == Dark);
                const string red = "RRRRRRRRRRRRRRR";
                p.UseGameLimiter = false;
                string pointer = new string(RevBars.PitSpeed(15, 59, 60, 90).Select(Code).ToArray());
                Check("992: the manual pit speed pointer is still available", Top(6600, 1, limit: true) == pointer);
                p.Extras.PitSpeed = false; // isolate each preset from the independent speed pointer
                Check("992: disabling the game limiter restores the preset", Top(6600, 1, limit: true) == red);
                p.UseGameLimiter = true;
                pit = p.Limiter;
                Check("992: a per-car limiter has priority", Top(6600, 1, limit: true) == red);
                p.Extras.PitSpeed = true;
                pit.FromGame = true;
                Check("992: a future explicit game pattern has priority", Top(6600, 1, limit: true) == red);
                pit.FromGame = false;
                p.Extras.PitSpeed = false;
                pit = null;
                p.Limiter.WholeWheel = true;
                Check("992: a whole-wheel choice is retained", Top(6600, 1, limit: true) == red);
                p.Limiter.WholeWheel = false;
                Check("992: incomplete flash data leaves pit fallback intact",
                    Top(6600, 1, limit: true, map: Layout(Car(id, x => ((JObject)x["gears"]).Remove("6")))) == red);
                p.Limiter = old;
                p.Extras.PitSpeed = true;
            }
            e.ForcedAlert = alert;
            Check(id + ": manual alert preview remains available", Top(1300, off) == Generic);
            e.ForcedAlert = null;
            p.Rev.UseCarData = false;
            Check(id + ": manual layouts retain the generic warning", Top(7300, off) == Generic);
            p.Rev.UseCarData = true;
            Check(id + ": incomplete data and standard mode keep their ordinary mapping",
                Layout(car, false).GameCycles == null &&
                Layout(Car(id, x => ((JObject)x["gears"]).Remove("6"))).GameCycles == null &&
                Layout(Car(id, x => x["gears"]["1"]["blink"][0]["pos"][1] = .41)).GameCycles == null &&
                Layout(Car(id, x => x["blink"][0]["frames"][0]["leds"][1] = G)).GameCycles == null &&
                Layout(Car(id, x => x["leds"][0]["stages"][0][0] = 6789)).GameCycles == null);
        }
    }
}
