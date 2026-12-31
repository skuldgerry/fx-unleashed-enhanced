using Newtonsoft.Json;
using System;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

static class PorscheHeadlightTests
{
    static bool Blue(LedColor c) => c.R == 37 && c.G == 137 && c.B == 255;
    static bool Pair(LedColor[] frame) => Blue(frame[17]) && Blue(frame[20]);
    public static void Run()
    {
        var p = LightPresets.Find("synthwave").Clone();
        foreach (var g in WheelModel.FxPro.Groups) p.Group(g).Effect = LightEffect.Off;
        p.SidesDarkWhileDriving = true;
        p.Alerts.Clear();
        var v = new DashValues { Running = true, EngineOn = true, Game = "IRacing", CarId = "porsche992rgt3",
            GearKey = "3", Rpm = 5100, MaxRpm = 9000, SpeedKmh = 141 };
        var e = new LightEngine();
        LedColor[] At(double time, bool pressed, CarState state = CarState.Driving)
        {
            v.SessionTime = time;
            v.Set(PorscheHeadlights.Flash, pressed);
            return e.Render(p, v, null, time, false, LightMoment.Of(state, 0, null));
        }
        Check("911 lights: no profile changes by default", !JsonConvert.SerializeObject(p).Contains("IRacingPorscheFlash") &&
              !p.Bindings().Contains(PorscheHeadlights.Flash) && !Pair(At(10.16, true)) && v.Truthy(PorscheHeadlights.OnScreen) == true);
        p.IRacingPorscheFlash = true;
        p.MaxBrightness = 48;
        Check("911 lights: clone, serialization, direct property", p.Clone().IRacingPorscheFlash &&
              JsonConvert.DeserializeObject<LightProfile>(JsonConvert.SerializeObject(p)).IRacingPorscheFlash &&
              p.Bindings().Count(k => k == PorscheHeadlights.Flash) == 1);
        Check("911 lights: absent data keeps LCD", !PorscheHeadlights.Routed(p, WheelModel.FxPro, new DashValues {
              Running = true, Game = v.Game, CarId = v.CarId }));
        var baseline = At(11.02, false);
        var tap = At(11.03, true);
        var first = At(11.15, false);
        Check("911 lights: side tops only", !Pair(tap) && Pair(first) && Enumerable.Range(0, first.Length)
            .All(i => i == 17 || i == 20 ? first[i].Equals(new LedColor(37, 137, 255, 48)) : first[i].Equals(baseline[i])));
        Check("911 lights: four 100 ms pulses at 4 Hz", new[] {11.16,11.24,11.26,11.37,11.42,11.55,11.66,11.79,11.95,12.01,12.17}
              .Select(t => Pair(At(t,false)) ? '1' : '0').SequenceEqual("11001010100"));
        Check("911 lights: held does not retrigger", Pair(At(12.17,true)) && Pair(At(12.96,true)) && !Pair(At(13.17,true)));
        At(13.27,false);
        Check("911 lights: second press restarts", Pair(At(13.42,true)) && Pair(At(13.67,false)) &&
              Pair(At(13.92,true)) && Pair(At(14.41,false)));
        v.AbsActive = true;
        Check("911 lights: ABS always wins", !Pair(At(14.44,false)));
        v.AbsActive = false;
        v.TcActive = true;
        Check("911 lights: TC always wins", !Pair(At(14.66,false)));
        v.TcActive = false;
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.Abs, BlinkHz = 0, Groups = { LedGroup.SideLeft, LedGroup.SideRight } });
        CarAbsLights.Cars.First(c => c.Id == v.CarId).Select(p.Alerts.Single(), AbsLightMode.Car);
        v.AbsActive = true;
        var both = At(15.17,true);
        Check("911 lights: no overlap with symmetric ABS", both[17].R == 255 && both[17].B == 255 && both[20].R == 255 && both[20].B == 255 && !Pair(both));
        v.AbsActive = false;
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.BlueFlag, Color = "#AABBCC", BlinkHz = 0, Groups = { LedGroup.SideLeft } });
        v.BlueFlag = true;
        var flag = At(15.42,false);
        Check("911 lights: a one-sided flag keeps both flashers off", !Blue(flag[17]) && !Blue(flag[20]) && flag[17].R == 170);
        v.BlueFlag = false;
        Check("911 lights: menu clears the series", !Pair(At(15.69,false,CarState.Menu)) && !Pair(At(15.91,false)));
        v.PitLimiter = true;
        Check("911 lights: limiter", !Pair(At(16.17,true)));
        v.PitLimiter = false;
        v.Preview = true;
        Check("911 lights: preview", !Pair(At(16.42,true)));
        v.Preview = false;
        v.Game = "Other";
        Check("911 lights: game match", !Pair(At(16.67,true)));
        v.Game = "iracing";
        v.CarId = "porsche992cup";
        Check("911 lights: exact car only", !Pair(At(16.92,true)));
        v.CarId = "PORSCHE992RGT3";
        Check("911 lights: game clock reset", Pair(At(17.16,true)) && !Pair(At(3.17,false)));
        Check("911 lights: other wheels unchanged", !PorscheHeadlights.Routed(p, WheelModel.GtNeo, v) && !PorscheHeadlights.Routed(p, WheelModel.Fx, v));
        v.Set(PorscheHeadlights.OnScreen, false);
        Check("911 lights: LCD can defer to side lamps", v.Truthy(PorscheHeadlights.OnScreen) == false);
    }
}
