using System;

namespace User.FXProRpmSync
{
    /// <summary>Finish only the two M4 pit patterns seen in iRacing. The game supplies the speed steps and the blink clock.</summary>
    internal static class M4PitLights
    {
        internal static bool InCar(DashValues v) =>
            v?.Running == true && v.PitLimiter && !v.InMenu && !v.Preview &&
            string.Equals(v.Game, "IRacing", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(v.CarId, "bmwm4gt3", StringComparison.OrdinalIgnoreCase);

        private static int Rgb(LedColor c) => (c.R << 16) | (c.G << 8) | c.B;

        internal static void Paint(LedColor[] frame, bool[] taken, byte brightness, bool intervention)
        {
            // The six centre lamps are steady. Only the two at the right end pulse.
            // Read the actual rendered phase once, so a flag or a new pattern cannot leave orphan side flashes.
            var rev = WheelModel.FxPro.Segments(LedGroup.Rev)[0];
            int At(int i) => Rgb(frame[rev[i]]);
            for (int i = 0; i < rev.Length; ++i)
                if (taken[rev[i]] || ((i < 4 || i == 10 || i > 12) && At(i) != 0)) return;

            bool pulse = At(11) == 0xFD01FF && At(12) == 0xFD01FF;
            if (!pulse && (At(11) != 0 || At(12) != 0)) return;
            if (At(4) == 0xFF0000 && At(5) == 0xFF7A00 && At(6) == 0xFFFF00 &&
                At(7) == 0xFFFF00 && At(8) == 0xFF7A00 && At(9) == 0xFF0000)
            {
                // Both outer yellows were slightly warmer than the inner two on the measured row.
                frame[rev[5]].G = frame[rev[8]].G = 241;
            }
            else
            {
                for (int i = 4; i <= 9; ++i)
                    if (At(i) != 0x00FF00) return;
            }

            var right = WheelModel.FxPro.Segments(LedGroup.SideRight)[0];
            if (!pulse || intervention || taken[right[0]] || taken[right[1]]) return;
            frame[right[0]] = new LedColor(255, 0, 0, brightness);
            frame[right[1]] = new LedColor(253, 1, 255, brightness);
        }
    }
}
