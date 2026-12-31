using Newtonsoft.Json;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

// Use the 296's synthetic fixed shift row and its parsed, full-width pit animation.
static class Ferrari296PitTests
{
    public static void Run(RpmLayout layout, LimiterLook pit)
    {
        var p = LightPresets.Find("synthwave").Clone();
        p.Rev.UseCarData = p.UseGameLimiter = p.SidesDarkWhileDriving = true;
        p.MaxBrightness = 47;
        p.Alerts.Clear();
        var v = new DashValues { Running = true, EngineOn = true, Game = "IRacing", CarId = "ferrari296gt3",
            GearKey = "1", Rpm = 7100, MaxRpm = 8000, SpeedKmh = 60, PitSpeedLimit = 60, PitLimiter = true };
        var e = new LightEngine(WheelModel.FxPro);
        LedColor[] At(double time = 10.1, CarState state = CarState.PitLimiter, bool reverse = false)
        {
            v.SessionTime = time;
            return e.Render(p, v, layout, 123.84, reverse, LightMoment.Of(state, 0, pit));
        }
        int Rgb(LedColor c) => (c.R << 16) | (c.G << 8) | c.B;
        bool Sides(LedColor[] f, int rgb = 0) => f.Skip(17).Take(6).All(c => Rgb(c) == rgb);
        bool Phase(double time, bool lit)
        {
            var a = At(time);
            int colour = lit ? 0xFFFFFF : 0;
            return a.Skip(17).Take(21).All(c => Rgb(c) == colour) &&
                a.Skip(17).Take(6).All(c => c.Brightness == (lit ? 47 : 1));
        }
        var original = At();
        Check("296 PIT: existing profiles keep their original sides", Sides(original) &&
            !JsonConvert.SerializeObject(p).Contains("IRacing296Pit"));
        p.IRacing296Pit = true;
        Check("296 PIT: opt-in belongs to each profile", p.Clone().IRacing296Pit &&
            JsonConvert.DeserializeObject<LightProfile>(JsonConvert.SerializeObject(p)).IRacing296Pit);
        Check("296 PIT: full row and both sides share the clock, including dark and reset",
            Phase(10, true) && Phase(10.499, true) && Phase(10.5, false) && Phase(10.999, false) &&
            Phase(11, true) && Phase(3.75, false) && Phase(4, true) && Phase(4, true));
        var on = At(10.1);
        Check("296 PIT: only the six sides change", Enumerable.Range(0, on.Length).All(i =>
            i >= 17 && i < 23 || on[i].Equals(original[i])));
        v.GearKey = "N"; v.SpeedKmh = 0;
        Check("296 PIT: engaged while stopped, also on a reversed bar", Sides(At(reverse: true), 0xFFFFFF));
        v.InPitLane = true; v.PitLimiter = false;
        Check("296 PIT: entering pit lane alone never activates the sides", Sides(At()) && Sides(At(state: CarState.Driving)));
        v.PitLimiter = true;
        Check("296 PIT: no override outside limiter mode", Sides(At(state: CarState.Driving)));
        v.GearKey = "1"; v.SpeedKmh = 60;
        pit.FromGame = false;
        Check("296 PIT: a manual car override wins", Sides(At()));
        pit.FromGame = true; pit.WholeWheel = true;
        Check("296 PIT: a whole-wheel choice wins", Sides(At()));
        pit.WholeWheel = false; p.UseGameLimiter = false;
        Check("296 PIT: disabled game limiter", Sides(At()));
        p.UseGameLimiter = true; p.Rev.UseCarData = false;
        Check("296 PIT: manual shift lights", Sides(At()));
        p.Rev.UseCarData = true; v.Game = "AMS2";
        Check("296 PIT: simulator isolated", Sides(At()));
        v.Game = "IRacing"; v.CarId = "bmwm4gt3";
        Check("296 PIT: car isolated", Sides(At()));
        v.CarId = "ferrari296gt3"; v.Preview = true;
        Check("296 PIT: no preview", Sides(At()));
        v.Preview = false; v.InMenu = true;
        Check("296 PIT: no menu", Sides(At()));
        v.InMenu = false;
        var keep = pit.Frames[0].Pattern[3];
        pit.Frames[0].Pattern[3] = "#FF0000";
        Check("296 PIT: a new nonuniform pattern is left alone", Sides(At()));
        pit.Frames[0].Pattern[3] = keep;
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Abs, Color = "#FFB000", BlinkHz = 0,
            Groups = { LedGroup.SideLeft, LedGroup.SideRight } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Tc, Color = "#00A0FF", BlinkHz = 0,
            Groups = { LedGroup.SideRight } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.YellowFlag, Color = "#FFE000", BlinkHz = 0,
            Groups = { LedGroup.SideLeft } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.GreenFlag, Color = "#00FF00", BlinkHz = 0,
            Groups = { LedGroup.Rev } });
        v.AbsActive = true;
        Check("296 PIT: ABS keeps both sides throughout both phases", Sides(At(), 0xFFB000) && Sides(At(10.8), 0xFFB000));
        v.AbsActive = false; v.TcActive = true;
        var tc = At();
        Check("296 PIT: TC suppresses the white flash", tc.Skip(17).Take(3).All(c => Rgb(c) == 0) &&
            tc.Skip(20).Take(3).All(c => Rgb(c) == 0x00A0FF));
        v.TcActive = false; v.YellowFlag = true;
        var yellow = At();
        Check("296 PIT: the flag keeps the LEDs it claimed", yellow.Skip(17).Take(3).All(c => Rgb(c) == 0xFFE000) &&
            yellow.Skip(20).Take(3).All(c => Rgb(c) == 0xFFFFFF));
        v.YellowFlag = false; v.GreenFlag = true;
        Check("296 PIT: no white sides if an alert replaces the top", Sides(At()));
    }
}
