using System;

namespace User.FXProRpmSync
{
    /// <summary>FX Pro side lamps alongside the iRacing Temerario's own shift and pit pattern.</summary>
    internal sealed class TemerarioSides
    {
        internal const string CarId = "lamborghinitemerariogt3";
        private const int Blue = 0x0096FF, Red = 0xFF0000, Pit = 0xFC01FF;
        private double previous, bootUntil;
        private LightProfile owner;
        private bool engine;
        private static int Rgb(LedColor c) => (c.R << 16) | (c.G << 8) | c.B;

        // Zero means leave the profile in charge. A negative value denotes the shorter PIT pattern.
        internal int Read(LightProfile profile, WheelModel model, DashValues v, CarState state,
                          bool gameRow, bool gamePit, LedColor[] frame, double now, bool reversed)
        {
            if (!profile.IRacingTemerarioSides || model != WheelModel.FxPro || !gameRow ||
                (state != CarState.Driving && state != CarState.PitLimiter && state != CarState.Starting) ||
                v?.Running != true || v.InMenu || v.Preview ||
                !string.Equals(v.Game, "IRacing", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(v.CarId, CarId, StringComparison.OrdinalIgnoreCase))
            {
                owner = null;
                return 0;
            }

            var clock = LightEngine.BlinkClock(v, now);
            bool stopped = Math.Abs(v.SpeedKmh) < 1;
            // Do not show white during the six-second logo, including on an in-car reset.
            if (owner != profile || clock < previous - .05 || (engine && !v.EngineOn))
                bootUntil = stopped ? clock + 6 : clock;
            previous = clock;
            owner = profile;
            engine = v.EngineOn;
            if (!stopped) bootUntil = clock;
            if (!engine || state == CarState.Starting || v.AbsActive || v.TcActive) return 0;

            bool pit = state == CarState.PitLimiter;
            if (pit != v.PitLimiter || (pit && !gamePit)) return 0;
            // Use the rendered phase, including cut and dark frames. No second blink timer.
            var rev = WheelModel.FxPro.Segments(LedGroup.Rev)[0];
            int Pixel(int pos) => Rgb(frame[rev[reversed && !pit ? 14 - pos : pos]]);
            int outer = Pixel(1);
            if (outer != Pixel(12)) return 0;
            if (outer != 0 && (pit ? outer != Pit : outer != Blue && outer != Red)) return 0;
            int inner = Pixel(3);
            if (inner != outer && !(pit && outer == Pit && inner == 0)) return 0;
            for (int i = 0; i < 15; ++i)
            {
                int expected = i == 1 || i == 12 ? outer : i >= 3 && i <= 10 ? inner : 0;
                if (Pixel(i) != expected) return 0;
            }
            if (outer != 0) return inner == 0 ? -Pit : outer;
            double tick = clock + .00001;
            return !pit && stopped && clock >= bootUntil && tick - Math.Floor(tick) < .5 ? 0xFFFFFF : 0;
        }

        internal static void Paint(int rgb, LedColor[] frame, bool[] taken, byte brightness)
        {
            // An explicit warning on the bar has precedence even when its blink is dark.
            foreach (int i in WheelModel.FxPro.Leds(LedGroup.Rev)) if (taken[i]) return;
            int first = rgb < 0 ? 1 : 0;
            rgb = Math.Abs(rgb);
            var lit = new LedColor((byte)(rgb >> 16), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), brightness);
            void Side(LedGroup group)
            {
                var leds = WheelModel.FxPro.Segments(group)[0];
                for (int i = first; i < leds.Length; ++i)
                    if (!taken[leds[i]]) frame[leds[i]] = lit;
            }
            Side(LedGroup.SideLeft);
            Side(LedGroup.SideRight);
        }
    }
}
