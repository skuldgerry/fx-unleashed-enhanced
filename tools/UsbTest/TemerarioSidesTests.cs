using Newtonsoft.Json;
using System;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

static class TemerarioSidesTests
{
    static char Code(LedColor c) => (c.R << 16 | c.G << 8 | c.B) switch {
        0 => '.', 0x0096FF => 'B', 0xFF0000 => 'R', 0xFFFFFF => 'W', 0xFC01FF => 'M',
        0xFFFF00 => 'Y', 0xFFB000 => 'A', 0x00FF00 => 'G', 0x0000FF => 'F', _ => '?'
    };

    static DashValues Car(double t) => new DashValues {
        Game = "IRacing", CarId = TemerarioSides.CarId, Running = true, EngineOn = true, GearKey = "5",
        Rpm = 7500, MaxRpm = 8000, SpeedKmh = 190, PitSpeedLimit = 60, SessionTime = t
    };

    public static void Run(RpmLayout layout, LimiterLook pit)
    {
        const string off = "......";
        var p = LightPresets.Find("synthwave").Clone();
        p.Rev.UseCarData = p.UseGameLimiter = p.SidesDarkWhileDriving = true;
        p.RevTint = 0;
        p.Alerts.Clear();
        var e = new LightEngine(WheelModel.FxPro);
        var v = Car(1.1);
        string Draw(double t, bool reverse = false, LimiterLook mode = null)
        {
            v.SessionTime = t;
            var m = LightMoment.Of(v.PitLimiter ? CarState.PitLimiter : CarState.Driving, 0, mode);
            var f = e.Render(p, v, layout, t, reverse, m);
            return new string(f.Skip(17).Take(6).Select(Code).ToArray());
        }
        Check("Temerario: opt-in, absent from old profiles", Draw(1.1) == off &&
            !JsonConvert.SerializeObject(p).Contains("IRacingTemerarioSides"));
        p.IRacingTemerarioSides = true;
        Check("Temerario: survives profile copy", p.Clone().IRacingTemerarioSides);
        Check("Temerario: both sides follow the blue row", Draw(1.1) == "BBBBBB" && Draw(1.3) == off);
        Check("Temerario: reverse uses the same phase", Draw(1.55, true) == "BBBBBB" && Draw(1.8, true) == off);
        v.Rpm = 7990;
        Check("Temerario: red at the limiter", Draw(2.1) == "RRRRRR" && Draw(2.3) == off);
        v.GearKey = "6"; v.Rpm = 7550;
        Check("Temerario: no blue below sixth gear threshold", Draw(2.6) == off);
        v.Rpm = 7600;
        Check("Temerario: sixth gear threshold", Draw(2.65) == "BBBBBB");
        v.CarId = "lamborghinihuracangt3evo";
        Check("Temerario: no Huracan cross-talk", Draw(3.1) == off);
        v.CarId = TemerarioSides.CarId;
        v.Game = "Other";
        Check("Temerario: only iRacing", Draw(3.15) == off);
        v.Game = "iRacing"; v.Preview = true;
        Check("Temerario: no preview", Draw(3.2) == off);
        v.Preview = false;
        v.InMenu = true;
        Check("Temerario: no garage flash", Draw(3.55) == off);
        v.InMenu = false;
        v.PitLimiter = true; v.SpeedKmh = 60; v.Rpm = 4150; v.GearKey = "1";
        Check("Temerario: magenta pit row", Draw(4.1, false, pit) == "MMMMMM");
        var edge = new LimiterLook { Style = LimiterStyle.CarPattern, FromGame = true,
            Pattern = pit.Pattern.Select((c, i) => i == 1 || i == 12 ? c : "#000000").ToList() };
        Check("Temerario: shorter pit phase", Draw(4.2, false, edge) == ".MM.MM");
        edge.FromGame = false;
        Check("Temerario: manual limiter stays manual", Draw(4.25, false, edge) == off);
        p.UseGameLimiter = false;
        Check("Temerario: pit switch off", Draw(4.3, false, pit) == off);
        p.UseGameLimiter = true;
        v.PitLimiter = false; v.InPitLane = true;
        Check("Temerario: lane alone does not light the sides", Draw(4.35) == off);
        v.InPitLane = false; v.GearKey = "N"; v.Rpm = 1316; v.SpeedKmh = 0;
        Check("Temerario: stopped, white in the first half second", Draw(5.1) == "WWWWWW" && Draw(5.6) == off);
        v.EngineOn = false;
        Check("Temerario: key off", Draw(6.1) == off);
        v.EngineOn = true;
        Check("Temerario: reset logo suppresses white", Draw(6.2) == off && Draw(12.05) == off && Draw(12.2) == "WWWWWW");
        Check("Temerario: time rewind suppresses white", Draw(1.2) == off);
        v = Car(13.1);
        var abs = new AlertRule { Trigger = AlertTrigger.Abs, BlinkHz = 0, Color = "#FFB000",
            Groups = { LedGroup.SideLeft, LedGroup.SideRight } };
        p.Alerts.Add(abs);
        v.AbsActive = true;
        Check("Temerario: ABS profile wins even with a shift", Draw(13.1) == "AAAAAA");
        var model = CarAbsLights.Cars.Single(c => c.Id == TemerarioSides.CarId);
        model.Select(abs, AbsLightMode.Car);
        Check("Temerario: global ABS mirrors the two yellow ends", Draw(13.15) == "Y.YY.Y");
        p.IRacingTemerarioSides = false;
        Check("Temerario: ABS pattern independent of shift switch", Draw(13.2) == "Y.YY.Y");
        model.Select(abs, AbsLightMode.Profile);
        Check("Temerario: restoring the profile restores amber", Draw(13.3) == "AAAAAA");
        p.IRacingTemerarioSides = true;
        v.AbsActive = false;
        var tc = new AlertRule { Trigger = AlertTrigger.Tc, BlinkHz = 0, Color = "#00FF00",
            Groups = { LedGroup.SideLeft, LedGroup.SideRight } };
        p.Alerts.Add(tc);
        v.TcActive = true;
        Check("Temerario: TC keeps its targets", Draw(13.55) == "GGGGGG");
        v.TcActive = false;
        var flag = new AlertRule { Trigger = AlertTrigger.BlueFlag, BlinkHz = 0, Color = "#0000FF",
            Groups = { LedGroup.Rev } };
        p.Alerts.Add(flag);
        e.ForcedAlert = flag;
        Check("Temerario: bar warning hides mirrored flashes", Draw(13.6) == off);
        flag.Groups.Clear(); flag.Groups.Add(LedGroup.SideRight);
        Check("Temerario: targeted side warning wins", Draw(13.65) == "BBBFFF");
        e.ForcedAlert = null;
        p.Rev.UseCarData = false;
        Check("Temerario: requires the car's shift row", Draw(14.1) == off);
        Instruments();
    }

