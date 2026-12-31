using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using User.FXProRpmSync;
using static FeatureTests;

static class RateRecoveryTests
{
    private sealed class Sink : IScreenSink
    {
        public List<string> Sent = new List<string>();
        public void Cmd(string cmd) => Sent.Add(cmd);
        public void Flush() { }
    }

    private static void TestWideTiles()
    {
        var d = new DashDefinition { WideTiles = true };
        // Inset the same rectangle in each strip so both get identical antialiased edges.
        foreach (int top in new[] { 10, 250 })
            d.Elements.Add(new DashElement { Type = "rect", X = 0, Y = top, W = 120, H = 210, Color = "#2D8795" });
        var wide = DashRam.TilesOf(d);
        var small = new System.Drawing.Rectangle(79, 20, 2, 2);
        Check("tiles: use two strips and share equal files", wide.GridTiles.Count == 2 && wide.FileCount == 1 &&
            wide.Files.All(t => t.Jpeg.Length <= ScreenTiles.MaxPicture));
        Check("tiles: restore the correct strips on both sides of the boundary",
            wide.SnapToGrid(small) == new System.Drawing.Rectangle(0, 0, 800, 240) &&
            wide.SnapToGrid(new System.Drawing.Rectangle(70, 239, 5, 2)) == new System.Drawing.Rectangle(0, 0, 800, 480));
        d.WideTiles = false;
        var normal = DashRam.TilesOf(d);
        Check("tiles: existing dashes keep the original grid", normal.GridTiles.Count == 15 &&
            normal.SnapToGrid(small) == new System.Drawing.Rectangle(0, 0, 160, 160));
        d.NativeBackground = true;
        Check("tiles: a native background invalidates a cached plan", DashRam.TilesOf(d).GridTiles.Count == 0);
        // A detailed background cannot use oversize strips or quadrants.
        using (var noise = new System.Drawing.Bitmap(800, 480))
        {
            var bounds = new System.Drawing.Rectangle(0, 0, 800, 480);
            var locked = noise.LockBits(bounds, System.Drawing.Imaging.ImageLockMode.WriteOnly,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var pixels = new int[800 * 480];
            var rnd = new Random(91);
            for (int i = 0; i < pixels.Length; ++i) pixels[i] = rnd.Next(0x1000000) | (255 << 24);
            try { System.Runtime.InteropServices.Marshal.Copy(pixels, 0, locked.Scan0, pixels.Length); }
            finally { noise.UnlockBits(locked); }
            var grid = new ScreenTiles();
            grid.BuildGrid(noise, pixels, 0, true);
            Check("tiles: oversize pictures fall back to regular cells", grid.GridTiles.Count == 15 &&
                grid.Files.All(t => t.R.Width == 160 && t.R.Height == 160) &&
                grid.SnapToGrid(new System.Drawing.Rectangle(170, 321, 2, 2)) == new System.Drawing.Rectangle(160, 320, 160, 160));
            // Two narrow areas of detail per strip fit into four quadrants.
            for (int i = 0; i < pixels.Length; ++i)
                if (i % 400 >= 80) pixels[i] = 255 << 24;
            locked = noise.LockBits(bounds, System.Drawing.Imaging.ImageLockMode.WriteOnly,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try { System.Runtime.InteropServices.Marshal.Copy(pixels, 0, locked.Scan0, pixels.Length); }
            finally { noise.UnlockBits(locked); }
            grid.BuildGrid(noise, pixels, 0, true);
            Check("tiles: intermediate detail uses four quadrants", grid.GridTiles.Count == 4 &&
                grid.Files.All(t => t.Jpeg.Length <= ScreenTiles.MaxPicture) &&
                grid.SnapToGrid(new System.Drawing.Rectangle(399, 250, 2, 4)) == new System.Drawing.Rectangle(0, 240, 800, 240));
        }
    }

    private static void TestBackground()
    {
        var d = new DashDefinition { NativeBackground = true, WideTiles = true };
        d.Elements.Add(new DashElement { Type = "box", X = 302, Y = 121, W = 185, H = 200, Border = 3, Color = "#485452", Fill = "#000000" });
        d.Elements.Add(new DashElement { Type = "box", X = 487, Y = 121, W = 208, H = 200, Border = 3, Color = "#485452", Fill = "#000000" });
        d.Elements.Add(new DashElement { Type = "box", X = 80, Y = 328, W = 107, H = 50, Border = 3, Color = "#D01F1E" });
        d.Elements.Add(new DashElement {
            Type = "rect", X = 97, Y = 124, W = 595, H = 195, Color = "#000000",
            Visible = new List<string> { "pitLimiter" }, ColorBind = "speed",
            ColorStops = new List<ColorStop> {
                new ColorStop { Value = 30, Color = "#1E90FF" }, new ColorStop { Value = 58, Color = "#7CFC00" },
                new ColorStop { Value = 65, Color = "#FF0000" } }
        });
        using (var s = new PreviewScreen())
        {
            var r = new DashRenderer(s, d, 10, 20);
            r.UseTiles(true); r.DrawAll();
            Check("drive: native base needs no file", r.Tiles.FileCount == 0 && r.Tiles.GridTiles.Count == 0);
            var v = new DashValues();
            v.Set("pitLimiter", false); r.Update(v, 0);
            using (var original = (System.Drawing.Bitmap)s.Bitmap.Clone())
            {
                double t = 0;
                foreach (var speed in new[] {30, 58, 65})
                {
                    v.Set("pitLimiter", true); v.Set("speed", speed); r.Update(v, t += .1);
                    bool changed = original.GetPixel(495, 208) != s.Bitmap.GetPixel(495, 208);
                    v.Set("pitLimiter", false); r.Update(v, t += .1);
                    bool same = true;
                    for (int y = 140; same && y < 406; y++)
                        for (int x = 89; x < 712; x++)
                            if (s.Bitmap.GetPixel(x, y) != original.GetPixel(x, y)) { same = false; break; }
                    Check("drive: restore the complete instrument area after limiter at " + speed, changed && same);
                }
            }
        }
    }

    // Losing the top text must reveal the warning plate. The large value below the
    // plate also contains the caption, but redrawing it cannot erase that caption.
    private static void TestBlinkingWarning()
    {
        foreach (bool tiles in new[] { false, true })
        {
            var d = new DashDefinition { NativeBackground = true };
            d.Elements.Add(new DashElement { Type = "value", Bind = "currentLapTime", Format = @"time:m\:ss\.ff",
                X = 99, Y = 170, W = 198, H = 137, Font = 43, Align = "center", Color = "#FFFFFF", Background = "#000000" });
            d.Elements.Add(new DashElement { Type = "rect", X = 97, Y = 124, W = 202, H = 195, Color = "#FF0000",
                Visible = new List<string> { "absActive" } });
            d.Elements.Add(new DashElement { Type = "label", Text = "ALARM", X = 94, Y = 221, W = 208, H = 51,
                Font = 101, Align = "center", Color = "#FFFFFF", Visible = new List<string> { "absActive", "tcActive" } });
            using (var s = new PreviewScreen())
            {
                var r = new DashRenderer(s, d, 10, 20);
                if (tiles) { r.EnableTiles(); r.UseTiles(true); }
                r.DrawAll();
                var v = new DashValues();
                v.Set("currentLapTime", 73.752);
                v.Set("absActive", false); v.Set("tcActive", false); r.Update(v, 0);
                v.Set("absActive", true); r.Update(v, .1);
                int Marked()
                {
                    int count = 0;
                    for (int y = 245; y < 288; ++y)
                        for (int x = 145; x < 273; ++x)
                            if (s.Bitmap.GetPixel(x, y).G > 0) count++;
                    return count;
                }
                bool plain = Marked() == 0;
                v.Set("tcActive", true); r.Update(v, .2);
                bool shown = Marked() > 0;
                v.Set("tcActive", false); r.Update(v, .3);
                Check("overlay: hidden warning text leaves only its panel, tiles " + tiles, plain && shown && Marked() == 0);
            }
        }
    }

    private static void TestPitReadings()
    {
        DashValues Read(double? speed, double limit)
        {
            var d = new DashValues();
            d.Set("speed", speed);
            d.SetPitReadings(limit);
            return d;
        }
        bool Test(double speed, double limit, double excess, bool alert)
        {
            var d = Read(speed, limit);
            return d.Number("pitSpeedLimit") == limit && d.Number("pitSpeedExcess") == excess &&
                d.Truthy("pitSpeeding") == alert && d.Number("pitSpeedDelta") == speed - limit;
        }
        Check("pit: exact threshold and fractional violations", Test(58,60,0,false) && Test(60,60,0,false) &&
            Test(60.01,60,0,true) && Test(60.5,60,1,true) && Test(62,60,2,true));
        Check("pit: both numbers use the same sample", Test(139,60,79,true) && Test(106,60,46,true));
        double mph = DashValues.ParsePitSpeed("50.00 mph");
        Check("pit: mph conversion, whole displayed gap and exact alert", Test(80.25,mph,0,false) &&
            Test(80.7,mph,1,true) && Test(81,mph,1,true));
        Check("pit: signed approach band is independent of the exact alert", Test(59.82,60,0,false) &&
            Test(60.18,60,0,true) && Test(60.22,60,0,true) && Test(79.99,80,0,false));
        bool Unknown(DashValues d) => !d.Has("pitSpeeding") && !d.Has("pitSpeedExcess") && !d.Has("pitSpeedDelta");
        Check("pit: missing data stays neutral", Unknown(Read(null,60)) && Unknown(Read(double.NaN,60)) &&
            Unknown(Read(60,0)) && Unknown(Read(60,-1)) && Unknown(Read(60,double.NaN)) &&
            Unknown(Read(60,double.PositiveInfinity)) && !Read(60,0).Has("pitSpeedLimit"));
        var lap = new UsbDemo();
        bool matched = true;
        for (int i = 0; i < 1800; ++i)
        {
            var v = lap.Step(1.0 / 60);
            double speed = v.Number("speed") ?? -1;
            matched &= speed >= 0 && v.Number("pitSpeedLimit") == 60 &&
                v.Truthy("pitSpeeding") == (speed > 60) && v.Number("pitSpeedDelta") == speed - 60 &&
                v.Number("pitSpeedExcess") == Math.Max(0, Math.Round(speed, MidpointRounding.AwayFromZero) - 60);
        }
        Check("pit: demo speed and excess agree for 1800 consecutive updates", matched);
    }

    private static void TestBrakeBias()
    {
        var motion = new BrakeBiasMotion();
        string State(double t, double? bias, string car = "A")
        {
            var sample = new DashValues { Running = true };
            sample.Set("brakeBias", bias);
            motion.Sample(sample, t, car);
            return (sample.Truthy("brakeBiasChanged") == true ? "panel" : "") +
                   (sample.Truthy("brakeBiasForward") == true ? "+" : "") +
                   (sample.Truthy("brakeBiasRearward") == true ? "-" : "");
        }
        Check("bias: no arrow for first reading or noise", State(0, 50.3) == "" && State(.01, 50.2999) == "");
        Check("bias: rear from above 50", State(.1, 50.2) == "panel-");
        Check("bias: reversing direction removes the other arrow", State(.2, 50.3) == "panel+" && State(.21, 50.2) == "panel-");
        Check("bias: arrow expires before the panel", State(1, 50.2) == "panel-" && State(1.75, 50.2) == "panel");
        for (int i = 2; i < 7; i++) State(i, 50.2);
        Check("bias: panel expires", State(6.3, 50.2) == "");
        Check("bias: below 50 and forward", State(6.4, 49.7) == "panel-" && State(6.5, 49.8) == "panel+");
        Check("bias: changing car or losing data resets direction", State(6.6, 58, "B") == "" && State(6.7, null, "B") == "" && State(6.8, 49, "B") == "");
        Check("bias: no stale cue after long pause or clock reset", State(9, 60, "B") == "" && State(.1, 50, "B") == "");
    }

    private static void TestAdjustmentRibbon()
    {
        var controls = new BrakeBiasMotion();
        string Read(double now, double? bias, double? tc, double? abs, string car = "A", bool menu = false)
        {
            var v = new DashValues { Running = true, InMenu = menu };
            v.Set("brakeBias", bias);
            v.Set("tcLevel", tc);
            v.Set("absLevel", abs);
            controls.Sample(v, now, car);
            return (v.Truthy("lastAdjustmentBias") == true ? "B" : "")
                + (v.Truthy("lastAdjustmentTc") == true ? "T" : "")
                + (v.Truthy("lastAdjustmentAbs") == true ? "A" : "")
                + (v.Truthy("brakeBiasForward") == true ? "+" : "")
                + (v.Truthy("brakeBiasRearward") == true ? "-" : "");
        }
        Check("ribbon: first values and bias noise", Read(0, 51, 4, 5) == "" && Read(.01, 51.01, 4, 5) == "");
        Check("ribbon: TC, ABS, bias, reversal", Read(.1, 51, 5, 5) == "T" && Read(.2, 51, 5, 4) == "A"
            && Read(.3, 51.1, 5, 4) == "B+" && Read(.4, 51, 5, 4) == "B-");
        Check("ribbon: selector wins without cancelling a separate bias arrow",
            Read(.5, 51, 4, 4) == "T-" && Read(1.25, 51, 4, 4) == "T-" && Read(1.99, 51, 4, 4) == "T");
        Check("ribbon: exact expiry and no stale value", Read(2, 51, 4, 4) == "");
        Check("ribbon: TC off is valid without a bias channel", Read(2.1, null, 0, 4) == "T");
        Check("ribbon: lost and restored TC signal", Read(2.2, null, null, 4) == "" && Read(2.3, 50, 2, 4) == "");
        Check("ribbon: ties prefer ABS over TC and bias over both", Read(2.4, 50, 4, 0) == "A"
            && Read(2.5, 50.1, 3, 2) == "B+");
        Check("ribbon: car, menu, clock reset and pause", Read(2.6, 55, 6, 6, "B") == ""
            && Read(2.7, 55, 7, 6, "B") == "T" && Read(2.8, 55, 8, 6, "B", true) == ""
            && Read(2.9, 55, 1, 0, "B") == "" && Read(0, 54, 2, 2, "B") == ""
            && Read(1.2, 55, 4, 4, "B") == "");
        Check("ribbon: ignore invalid levels", Read(1.3, 55, double.NaN, -1, "B") == ""
            && Read(1.4, 55, 2, 1, "B") == "");
        controls.Sample(null, 1.5, "B");
        Check("ribbon: empty snapshot clears history", Read(1.6, 52, 4, 4, "B") == "");
    }

    private static void TestCoveredBar()
    {
        var data = new DashDefinition { Images = new Dictionary<string, string>() };
        using (var pic = new System.Drawing.Bitmap(80, 52))
        using (var stream = new System.IO.MemoryStream())
        {
            for (int x = 0; x < pic.Width; ++x)
                for (int y = 0; y < pic.Height; ++y)
                    pic.SetPixel(x, y, System.Drawing.Color.FromArgb(x * 3, y * 4, (x * y) % 256));
            pic.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
            data.Images["badge"] = Convert.ToBase64String(stream.ToArray());
        }
        var cover = new List<string> { "absActive" };
        data.Elements.Add(new DashElement { Type = "bar", Bind = "rpm", W = 160, H = 12, Min = 0, Max = 8000, Y = 40 });
        data.Elements.Add(new DashElement { Type = "rect", W = 200, H = 100, Visible = cover, Color = "#000000" });
        data.Elements.Add(new DashElement { Type = "image", Image = "badge", X = 40, Y = 20, W = 80, H = 52, Visible = cover });
        var oldPlan = DashRam.TilesOf(data);
        var badge = data.Images["badge"];
        data.Images["badge"] = "";
        Check("tiles: replacing a picture with the same key invalidates the plan", DashRam.TilesOf(data) != oldPlan);
        data.Images["badge"] = badge;
        var sink = new Sink();
        var render = new DashRenderer(sink, data, 10, 20);
        render.EnableTiles(); render.UseTiles(true); render.DrawAll();
        var values = new DashValues();
        values.Set("rpm", 5400); values.Set("absActive", false);
        render.Update(values, 0);
        sink.Sent.Clear();
        values.Set("absActive", true);
        render.Update(values, .1);
        Check("tiles: use the picture over a completely covered bar", sink.Sent.Count < 20 && sink.Sent.Any(c => c.Contains("ramv: ")));
        data.Elements[1].W = 90;
        var partial = new DashRenderer(new Sink(), data, 10, 20);
        partial.EnableTiles();
        Check("tiles: exposed part of a bar still blocks picture caching", !partial.Tiles.Pictures.ContainsKey(2));
    }

    public static void Run()
    {
        var feed = new DashFeed();
        var real = new DashValues { Running = true };
        var demoFrame = new DashValues { Running = true };
        long start = 10 * TimeSpan.TicksPerSecond;
        feed.Publish(new DashValues(), start);
        feed.Displayed = demoFrame;
        Check("telemetry: a recent idle poll cannot make a demo look live", feed.LiveAt(start + 1) == null && feed.Displayed == demoFrame);
        feed.Publish(real, start);
        feed.Displayed = demoFrame;
        Check("telemetry: live and displayed values are independent", feed.LiveAt(start + 1) == real && feed.Displayed == demoFrame);
        Check("telemetry: demo activity cannot extend the live window",
            feed.LiveAt(start + 2 * TimeSpan.TicksPerSecond) == null && feed.LiveAt(start - 1) == null);
        feed.Publish(null, start + 1);
        Check("telemetry: idle clears both frames", feed.LiveAt(start + 2) == null && feed.Displayed == null);
        Check("drive: caps both file count and bytes", ScreenRam.Fits(320 * 1024, 120)
            && !ScreenRam.Fits(1000, 121) && !ScreenRam.Fits(320 * 1024 + 1, 1));
        Check("drive: previous incomplete and known clean sessions", !ScreenRam.Fits(285807 + 141 * 512, 141)
            && ScreenRam.Fits(285 * 1024, 114));
        TestWideTiles();
        TestBackground();
        TestBlinkingWarning();
        TestPitReadings();
        TestBrakeBias();
        TestAdjustmentRibbon();
        TestCoveredBar();
        var props = new DemoProps();
        var values = new DashValues();
        values.Set("fuel", 54.0);
        object Demo(string key, double time) => props.Get(key, values, time, out _);
        const string steering = "DataCorePlugin.GameRawData.Telemetry.dcPowerSteering";
        const string usage = "DataCorePlugin.Computed.Fuel_LitersPerLap";
        const string pressure = "DataCorePlugin.GameRawData.Telemetry.FuelPress";
        Check("demo: fuel pressure stays independent of tank volume", Demo(pressure, 1) is double pBar && pBar >= 5.5 && pBar <= 5.9);
        Check("demo: steering assistance is stable across a corner", Equals(Demo(steering, 1), 2) && Equals(Demo(steering, 7), 2));
        foreach (var key in new[] { "dcHeadlightFlash", "dcToggleWindshieldWipers", "dcTriggerWindshieldWipers" })
        {
            string bind = "DataCorePlugin.GameRawData.Telemetry." + key;
            Check("demo: " + key + " stays off until selected", Equals(Demo(bind, 0), false) && Equals(Demo(bind, 40), false));
        }
        Check("demo: no false fuel consumption on the out lap", Demo(usage, 0) == null);
        values.Set("fuelLastLap", 2.5);
        Check("demo: consumption after a lap", Equals(Demo(usage, 100), 2.5));

        var a = new DashAutoRate();
        double now = 0;
        int Rate(double step, int count, int want = 60, bool enabled = true)
        {
            int current = 0;
            for (int i = 0; i < count; i++) current = a.Observe(want, enabled, now += step, step);
            return current;
        }
        Check("dash rate: one slow window is transient", Rate(.05, 78) == 60);
        Check("dash rate: two slow windows still lower the rate", Rate(.05, 47) == 30 && a.Lowered);
        Check("dash rate: no early retry", Rate(1.0 / 30, 300) == 30);
        Check("dash rate: a stable dash can recover after startup", Rate(1.0 / 30, 77) == 60 && !a.Lowered);
        Check("dash rate: after a failed retry it backs off", Rate(.05, 140) == 30 && Rate(1.0 / 30, 370) == 30);
        Check("dash rate: disabling automatic reduction takes effect now", Rate(.05, 1, 60, false) == 60 && !a.Lowered);
        Check("dash rate: never raises a requested 30 or 10", Rate(.033, 1200, 30) == 30 && Rate(.1, 250, 10) == 10);
        a.Reset();
        Check("dash rate: sustained overload cannot look like recovery", Rate(.05, 132) == 30 && Rate(.09, 500) == 30);
        a.Reset();
        Check("dash rate: changing dashes clears a reduction", !a.Lowered && Rate(1.0 / 60, 800) == 60);

        var p = new AnimatedPicture { Width = 790, Height = 460, ClockHz = 60 };
        for (int i = 0; i < 384; i++)
            p.Frames.Add(new AnimFrame { Ms = 17, Tiles = { new AnimTile { X = i, Y = 4, W = 1, H = 2, Colour = 2 } } });
        p.Wrap = new AnimFrame { Tiles = { new AnimTile { X = 0, Y = 4, W = 1, H = 2, Colour = 2 } } };
        var copy = JsonConvert.DeserializeObject<AnimatedPicture>(JsonConvert.SerializeObject(p));
        Check("saver clock: 60 Hz preserves a 6.4 s loop after serialisation",
            copy.ClockHz == 60 && Math.Abs(copy.LoopSeconds - 6.4) < 1e-8 && Math.Abs(copy.StepsPerSecond - 60) < .001);
        var player = new GifSaver(copy, 10, 20) { Quiet = true, UseTiles = true };
        long startSteps = GifSaver.TimedSteps, startLate = GifSaver.TimedBehind, startDelay = GifSaver.TotalDelayUs;
        player.Start();
        var sink = new Sink();
        player.Step(sink, 0);
        sink.Sent.Clear();
        bool grid = player.Timed;
        for (int i = 1; i <= 768; i++)
        {
            player.Step(sink, i / 60.0 + .0005);
            grid &= player.Current == i % 384 && sink.Sent.Count == i && player.NextStepAt > i / 60.0;
        }
        Check("saver clock: one patch per step through two complete wraps", grid && sink.Sent[383] == "fill 10,24,1,2,2");
        sink.Sent.Clear();
        player.Step(sink, 13.12);
        Check("saver clock: no burst after a stall", sink.Sent.Count == 1 && player.Current == 1);
        Check("saver clock: previews leave the counters alone", startSteps == GifSaver.TimedSteps && startDelay == GifSaver.TotalDelayUs);
        player.Quiet = false;
        player.Step(sink, 13.14);
        Check("saver clock: a dependent patch can be late without being skipped",
            player.Current == 2 && GifSaver.TimedSteps == startSteps + 1 && GifSaver.TimedBehind == startLate + 1 &&
            GifSaver.TotalDelayUs > startDelay + 200000 && GifSaver.PeakDelayUs > 200000);
        player.UseTiles = false;
        Check("saver clock: without RAM the high-resolution timer switches off", !player.Timed);
        GifSaver.Forget(copy);
        p.ClockHz = 30;
        Check("saver clock: supports a 30 Hz grid", Math.Abs(p.StepsPerSecond - 30) < .001);
        p.ClockHz = 0;
        Check("saver clock: legacy dwell unchanged and optional field omitted",
            Math.Abs(p.FrameSeconds(p.Frames[0]) - .03) < 1e-8 && !JsonConvert.SerializeObject(p).Contains("ClockHz"));
        p.ClockHz = 100000;
        Check("saver clock: invalid rate cannot remove the legacy delay", !p.UsesClock && p.FrameSeconds(p.Frames[0]) >= .03);

        var card = new DriverCard { ShowNumber = true, Number = "7", NumberColor = "#FFC040", Look = DriverNumberLook.Sweep };
        var driver = new DriverNumberSaver(card) { UseTiles = true };
        driver.Start();
        driver.Step(sink, 0, 10000);
        sink.Sent.Clear();
        var moving = 0;
        for (int ms = 1; ms <= 2000; ms++)
        {
            int calls = sink.Sent.Count;
            driver.Step(sink, ms / 1000.0);
            if (sink.Sent.Count > calls) moving++;
        }
        var widths = sink.Sent.Select(c => int.Parse(c.Substring(5).Split(',')[2])).ToList();
        Check("saver clock: smooth two-second sweep", moving == 120 && driver.NextAnimationAt > 2);
        Check("saver clock: each pixel lights up and clears once", widths.Sum() == 760 && widths.Max() <= 5);
        driver.Step(sink, 3.4);
        Check("saver clock: resumes on time after a pause", driver.NextAnimationAt > 3.4 && driver.NextAnimationAt < 3.42);
        card.Look = DriverNumberLook.Pulse;
        driver = new DriverNumberSaver(card) { UseTiles = true };
        driver.Start();
        driver.Step(sink, 0, 10000);
        sink.Sent.Clear();
        for (int i = 1; i <= 150; i++) driver.Step(sink, i / 60.0);
        Check("saver clock: pulse shades change only when needed", sink.Sent.Distinct().Count() >= 24 && sink.Sent.Count <= 58);
        card.Look = DriverNumberLook.Flat;
        driver = new DriverNumberSaver(card) { UseTiles = true };
        driver.Start();
        driver.Step(sink, 0, 10000);
        Check("saver clock: a flat card needs no fast timer", !driver.NextAnimationAt.HasValue);
    }
}
