using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

static class MultiBlinkTests
{
    const string Id = "lamborghinitemerariogt3", Blue = "#0096FF", Red = "#FF0000";

    // A small synthetic row with independent per-gear timings. No game files are needed.
    static JObject Curve(int shift, double lit = .25)
    {
        double[] pos = { 0, .34, .66, 1 };
        object Cycle(int rpm, string colour) => new
        {
            rpm, pos, period = .5,
            frames = new object[] {
                new { s = lit, leds = Enumerable.Repeat(colour, pos.Length).ToArray() },
                new { s = .5 - lit, leds = new string[pos.Length] }
            }
        };
        return JObject.FromObject(new
        {
            range = new[] { 6000, 7990 },
            leds = pos.Select((p, i) => new { pos = p, stages = new object[] {
                new object[] { 6000 + i * 100, "#00FF00" }, new object[] { shift, Blue }, new object[] { 7990, Red }
            } }),
            blink = new[] { Cycle(shift, Blue), Cycle(7990, Red) }
        });
    }

    static RpmLayout Layout(Action<JObject> edit = null, bool exact = true, string id = Id)
    {
        var row = Curve(7400);
        row["gears"] = new JObject { ["5"] = Curve(7350), ["6"] = Curve(7950, .15) };
        edit?.Invoke(row);
        var car = CarLightsDatabase.ParseCar(new JObject { ["carId"] = id, ["rev"] = row });
        return RpmLayout.FromProfile(CarLightsDatabase.ToProfile(car.Rev, id, out _), true, exact);
    }

    static CarLightsRecord Banked(Action<JObject> edit = null)
    {
        double[] pos = { 0, .16, .26, .35, .45, .55, .65, .74, .84, 1 };
        JObject Row(int shift)
        {
            object Flash(int rpm, string colour) => new
            {
                rpm, pos, period = .5, frames = new object[] {
                    new { s = .25, leds = Enumerable.Repeat(colour, 10) },
                    new { s = .25, leds = new string[10] } }
            };
            return JObject.FromObject(new
            {
                range = new[] { 6000, 7990 }, steps = 10,
                leds = pos.Select((p, i) => new
                {
                    pos = p,
                    stages = new object[] { new object[] { 5900 + 100 * i, "#00FF00" }, new object[] { shift, Blue },
                        new object[] { 7990, Red } }.Skip(i == 0 || i == 9 ? 1 : 0)
                }),
                blink = new[] { Flash(shift, Blue), Flash(7990, Red) }
            });
        }
        var rev = Row(7400);
        var gears = new JObject();
        for (int i = 1; i <= 6; ++i) gears[i.ToString()] = Row(7000 + i * 100);
        rev["gears"] = gears;
        edit?.Invoke(rev);
        return CarLightsDatabase.ParseCar(JObject.FromObject(new {
            carId = Id, rev, limiter = new { onBar = true, leds = pos.Select(p => new { pos = p, colour = "#FC01FF" }) }
        }));
    }

