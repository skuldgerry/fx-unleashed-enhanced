using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

static class M4PitTests
{
    const string Off = "#000000", Green = "#00FF00", Magenta = "#FD01FF";
    static LimiterSpeedLook Step(double? offset, params string[] centre)
    {
        var dark = Enumerable.Repeat(Off, 15).ToList();
        for (int i = 0; i < centre.Length; ++i) dark[4 + i] = centre[i];
        var lit = dark.ToList();
        lit[11] = lit[12] = Magenta;
        return new LimiterSpeedLook { From = offset, Rel = true, Pattern = lit, Frames = new List<LimiterFrame> {
            new LimiterFrame { Seconds = .125, Pattern = dark }, new LimiterFrame { Seconds = .125, Pattern = lit } } };
    }

    public static void Run(RpmLayout layout)
    {
        var green = Step(null, Green, Green, Green, Green, Green, Green);
        var warning = Step(.5, "#FF0000", "#FF7A00", "#FFFF00", "#FFFF00", "#FF7A00", "#FF0000");
        var pit = new LimiterLook { Style = LimiterStyle.CarPattern, Pattern = green.Pattern, FromGame = true,
            BySpeed = new List<LimiterSpeedLook> { green, warning } };
        var p = LightPresets.Find("synthwave").Clone();
        p.Rev.UseCarData = p.UseGameLimiter = p.SidesDarkWhileDriving = true;
        p.MaxBrightness = 47;
        p.Alerts.Clear();
        var v = new DashValues { Running = true, EngineOn = true, Game = "IRacing", CarId = "bmwm4gt3",
            GearKey = "1", Rpm = 5965, MaxRpm = 7250, SpeedKmh = 60.49, PitSpeedLimit = 60, PitLimiter = true };
        var e = new LightEngine(WheelModel.FxPro);
        LedColor[] At(double time = 10.13, CarState state = CarState.PitLimiter)
        {
            v.SessionTime = time;
            return e.Render(p, v, layout, 123.04, false, LightMoment.Of(state, 0, pit));
        }
        int Rgb(LedColor c) => (c.R << 16) | (c.G << 8) | c.B;
        bool Dark(LedColor[] f) => Enumerable.Range(17, 6).All(i => Rgb(f[i]) == 0);
        bool Pulse(LedColor[] f) => Rgb(f[20]) == 0xFF0000 && Rgb(f[21]) == 0xFD01FF &&
            f[20].Brightness == 47 && f[21].Brightness == 47 && Rgb(f[22]) == 0 &&
            Enumerable.Range(17, 3).All(i => Rgb(f[i]) == 0);
        Check("M4 PIT: the existing profile is unchanged", Dark(At()) && !JsonConvert.SerializeObject(p).Contains("IRacingM4Pit"));
        p.IRacingM4Pit = true;
        Check("M4 PIT: per-profile opt-in survives a copy and a save", p.Clone().IRacingM4Pit &&
            JsonConvert.DeserializeObject<LightProfile>(JsonConvert.SerializeObject(p)).IRacingM4Pit);
        var on = At(80.125);
        Check("M4 PIT: pulsing right pair and six greens at 5965 rpm", Pulse(on) &&
            Enumerable.Range(27, 6).All(i => Rgb(on[i]) == 0x00FF00) && Rgb(on[34]) == 0xFD01FF && Rgb(on[35]) == 0xFD01FF);
        Check("M4 PIT: both pairs follow the same 125 ms half-cycle", Dark(At(80.1249)) && Pulse(At(80.2499)) && Dark(At(80.25)));
        v.SpeedKmh = 60.5;
        Check("M4 PIT: both phases of the narrow warning above pit speed", new[] { 81.04, 81.15 }.All(t =>
            At(t).Skip(27).Take(6).Select(Rgb).SequenceEqual(new[] { 0xFF0000, 0xFFF100, 0xFFFF00, 0xFFFF00, 0xFFF100, 0xFF0000 }))
            && Pulse(At(81.15)) && Dark(At(81.04)));
        Check("M4 PIT: the shared game pattern is immutable", warning.Frames.All(f => f.Pattern[5] == "#FF7A00"));
        v.InPitLane = true;
        v.PitLimiter = false;
        Check("M4 PIT: switch off in the pit lane", Dark(At()) && Dark(At(81.15, CarState.Driving)));
        v.PitLimiter = true;
        pit.FromGame = false;
        Check("M4 PIT: manual look wins", Dark(At()) && Rgb(At()[28]) == 0xFF7A00);
        pit.FromGame = true;
        p.UseGameLimiter = false;
        Check("M4 PIT: game limiter disabled", Dark(At()));
        p.UseGameLimiter = true;
        v.Game = "AMS2";
        Check("M4 PIT: other simulator", Dark(At()));
        v.Game = "IRacing";
        v.CarId = "porsche992rgt3";
        Check("M4 PIT: other iRacing car", Dark(At()));
        v.CarId = "bmwm4gt3";
        v.Preview = true;
        Check("M4 PIT: no output in the preview", Dark(At()));
        v.Preview = false;
        v.SpeedKmh = 55;
        green.Pattern[11] = "#0000FF";
        Check("M4 PIT: unknown game pattern", Dark(At()));
        green.Pattern[11] = Magenta;
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Abs, Color = "#FFB000", BlinkHz = 0,
            Groups = { LedGroup.SideLeft, LedGroup.SideRight } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Tc, Color = "#00A0FF", BlinkHz = 0, Groups = { LedGroup.SideRight } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.YellowFlag, Color = "#FFE000", BlinkHz = 0, Groups = { LedGroup.SideRight } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.GreenFlag, Color = Green, BlinkHz = 0, Groups = { LedGroup.Rev } });
        v.AbsActive = true;
        Check("M4 PIT: ABS retains both sides", At().Skip(17).Take(6).All(c => Rgb(c) == 0xFFB000));
        v.AbsActive = false;
        v.TcActive = true;
        Check("M4 PIT: TC retains the right side", At().Skip(20).Take(3).All(c => Rgb(c) == 0x00A0FF));
        v.TcActive = false;
        v.YellowFlag = true;
        Check("M4 PIT: a side alert wins even without ABS or TC", At().Skip(20).Take(3).All(c => Rgb(c) == 0xFFE000));
        v.YellowFlag = false;
        v.GreenFlag = true;
        Check("M4 PIT: no orphan pulse when a flag takes the top row", Dark(At()));
    }
}
