using System;

namespace User.FXProRpmSync
{
    /// <summary>Four headlight pulses on the upper side lamps of the FX Pro, on the car's clock.</summary>
    internal sealed class PorscheHeadlights
    {
        internal const string Flash = "prop:DataCorePlugin.GameRawData.Telemetry.dcHeadlightFlash";
        internal const string OnScreen = "headlightFlashOnScreen";
        private const double Period = .25, Start = .15;
        private bool held;
        private double end = double.NegativeInfinity, previous = double.NegativeInfinity;
        private LightProfile owner;

        internal static bool Routed(LightProfile profile, WheelModel model, DashValues v) =>
            profile?.IRacingPorscheFlash == true && model == WheelModel.FxPro && v?.Running == true &&
            !v.InMenu && !v.Preview && !v.PitLimiter &&
            string.Equals(v.Game, "IRacing", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(v.CarId, "porsche992rgt3", StringComparison.OrdinalIgnoreCase) &&
            v.Truthy(Flash).HasValue;

        internal bool Lit(LightProfile profile, WheelModel model, DashValues v, CarState state, double now)
        {
            if (state != CarState.Driving || !Routed(profile, model, v))
            {
                owner = null;
                return false;
            }
            double t = LightEngine.BlinkClock(v, now);
            if (owner != profile || t < previous - .05 || t - previous > 1)
            {
                owner = profile;
                held = false;
                end = double.NegativeInfinity;
            }
            previous = t;
            bool pressed = v.Truthy(Flash) == true;
            // Each tap lasts only a few samples. Its first flash is in the current quarter second,
            // then three more. A held switch does not extend the sequence.
            if (pressed && !held)
            {
                double edge = v.SessionTime > 0 ? v.SessionTime : t;
                end = (Math.Floor((edge + .00001) / Period) + 4) * Period;
            }
            held = pressed;
            return !v.AbsActive && !v.TcActive && t + .00001 < end && (t + .00001) % Period >= Start;
        }

        internal static void Paint(LedColor[] frame, bool[] taken, byte brightness)
        {
            // The first LED on each side, in firmware order. Keep the pair together and below all alerts.
            if (!taken[17] && !taken[20]) frame[17] = frame[20] = new LedColor(37, 137, 255, brightness);
        }
    }
}
