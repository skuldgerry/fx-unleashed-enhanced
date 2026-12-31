using System;

namespace User.FXProRpmSync
{
    /// <summary>The 720S pulses both side columns while its green pit row stays steady.</summary>
    internal static class McLarenPitLights
    {
        internal static void Paint(DashValues v, LedColor[] frame, bool[] taken, byte brightness, double now)
        {
            if (v?.Running != true || !v.PitLimiter || v.InMenu || v.Preview || v.AbsActive || v.TcActive ||
                !string.Equals(v.Game, "IRacing", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(v.CarId, "mclaren720sgt3", StringComparison.OrdinalIgnoreCase)) return;

            // Leave speed warnings, other patterns and top-row alerts alone.
            const string greenRow = ".GG.GGGGGG.GG..";
            var rev = WheelModel.FxPro.Segments(LedGroup.Rev)[0];
            if (rev.Length != greenRow.Length) return;
            for (int i = 0; i < rev.Length; ++i)
            {
                int led = rev[i];
                var c = frame[led];
                if (taken[led] || c.R != 0 || c.B != 0 || c.G != (greenRow[i] == 'G' ? 255 : 0)) return;
            }

            // The phase follows session time, including on re-entry and after a reset.
            var white = LightEngine.BlinkClock(v, now) % .5 < .25;
            var colour = white ? new LedColor(255, 255, 255, brightness) : new LedColor(0, 0, 0, 1);
            foreach (int i in WheelModel.FxPro.Segments(LedGroup.SideLeft)[0]) if (!taken[i]) frame[i] = colour;
            foreach (int i in WheelModel.FxPro.Segments(LedGroup.SideRight)[0]) if (!taken[i]) frame[i] = colour;
        }
    }
}
