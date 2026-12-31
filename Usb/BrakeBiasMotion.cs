using System;

namespace User.FXProRpmSync
{
    /// <summary>Sample the three controls once, before publishing each immutable data snapshot.</summary>
    internal sealed class BrakeBiasMotion
    {
        private enum Control { None, Bias, Tc, Abs }
        private string car;
        private double? lastBias, lastTc, lastAbs;
        private double at = double.NegativeInfinity, changedAt, latestAt;
        private int direction;
        private Control latest;

        public void Sample(DashValues values, double now, string carKey)
        {
            bool live = values != null && values.Running && !values.InMenu;
            if (!live || carKey != car || now < at || now - at > 1)
            {
                lastBias = lastTc = lastAbs = null;
                direction = 0;
                latest = Control.None;
            }
            car = carKey;
            at = live ? now : double.NegativeInfinity;
            if (values == null) return;

            double? bias = live ? values.Number("brakeBias") : null;
            if (!(bias > 0 && bias < 100)) bias = null;
            bool moved = bias.HasValue && lastBias.HasValue && Math.Abs(bias.Value - lastBias.Value) >= 0.045;
            if (!bias.HasValue || !lastBias.HasValue)
            {
                lastBias = bias;
                direction = 0;
            }
            else if (moved)
            {
                direction = Math.Sign(bias.Value - lastBias.Value);
                lastBias = bias;
                changedAt = now;
            }

            // Existing arrows and the longer bias panel are independent of the shared ribbon.
            double age = now - changedAt;
            values.Set("brakeBiasChanged", direction != 0 && age < 6);
            values.Set("brakeBiasForward", direction > 0 && age < 1.5);
            values.Set("brakeBiasRearward", direction < 0 && age < 1.5);

            bool tc = LevelChanged(ref lastTc, live ? values.Number("tcLevel") : null);
            bool abs = LevelChanged(ref lastAbs, live ? values.Number("absLevel") : null);
            // If two controls change in one sample there is no ordering information.
            // Prefer a directional adjustment, then ABS. Never resume an older notice.
            if (moved || abs || tc)
            {
                latest = moved ? Control.Bias : abs ? Control.Abs : Control.Tc;
                latestAt = now;
            }
            if (now - latestAt >= 1.5 || (latest == Control.Bias && !lastBias.HasValue)
                || (latest == Control.Tc && !lastTc.HasValue) || (latest == Control.Abs && !lastAbs.HasValue))
                latest = Control.None;
            values.Set("lastAdjustmentBias", latest == Control.Bias);
            values.Set("lastAdjustmentTc", latest == Control.Tc);
            values.Set("lastAdjustmentAbs", latest == Control.Abs);
        }

        private static bool LevelChanged(ref double? last, double? level)
        {
            if (!(level >= 0 && level < double.PositiveInfinity)) level = null;
            bool changed = level.HasValue && last.HasValue && Math.Abs(level.Value - last.Value) >= 0.5;
            last = level;
            return changed;
        }
    }
}