    public static void Run()
    {
        var layout = Layout();
        var engine = new LightEngine(WheelModel.FxPro);
        var p = LightPresets.Find("synthwave").Clone();
        p.Rev.UseCarData = true;
        p.RevTint = 0;
        var alarm = new AlertRule { Trigger = AlertTrigger.RevLimiter, Color = "#FF0020", BlinkHz = 0,
            Groups = { LedGroup.Rev, LedGroup.Buttons } };
        p.Alerts.Clear();
        p.Alerts.Add(alarm);
        LedColor[] Draw(string gear, double rpm, double clock, RpmLayout custom = null, bool reversed = false) =>
            engine.Render(p, new DashValues { Running = true, EngineOn = true, MaxRpm = 8000, Rpm = rpm,
                GearKey = gear, SpeedKmh = 200, SessionTime = clock }, custom ?? layout, .37, reversed, LightMoment.Of(CarState.Driving));
        bool Row(LedColor[] frame, int rgb) => frame.Skip(23).Take(15).All(c => (c.R << 16 | c.G << 8 | c.B) == rgb);

        var banked = Banked();
        CarLedProfile Data(CarLightsRecord car) => CarLightsDatabase.ToProfile(car.Rev, car.CarId, out _);
        var centred = RpmLayout.FromProfile(Data(banked), true, true);
        string Lamps(int rpm, string gear = "5", double t = 1.1, RpmLayout map = null)
        {
            var f = Draw(gear, rpm, t, map ?? centred);
            char Code(LedColor c) => (c.R << 16 | c.G << 8 | c.B) switch {
                0 => '.', 0x00FF00 => 'G', 0x0096FF => 'B', 0xFF0000 => 'R', _ => '?'
            };
            return new string(WheelModel.FxPro.Leds(LedGroup.Rev).Select(i => Code(f[i])).ToArray());
        }
        Check("two flashes: eight central steps without duplication", Enumerable.Range(0, 9)
            .All(i => Lamps(5900 + i * 100) == "..." + new string('G', i) + new string('.', 12 - i)));
        for (int i = 1; i <= 6; ++i)
        {
            int shift = 7000 + i * 100;
            string gear = i.ToString();
            Check("two flashes: separated outer banks in gear " + gear,
                Lamps(shift - 1, gear) == "...GGGGGGGG...." &&
                Lamps(shift, gear) == ".B.BBBBBBBB.B.." && Lamps(shift, gear, 1.25) == "..............." &&
                Lamps(7989, gear) == ".B.BBBBBBBB.B.." && Lamps(7990, gear) == ".R.RRRRRRRR.R.." &&
                Lamps(7990, gear, 1.25) == "...............");
        }
        Check("two flashes: calibration preserves both gaps",
            Lamps(7600, map: centred.Offset(100)) == ".B.BBBBBBBB.B.." &&
            Lamps(8090, map: centred.Offset(100)) == ".R.RRRRRRRR.R..");
        var bankedPit = CarLightsDatabase.ToLimiter(banked);
        TemerarioSidesTests.Run(centred, bankedPit);
        Check("two flashes: pit lights share the same two gaps", string.Concat(bankedPit.Pattern.Select(c =>
            c == "#FC01FF" ? 'M' : '.')) == ".M.MMMMMMMM.M..");
        Check("two flashes: partial or malformed data keeps the ordinary map",
            !Data(Banked(r => ((JObject)r["gears"]).Remove("6"))).FixedShiftRow &&
            !Data(Banked(r => r["gears"]["1"]["leds"][3]["stages"][0][0] = 6050)).FixedShiftRow &&
            !Data(Banked(r => r["gears"]["2"]["blink"][0]["pos"][1] = .2)).FixedShiftRow);
        Check("two flashes: default and gear thresholds", layout.ShiftRpm == 7400 && layout.ForGear("5").ShiftRpm == 7350 &&
            layout.ForGear("6").ShiftRpm == 7950 && layout.ForGear("2").ShiftRpm == 7400);
        Check("two flashes: 5th below / at shift", Row(Draw("5", 7349, 1.1), 0x00FF00) && Row(Draw("5", 7350, 1.1), 0x0096FF));
        Check("two flashes: dark half uses the game's clock", Row(Draw("5", 7350, 1.25), 0) && Row(Draw("5", 7540, 1.5), 0x0096FF));
        Check("two flashes: per-gear duration / different threshold", Row(Draw("6", 7950, 1.2), 0) && Row(Draw("5", 7950, 1.2), 0x0096FF));
        Check("two flashes: clean 6th before the flash", Row(Draw("6", 7949, 1.05), 0x00FF00));
        Check("two flashes: blue then red on the same clock", Row(Draw("6", 7989, 1.05), 0x0096FF) &&
            Row(Draw("6", 7990, 1.05), 0xFF0000) && Row(Draw("6", 8010, 1.2), 0));
        Check("two flashes: red survives reversal", Row(Draw("5", 7990, 2.0, null, true), 0xFF0000));
        Check("two flashes: offset moves both stages", Row(Draw("5", 7449, 1.1, layout.Offset(100)), 0x00FF00) &&
            Row(Draw("5", 8089, 1.1, layout.Offset(100)), 0x0096FF) && Row(Draw("5", 8090, 1.1, layout.Offset(100)), 0xFF0000));
        var adjusted = CarOverride.Calibrate(layout, new Dictionary<string, int> { ["5"] = 7300, ["6"] = 7900 });
        Check("two flashes: calibrated gear timing", Row(Draw("6", 7900, 1.2, adjusted), 0) &&
            Row(Draw("6", 7940, 1.1, adjusted), 0xFF0000));
        var atLimit = Draw("5", 7990, 1.1);
        Check("two flashes: generic warning still works on buttons", WheelModel.FxPro.Leds(LedGroup.Buttons)
            .Any(i => atLimit[i].R == 255 && atLimit[i].B == 32));
        engine.ForcedAlert = alarm;
        Check("two flashes: manual alert preview remains available", Row(Draw("5", 7300, 1.1), 0xFF0020));
        engine.ForcedAlert = null;
        p.Rev.UseCarData = false;
        Check("two flashes: profile controls the bar with car data off", Row(Draw("5", 7990, 1.1), 0xFF0020));
        p.Rev.UseCarData = true;
        Check("two flashes: SimPro and other records unchanged", Layout(exact: false).FlashRpm == 7990 &&
            Layout(id: "other").GameCycles == null && Row(Draw("5", 7990, 1.1, Layout(id: "other")), 0xFF0020));
        var pit = new LimiterLook { Style = LimiterStyle.CarPattern, Pattern = Enumerable.Repeat("#FC01FF", 15).ToList(), FromGame = true };
        p.UseGameLimiter = true;
        p.Extras = new RevExtrasOptions { PitSpeed = true };
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Abs, Color = "#FFB000", BlinkHz = 0,
            Groups = { LedGroup.SideLeft, LedGroup.SideRight } });
        LedColor[] Lane(bool lane, bool limiter)
        {
            var moment = LightMoment.Of(limiter ? CarState.PitLimiter : CarState.Driving, 0, pit);
            moment.Extras = new RevExtrasInput { PitSpeedKmh = 60 };
            return engine.Render(p, new DashValues { Running = true, EngineOn = true, MaxRpm = 8000, Rpm = 7400,
                GearKey = "5", SpeedKmh = 59, InPitLane = lane, PitLimiter = limiter, AbsActive = true, SessionTime = 1.1 },
                layout, 1.1, false, moment);
        }
        Check("two flashes: lane alone keeps the shift lights", Row(Lane(true, false), 0x0096FF));
        Check("two flashes: game pit lights anywhere with the switch on", Row(Lane(true, true), 0xFC01FF) && Row(Lane(false, true), 0xFC01FF));
        foreach (bool on in new[] { true, false })
        {
            var f = Lane(true, on);
            Check("two flashes: ABS keeps both sides, limiter " + on, WheelModel.FxPro.Leds(LedGroup.SideLeft)
                .Concat(WheelModel.FxPro.Leds(LedGroup.SideRight)).All(i => f[i].R == 255 && f[i].G == 176 && f[i].B == 0));
        }
        p.UseGameLimiter = false;
        Check("two flashes: opting out restores the speed pointer", !Row(Lane(true, false), 0x0096FF));
        Check("two flashes: bad positions disable the entire sequence", Layout(r => r["gears"]["6"]["blink"][1]["pos"][1] = .8).GameCycles == null);
        Check("two flashes: invalid ordering or frames use single-flash fallback", Layout(r => r["blink"][1]["rpm"] = 7300).FlashRpm == 7990 &&
            Layout(r => r["blink"][1]["frames"][1]["s"] = 0).GameCycles == null &&
            Layout(r => r["blink"][1]["frames"][0]["leds"] = new JArray()).GameCycles == null);
    }
}
