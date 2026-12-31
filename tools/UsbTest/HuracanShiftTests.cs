using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

// A steady last step has no blink clock. It still owns the shift row.
static class HuracanShiftTests
{
    const string Id = "lamborghinievogt3";
    const string G = "#00FF00", B = "#0000FF", R = "#FF0000", Y = "#FFFF00";
    const string Dark = "...............", Generic = "LLLLLLLLLLLLLLL", Solid = ".BB.BBBBBB.BB..";

    static CarLightsRecord Car(Action<JObject> edit = null, string id = Id)
    {
        var pos = Enumerable.Range(0, 10).Select(i =>
            (i + (i >= 2 ? 1 : 0) + (i >= 8 ? 1 : 0)) / 11.0).ToArray();
        var rev = JObject.FromObject(new
        {
            range = new[] { 6000, 6900 }, steps = 10,
            leds = pos.Select((p, i) => new
            {
                pos = p,
                stages = i == 9 ? new object[] { new object[] { 6900, B } }
                    : new object[] { new object[] { 6000 + i * 100, i < 4 ? G : i < 6 ? Y : R }, new object[] { 6900, B } }
            })
        });
        edit?.Invoke(rev);
        var pit = pos.Select((_, i) => i >= 2 && i <= 7 ? B : null).ToArray();
        var limiter = JObject.FromObject(new
        {
            onBar = true, leds = pos.Select((p, i) => new { pos = p, colour = pit[i] }),
            blink = new { period = .5, frames = new object[] {
                new { s = .25, leds = new string[10] }, new { s = .25, leds = pit } } }
        });
        return CarLightsDatabase.ParseCar(new JObject { ["carId"] = id, ["rev"] = rev, ["limiter"] = limiter });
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
        var car = Car();
        var layout = Layout(car);
        var pit = CarLightsDatabase.ToLimiter(car);
        LedColor[] frame = null;
        bool bias = false;
        double maxRpm = 10000;
        string Top(int rpm, double clock, string gear = "1", bool limit = false, RpmLayout map = null)
        {
            var m = LightMoment.Of(limit ? CarState.PitLimiter : CarState.Driving, 0, pit);
            m.Extras = new RevExtrasInput { PitSpeedKmh = 60, BiasShown = bias };
            frame = e.Render(p, new DashValues { Running = true, EngineOn = true, AbsActive = true, MaxRpm = maxRpm,
                Rpm = rpm, GearKey = gear, SpeedKmh = limit ? 59 : 200, InPitLane = limit, PitLimiter = limit, SessionTime = clock },
                map ?? layout, .13, false, m);
            return new string(model.Leds(LedGroup.Rev).Select(i => Code(frame[i])).ToArray());
        }
        Check("Huracan: fixed row and no timed blink",
            layout.FlashRpm == 6900 && layout.FlashBlinkUnits == 0 && layout.GameCycles?.Length == 1);
        const string row = ".GG.GGYYRR.RB..";
        var slots = Enumerable.Range(0, 15).Where(k => row[k] != '.').ToArray();
        var lit = Dark.ToCharArray();
        for (int i = 0; i < slots.Length; ++i)
        {
            int rpm = 6000 + i * 100;
            string before = new string(lit);
            lit[slots[i]] = row[slots[i]];
            Check("Huracan: each side of " + rpm + " rpm", Top(rpm - 1, 1) == before &&
                Top(rpm, 1) == (i == 9 ? Solid : new string(lit)));
        }
        maxRpm = 6900;
        Check("Huracan: no extra red warning in any gear", Enumerable.Range(1, 6).All(g =>
            Top(6899, 1, g.ToString()) == ".GG.GGYYRR.R..." &&
            Top(6900, 1.25, g.ToString()) == Solid && Top(7200, 4.875, g.ToString()) == Solid));
        Check("Huracan: ABS sides and other alert targets retained",
            model.AlertLeds(LedGroup.ButtonsLeft).Count(i => Code(frame[i]) == 'L') == 6 &&
            model.Leds(LedGroup.SideLeft).Concat(model.Leds(LedGroup.SideRight)).All(i => Code(frame[i]) == 'A'));
        Check("Huracan: six central pit lamps and an empty half",
            Top(3000, 1, limit: true) == Dark && Top(3000, 1.25, limit: true) == "....BBBBBB.....");
        maxRpm = 10000;
        p.Extras.BrakeBias = bias = true;
        Check("Huracan: shift lamps take priority starting at the first one",
            Top(5999, 1).Contains("A") && Top(6000, 1) == ".G............." && Top(6900, 1) == Solid);
        bias = false;
        Check("Huracan: offsets move the whole sequence", Top(6999, 1, map: layout.Offset(100)) == ".GG.GGYYRR.R..." &&
            Top(7000, 1, map: layout.Offset(100)) == Solid);
        maxRpm = 6900;
        p.Rev.UseCarData = false;
        Check("Huracan: manual layouts retain the generic warning", Top(7100, 1) == Generic);
        p.Rev.UseCarData = true;
        e.ForcedAlert = alert;
        Check("Huracan: manual alert preview remains available", Top(1300, 1) == Generic);
        e.ForcedAlert = null;
        Check("Huracan: unchanged mapping outside a complete steady sequence",
            Layout(car, false).GameCycles == null && Layout(Car(id: "other")).GameCycles == null &&
            Layout(Car(x => x["leds"][2]["stages"][1][1] = R)).GameCycles == null &&
            Layout(Car(x => x["leds"][8]["stages"][0][0] = 6050)).GameCycles == null &&
            Layout(Car(x => x["leds"][9]["stages"][0][0] = 7000)).GameCycles == null &&
            Layout(Car(x => x["colourGuessed"] = true)).GameCycles == null &&
            Layout(Car(x => x["leds"][3]["pos"] = .50)).GameCycles == null);
    }
}
