using System;
using System.Collections.Generic;
using System.Linq;
using User.FXProRpmSync;
using static FeatureTests;

/// <summary>Inspect the actual screen commands, including updates between sample times.</summary>
static class DashSamplingTests
{
    sealed class Sink : IScreenSink
    {
        public readonly List<string> Commands = new List<string>();
        public void Cmd(string cmd) => Commands.Add(cmd);
        public void Flush() { }
        public bool Text(string value) => Commands.Any(c => c.StartsWith("xstr ") && c.Contains("\"" + value + "\""));
    }

    public static void Run()
    {
        var speed = new DashElement { Type = "value", Bind = "speed", W = 160, H = 50, Font = 110, UpdateHz = 30 };
        var gear = new DashElement { Type = "value", Bind = "gearText", Format = "text", X = 200, W = 120, H = 50, Font = 110, UpdateHz = 1 };
        var warning = new DashElement { Type = "value", Bind = "rpm", Y = 100, W = 160, H = 50, Font = 110, UpdateHz = 1,
            Visible = new List<string> { "pitLimiter" } };
        var d = new DashDefinition { Id = "sampling-test", FrameRate = 60, Elements = { speed, gear, warning } };
        var sink = new Sink();
        var r = new DashRenderer(sink, d, 0, 0) { SimulatedTime = true };
        r.DrawAll();
        void Step(double t, int? number, string shift = "2", bool pit = false, double jitter = 0)
        {
            var input = new DashValues();
            input.Set("speed", number);
            input.Set("gearText", shift);
            input.Set("rpm", 5400);
            input.Set("pitLimiter", pit);
            sink.Commands.Clear();
            r.Update(input, t + jitter, t);
        }

        Step(0, 40);
        Check("sampling: first value is immediate", sink.Text("40"));
        Step(1.0 / 60, 41, "3", true);
        Check("sampling: gearText and a new warning bypass the limit", sink.Text("3") && sink.Text("5400") && !sink.Text("41") && r.HeldBack == 1);
        Step(2.0 / 60, 42, "3", true, -0.001);
        Check("sampling: the newest value at the scheduled tick, even if early", sink.Text("42") && !sink.Text("41"));
        Step(0.040, null);
        Check("sampling: data loss is immediate", sink.Text("-"));
        Step(0.041, 43);
        Check("sampling: data recovery is immediate", sink.Text("43"));
        r.Unbudgeted = true;
        Step(0.042, 44);
        Check("sampling: unbudgeted redraw flushes pending data", sink.Text("44") && r.HeldBack == 0);

        var bar = new DashElement { Type = "bar", W = 200, H = 12, Min = 0, Max = 100, Bind = "rpmPercent",
            ColorBind = "rpmPercent", UpdateHz = 10, ColorStops = new List<ColorStop> {
                new ColorStop { Value = 50, Color = "#00FF00" }, new ColorStop { Value = 90, Color = "#FF0000" } } };
        d.Elements.Clear();
        d.Elements.Add(bar);
        r = new DashRenderer(sink, d, 0, 0) { SimulatedTime = true };
        r.DrawAll();
        bool Bar(double t, double x)
        {
            var v = new DashValues();
            v.Set("rpmPercent", x);
            sink.Commands.Clear();
            r.Update(v, t);
            return sink.Commands.Any(c => c.StartsWith("fill "));
        }
        Check("sampling: a changing gradient stays grouped", Bar(0, 70) && !Bar(0.016, 75) && !Bar(0.033, 80));
        Check("sampling: crossing a colour stop is immediate both ways", Bar(0.05, 91) && Bar(0.066, 85));
        Check("sampling: normal bar cadence resumes", !Bar(0.083, 84) && Bar(0.1, 83));
        Check("sampling: rate survives a JSON round trip", DashTools.Parse(DashTools.Serialize(d)).Elements.Single().UpdateHz == 10);
        bar.UpdateHz = 0;
        Check("sampling: existing dashes keep their JSON", !DashTools.Serialize(d).Contains("UpdateHz"));
        Check("sampling: no limit by default", Bar(0.11, 72) && Bar(0.12, 73));
        bar.UpdateHz = 61;
        Check("sampling: invalid rate rejected", DashTools.Check(d).Errors > 0);
        bar.UpdateHz = 30;
        bar.Type = "rect";
        Check("sampling: invalid element type rejected", DashTools.Check(d).Errors > 0);

        // The data deliberately changes on every tick. Count screen writes per element over a full second.
        d.Elements.Clear();
        d.Elements.Add(speed);
        foreach (var key in new[] { "waterTemp", "oilTemp", "fuel" })
            d.Elements.Add(new DashElement { Type = "value", Bind = key, X = 175 * d.Elements.Count,
                W = 160, H = 50, Font = 110, UpdateHz = 10 });
        r = new DashRenderer(sink, d, 0, 0) { SimulatedTime = true };
        r.DrawAll();
        var readings = new DashValues();
        var counts = new Dictionary<DashElement, int>();
        bool balanced = true;
        for (int i = 0; i <= 60; i++)
        {
            foreach (var e in d.Elements) readings.Set(e.Bind, i + 10);
            sink.Commands.Clear();
            if (i == 1) r.DrawCounts = counts;
            r.Update(readings, i / 60.0);
            if (i > 0) balanced &= sink.Commands.Count(c => c.StartsWith("xstr ")) == (i % 2 == 0 ? 2 : 0);
        }
        Check("sampling: slow fields share the fastest ticks evenly", balanced && counts.Count == 4 && counts.All(p => p.Value == p.Key.UpdateHz));
        speed.UpdateHz = -1;
        Check("sampling: rates below zero rejected", DashTools.Check(d).Errors > 0);
    }
}
