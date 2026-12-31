using System.Collections.Generic;
using User.FXProRpmSync;
using static FeatureTests;

// The garage-to-track transition can update several settings before the first live frame.
static class PopupMaskTests
{
    sealed class Sink : IScreenSink
    {
        public bool Label;
        public void Cmd(string cmd) { if (cmd.StartsWith("xstr ") && cmd.Contains("\"ABS\"")) Label = true; }
        public void Flush() { }
    }

    public static void Run()
    {
        var sink = new Sink();
        var popup = new DashElement {
            Type = "popup", X = 450, Y = 140, W = 220, H = 180, Duration = .33, Font = 110, ValueFont = 110,
            Watch = new List<PopupWatch> { new PopupWatch { Bind = "absLevel", Label = "ABS", Color = "#1144DD" } }
        };
        var mask = new DashElement { Type = "rect", Color = "#000000", W = 790, H = 460, Visible = new List<string> { "stalled" } };
        DashRenderer Renderer(bool above)
        {
            var d = new DashDefinition { Id = "mask-test", FrameRate = 60,
                Elements = { above ? popup : mask, above ? mask : popup } };
            var r = new DashRenderer(sink, d, 0, 0) { SimulatedTime = true };
            r.DrawAll();
            return r;
        }
        var renderer = Renderer(true);
        void Draw(double t, int level, bool masked)
        {
            var v = new DashValues();
            v.Set("absLevel", level);
            v.Set("stalled", masked);
            sink.Label = false;
            renderer.Update(v, t);
        }
        Draw(0, 0, true);
        Draw(.1, 3, true);
        Check("popup: a startup mask above the watch blocks the popup", !renderer.PopupShowing && !sink.Label);
        Draw(.2, 3, false);
        Check("popup: garage changes are consumed, not queued", !renderer.PopupShowing && !sink.Label);
        Draw(.3, 4, false);
        Check("popup: a live adjustment still draws immediately", renderer.PopupShowing && sink.Label);
        Draw(.4, 4, true);
        Check("popup: returning to standby cancels a visible overlay", !renderer.PopupShowing && !sink.Label);
        Draw(.5, 4, false);
        Check("popup: returning to the car does not replay the adjustment", !renderer.PopupShowing && !sink.Label);
        renderer = Renderer(false);
        Draw(0, 1, true);
        Draw(.1, 2, true);
        Check("popup: an earlier background cannot hide a later watch", renderer.PopupShowing && sink.Label);
        mask.W = 760;
        mask.H = 340;
        renderer = Renderer(true);
        Draw(0, 1, true);
        Draw(.1, 2, true);
        Check("popup: a dashboard panel is not a full-screen mask", renderer.PopupShowing && sink.Label);
        mask.W = 800;
        mask.H = 480;
        mask.Type = "ellipse";
        renderer = Renderer(true);
        Draw(0, 1, true);
        Draw(.1, 2, true);
        Check("popup: a transparent shape is not a full-screen mask", renderer.PopupShowing && sink.Label);
    }
}
