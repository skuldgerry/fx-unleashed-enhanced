using System;

namespace User.FXProRpmSync
{
    /// <summary>Mirror the 296's white iRacing limiter row on both FX Pro side columns.</summary>
    internal static class Ferrari296PitLights
    {
        internal static void Paint(DashValues v, LimiterLook pit, LedColor[] frame, bool[] taken, byte brightness)
        {
            if (v?.Running != true || !v.PitLimiter || v.InMenu || v.Preview || v.AbsActive || v.TcActive ||
                !string.Equals(v.Game, "IRacing", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(v.CarId, "ferrari296gt3", StringComparison.OrdinalIgnoreCase)) return;

            // Read the rendered phase. A second timer could drift after a pause or reset.
            var rev = WheelModel.FxPro.Leds(LedGroup.Rev);
            if (pit.Pattern?.Count != rev.Length || pit.Frames?.Count != 2 || pit.BySpeed?.Count > 0) return;
            byte level = frame[rev[0]].R;
            if (level != 0 && level != 255) return;
            for (int i = 0; i < rev.Length; ++i)
            {
                int led = rev[i];
                var c = frame[led];
                if (taken[led] || c.R != level || c.G != level || c.B != level ||
                    !string.Equals(pit.Pattern[i], "#FFFFFF", StringComparison.OrdinalIgnoreCase)) return;
            }

            var colour = new LedColor(level, level, level, level == 0 ? (byte)1 : brightness);
            foreach (int i in WheelModel.FxPro.Leds(LedGroup.SideLeft)) if (!taken[i]) frame[i] = colour;
            foreach (int i in WheelModel.FxPro.Leds(LedGroup.SideRight)) if (!taken[i]) frame[i] = colour;
        }
    }
}
