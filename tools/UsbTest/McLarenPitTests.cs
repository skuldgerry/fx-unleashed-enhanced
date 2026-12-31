using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using User.FXProRpmSync;
using static FeatureTests;

static class McLarenPitTests
{
    public static void Run(RpmLayout layout)
    {
        const string row = ".GG.GGGGGG.GG..";
        var green = row.Select(c => c == 'G' ? "#00FF00" : "#000000").ToList();
        var warning = row.Select((c, i) => i == 6 || i == 7 ? "#FFC000" : "#000000").ToList();
        var pit = new LimiterLook { Style = LimiterStyle.CarPattern, FromGame = true, Pattern = green,
            BySpeed = new List<LimiterSpeedLook> {
                new LimiterSpeedLook { Pattern = green },
                new LimiterSpeedLook { Pattern = warning, From = .5, Rel = true }
            } };
        var p = LightPresets.Find("synthwave").Clone();
        p.Rev.UseCarData = p.UseGameLimiter = p.SidesDarkWhileDriving = true;
        p.MaxBrightness = 47;
        p.Alerts.Clear();
        var v = new DashValues { Running = true, EngineOn = true, Game = "IRacing", CarId = "mclaren720sgt3",
            GearKey = "1", Rpm = 5350, MaxRpm = 8000, SpeedKmh = 60, PitSpeedLimit = 60, PitLimiter = true };
        var engine = new LightEngine(WheelModel.FxPro);
        LedColor[] At(double time = 10.1, CarState state = CarState.PitLimiter, bool reverse = false)
        {
            v.SessionTime = time;
            return engine.Render(p, v, layout, 123.84, reverse, LightMoment.Of(state, 0, pit));
        }
        int Rgb(LedColor c) => (c.R << 16) | (c.G << 8) | c.B;
        bool Sides(LedColor[] f, int rgb = 0) => f.Skip(17).Take(6).All(c => Rgb(c) == rgb);
        var original = At();
        Check("720S PIT: existing profiles are unchanged", Sides(original) &&
            !JsonConvert.SerializeObject(p).Contains("IRacing720SPit"));
        p.IRacing720SPit = true;
        Check("720S PIT: profile choice persists", p.Clone().IRacing720SPit &&
            JsonConvert.DeserializeObject<LightProfile>(JsonConvert.SerializeObject(p)).IRacing720SPit);
        bool Pulse(double time, bool lit)
        {
            var f = At(time);
            return Sides(f, lit ? 0xFFFFFF : 0) && f.Skip(17).Take(6).All(c => c.Brightness == (lit ? 47 : 1)) &&
                Enumerable.Range(0, f.Length).All(i => i >= 17 && i < 23 || f[i].Equals(original[i]));
        }
        Check("720S PIT: 2 Hz on the game clock, only the six side LEDs change",
            Pulse(10, true) && Pulse(10.249, true) && Pulse(10.25, false) && Pulse(10.499, false) &&
            Pulse(10.5, true) && Pulse(10.75, false) && Pulse(11, true) && Pulse(3.75, false) && Pulse(4, true));
        Check("720S PIT: fallback clock with missing time", Sides(At(double.NaN)));
        v.GearKey = "N"; v.SpeedKmh = 0;
        Check("720S PIT: engaged while stopped, also on a reversed bar", Sides(At(reverse: true), 0xFFFFFF));
        v.InPitLane = true; v.PitLimiter = false;
        Check("720S PIT: pit lane alone never activates the sides", Sides(At()) && Sides(At(state: CarState.Driving)));
        v.PitLimiter = true;
        Check("720S PIT: no override outside limiter mode", Sides(At(state: CarState.Driving)));
        v.GearKey = "1"; v.SpeedKmh = 60.5;
        var fast = At();
        Check("720S PIT: the speed warning is preserved", Sides(fast) && fast.Skip(23).Count(c => Rgb(c) == 0xFFC000) == 2);
        v.SpeedKmh = 60;
        green[4] = "#000000";
        Check("720S PIT: skip a changed pattern", Sides(At()));
        green[4] = "#00FF00";
        pit.FromGame = false;
        Check("720S PIT: a manual car override wins", Sides(At()));
        pit.FromGame = true; pit.WholeWheel = true;
        Check("720S PIT: a whole-wheel choice wins", Sides(At()));
        pit.WholeWheel = false; p.UseGameLimiter = false;
        Check("720S PIT: disabled game limiter", Sides(At()));
        p.UseGameLimiter = true; p.Rev.UseCarData = false;
        Check("720S PIT: manual shift lights", Sides(At()));
        p.Rev.UseCarData = true; v.Game = "AMS2";
        Check("720S PIT: simulator isolated", Sides(At()));
        v.Game = "IRacing"; v.CarId = "ferrari296gt3";
        Check("720S PIT: car isolated", Sides(At()));
        v.CarId = "mclaren720sgt3"; v.Preview = true;
        Check("720S PIT: no preview", Sides(At()));
        v.Preview = false; v.InMenu = true;
        Check("720S PIT: no menu", Sides(At()));
        v.InMenu = false;
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Abs, Color = "#FFB000", BlinkHz = 0,
            Groups = { LedGroup.SideLeft, LedGroup.SideRight } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Tc, Color = "#00A0FF", BlinkHz = 0,
            Groups = { LedGroup.SideRight } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.YellowFlag, Color = "#FFE000", BlinkHz = 0,
            Groups = { LedGroup.SideLeft } });
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.GreenFlag, Color = "#00FF00", BlinkHz = 0,
            Groups = { LedGroup.Rev } });
        v.AbsActive = true;
        Check("720S PIT: ABS keeps both sides in both phases", Sides(At(), 0xFFB000) && Sides(At(10.3), 0xFFB000));
        v.AbsActive = false; v.TcActive = true;
        var tc = At();
        Check("720S PIT: TC suppresses the white flash", tc.Skip(17).Take(3).All(c => Rgb(c) == 0) &&
            tc.Skip(20).Take(3).All(c => Rgb(c) == 0x00A0FF));
        v.TcActive = false; v.YellowFlag = true;
        var yellow = At();
        Check("720S PIT: flag keeps its LEDs", yellow.Skip(17).Take(3).All(c => Rgb(c) == 0xFFE000) &&
            yellow.Skip(20).Take(3).All(c => Rgb(c) == 0xFFFFFF));
        v.YellowFlag = false; v.GreenFlag = true;
        Check("720S PIT: no white sides when an alert replaces the top", Sides(At()));
    }
}
