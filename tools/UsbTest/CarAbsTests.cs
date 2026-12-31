using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

// The live input is one bit. These patterns must not depend on yaw, steering or data only found in a replay.
static class CarAbsTests
{
    const string Amg = "mercedesamgevogt3", Porsche = "porsche992rgt3", Ford = "fordmustanggt3", McLaren = "mclaren720sgt3";
    const string Dark = "...............", Row = ".MM..CCCC..MM..";
    static char Code(LedColor c) => (c.R << 16 | c.G << 8 | c.B) switch
    {
        0 => '.', 0xFF00FF => 'M', 0x00FFFF => 'C', 0xFFB000 => 'A', 0x00FF00 => 'G', 0x0000FF => 'B', 0xFFFFFF => 'W', _ => '?'
    };
    static string Read(LedColor[] f) => new string(f.Skip(17).Select(Code).ToArray());

    public static void Run()
    {
        var p = LightPresets.Find("synthwave").Clone();
        foreach (var g in WheelModel.FxPro.Groups) p.Group(g).Effect = LightEffect.Off;
        p.SidesDarkWhileDriving = true;
        p.Alerts.Clear();
        var a = new AlertRule { Trigger = AlertTrigger.Abs, BlinkHz = 0, Groups = { LedGroup.SideLeft, LedGroup.SideRight } };
        p.Alerts.Add(a);
        var engine = new LightEngine();
        var v = new DashValues { Running = true, EngineOn = true, AbsActive = true, Game = "IRacing", CarId = Amg,
            GearKey = "3", Rpm = 5100, MaxRpm = 7800, SpeedKmh = 141 };
        LedColor[] Draw(string id, double time = 0, bool reverse = false, LightMoment moment = null)
        {
            v.CarId = id;
            return engine.Render(p, v, null, time, reverse, moment);
        }
        string Standard = "AAAAAA" + Dark;
        Check("ABS: absent on old profiles", Read(Draw(Amg)) == Standard && !JsonConvert.SerializeObject(a).Contains("IRacingAbs"));
        CarAbsLights.Amg.Select(a, AbsLightMode.Car);
        Check("ABS: enabling only the AMG leaves all other cars alone",
            Read(Draw(Amg)) == "......" + Row && new[] { Ford, McLaren, Porsche, "", null, "mercedesamggt4" }.All(id => Read(Draw(id)) == Standard));
        Check("ABS: the reversed AMG bar keeps its gaps", Read(Draw(Amg, reverse: true)) == "......" + new string(Row.Reverse().ToArray()));
        CarAbsLights.Amg.Select(a, AbsLightMode.CarWithAmgSides);
        a.BlinkHz = 12;
        Check("ABS: AMG side alert keeps its own clock", Read(Draw(Amg, 0)) == "AAAAAA" + Row && Read(Draw(Amg, .05)) == "......" + Row);
        a.BlinkHz = 0;
        var copy = a.Clone();
        CarAbsLights.Amg.Select(copy, AbsLightMode.Profile);
        Check("ABS: default removes the setting from just the copy", copy.IRacingAbs == null && Read(Draw(Amg)) == "AAAAAA" + Row);
        foreach (var car in CarAbsLights.Cars) car.Select(a, AbsLightMode.Car);
        var back = JsonConvert.DeserializeObject<LightProfile>(JsonConvert.SerializeObject(p));
        Check("ABS: settings survive a round trip", CarAbsLights.Cars.All(c => c.Mode(back.Alerts.Single()) == AbsLightMode.Car));
        Check("ABS: symmetric side colours", Read(Draw(Porsche)) == "MMAMMA" + Dark && Read(Draw(McLaren)) == "..G..G" + Dark);
        Check("ABS: Mustang uses the outer pairs and bottom side lamps", Read(Draw(Ford)) == "..A..A..MM.......MM..");
        v.Game = "Other";
        Check("ABS: a similar ID in another game keeps the profile", Read(Draw(Amg)) == Standard);
        v.Game = "iracing";
        Check("ABS: case-insensitive exact car match", Read(Draw(Amg.ToUpperInvariant())) == "......" + Row);
        v.PitLimiter = true;
        Check("ABS: no car pattern with the limiter on", Read(Draw(Amg)) == Standard);
        v.PitLimiter = false;
        Check("ABS: no alert in the menu", Read(Draw(Amg, moment: LightMoment.Of(CarState.Menu, 0, null))) != "......" + Row);
        v.Preview = true;
        Check("ABS: ordinary demo unchanged", Read(Draw(Amg)) == Standard);
        v.Preview = false;
        engine.ForcedAlert = a;
        Check("ABS: profile test still shows its selected LEDs", Read(Draw(Amg)) == Standard);
        engine.ForcedAlert = null;
        a.Enabled = false;
        Check("ABS: alert switch is respected", Read(Draw(Amg)) == "......" + Dark);
        a.Enabled = true;
        v.AbsActive = false;
        Check("ABS: no previous pattern on release", Read(Draw(Amg)) == "......" + Dark);
        v.AbsActive = true;
        a.Buttons.Add(2);
        engine.ButtonLeds = new Dictionary<int, int> { [2] = 4 };
        Check("ABS: individual button mapped in addition to the car", Code(Draw(Porsche)[4]) == 'A');
        p.Alerts.Insert(0, new AlertRule { Trigger = AlertTrigger.Tc, Color = "#0000FF", BlinkHz = 0, Groups = { LedGroup.SideLeft } });
        v.TcActive = true;
        Check("ABS: higher priority TC still wins", Read(Draw(Porsche)) == "BBBMMA" + Dark);
        v.TcActive = false;
        p.Alerts.Add(new AlertRule { Trigger = AlertTrigger.CheckeredFlag, Color = "#FFFFFF", BlinkHz = 0, Groups = { LedGroup.Rev } });
        v.CheckeredFlag = true;
        Check("ABS: the finishing flag owns the rev bar", Read(Draw(Amg)) == "......" + new string('W', 15));
        v.CheckeredFlag = false;
        foreach (var m in new[] { WheelModel.Fx, WheelModel.GtNeo })
        {
            v.CarId = Amg;
            var test = new LightEngine(m);
            var plain = p.Clone();
            plain.Alerts[1].IRacingAbs = null;
            Check("ABS: " + m.Name + " keeps its usual mapping", test.Render(p, v, null, 0, false).SequenceEqual(test.Render(plain, v, null, 0, false)));
        }
    }
}