    static void Instruments()
    {
        const string beam = TemerarioInstruments.Beam, wiper = TemerarioInstruments.Wiper;
        const string gain = TemerarioInstruments.GainLoss, sign = TemerarioInstruments.Sign;
        const string opt = TemerarioInstruments.Optimal, best = TemerarioInstruments.Best;
        var deps = TemerarioInstruments.Expand(new[] { gain, sign, beam, wiper }).ToArray();
        Check("Temerario: inputs are requested only once", deps.Length == 11 && deps.Distinct().Count() == deps.Length);
        Check("Temerario: other dashboards unchanged", TemerarioInstruments.Expand(new[] { "speed", "rpm" })
            .SequenceEqual(new[] { "speed", "rpm" }));
        var instruments = new TemerarioInstruments();
        DashValues At(double t, bool press = false, bool toggle = false, bool sweep = false)
        {
            var v = Car(t);
            v.Set(PorscheHeadlights.Flash, press);
            v.Set(TemerarioInstruments.Toggle, toggle);
            v.Set(TemerarioInstruments.Sweep, sweep);
            instruments.Sample(v);
            return v;
        }
        Check("Temerario: no flash before a tap", At(3).Truthy(beam) == false);
        Check("Temerario: a single telemetry update holds the lamp",
            At(3.017, true).Truthy(beam) == true && At(3.7).Truthy(beam) == true && At(3.767).Truthy(beam) == false);
        Check("Temerario: held press lights up once",
            At(4, true).Truthy(beam) == true && At(4.76, true).Truthy(beam) == false);
        Check("Temerario: separate presses retrigger",
            At(5).Truthy(beam) == false && At(5.1, true).Truthy(beam) == true &&
            At(5.2).Truthy(beam) == true && At(5.3, true).Truthy(beam) == true && At(6).Truthy(beam) == true);
        Check("Temerario: clock change clears flash", At(1).Truthy(beam) == false);
        Check("Temerario: single sweep", At(2, sweep: true).Truthy(wiper) == true &&
            At(2.5).Truthy(wiper) == true && At(2.75).Truthy(wiper) == false);
        Check("Temerario: switch stays visible while active", At(3, toggle: true).Truthy(wiper) == true &&
            At(3.85, toggle: true).Truthy(wiper) == true && At(3.9).Truthy(wiper) == false);
        var other = Car(4); other.CarId = "other"; other.Set(PorscheHeadlights.Flash, true);
        instruments.Sample(other);
        Check("Temerario: LCD isolated by car", !other.Has(beam) && !other.Has(wiper) && !other.Has(sign));
        bool Delta(double x, bool ok, double y, bool refOk, string text, int colour)
        {
            var v = Car(10);
            v.Set(opt, x); v.Set(opt + "_OK", ok);
            v.Set(best, y); v.Set(best + "_OK", refOk);
            instruments.Sample(v);
            return (string)v.Raw(gain) == text && v.Number(sign) == colour;
        }
        Check("Temerario: sector reference before a complete lap", Delta(-.233, true, 0, false, "-000:23", -1));
        Check("Temerario: clear invalid references", Delta(999, false, 50, false, "000:00", 0));
        Check("Temerario: priority, loss and no added plus sign", Delta(2.01, true, -2, true, "002:01", 1));
        Check("Temerario: valid best fallback", Delta(0, false, -1.057, true, "-001:06", -1));
        Check("Temerario: corrupt optimal fallback", Delta(double.NaN, true, .005, true, "000:01", 1));
        Check("Temerario: delta carry", Delta(-1.999, true, 0, false, "-002:00", -1));
        Check("Temerario: sub-centisecond advantage", Delta(-.0007, true, 0, false, "-000:00", -1));
        var race = Car(12);
        race.Set("bestLapTime", 473.121);
        race.Set(opt + "_OK", true); race.Set(opt, -.993);
        race.Set(best + "_OK", true); race.Set(best, -.648);
        instruments.Sample(race);
        Check("Temerario: predicted lap uses a consistent reference",
            Math.Abs((race.Number(TemerarioInstruments.Predicted) ?? 0) - 472.473) < .00001);
        race.Set(best + "_OK", false);
        instruments.Sample(race);
        Check("Temerario: no sector shortcut on a missing lap delta", race.Number(TemerarioInstruments.Predicted) == 473.121);
        var invalid = Car(13);
        invalid.Set("bestLapTime", 475.0);
        instruments.Sample(invalid);
        Check("Temerario: missing channels leave neutral and a useful prediction",
            invalid.Number(TemerarioInstruments.Predicted) == 475 && invalid.Number(sign) == 0 &&
            (string)invalid.Raw(gain) == "000:00");
        Check("Temerario: no clipping", Delta(999.996, true, double.PositiveInfinity, true, "000:00", 0));
    }
}
