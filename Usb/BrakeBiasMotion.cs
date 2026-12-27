using System;

namespace User.FXProRpmSync
{
    /// <summary>One direction for both arrows. Sample before publishing each immutable data snapshot.</summary>
    internal sealed class BrakeBiasMotion
    {
        private string car;
        private double last, at = double.NegativeInfinity, changedAt;
        private int direction;

        public void Sample(DashValues values, double now, string carKey)
        {
            double? bias = values?.Number("brakeBias");
            bool valid = values != null && values.Running && !values.InMenu && bias > 0 && bias < 100;
            if (!valid || carKey != car || now < at || now - at > 1)
            {
                car = carKey;
                last = bias ?? 0;
                direction = 0;
            }
            else if (Math.Abs(bias.Value - last) >= 0.045)
            {
                direction = Math.Sign(bias.Value - last);
                last = bias.Value;
                changedAt = now;
            }
            at = valid ? now : double.NegativeInfinity;
            if (values == null) return;
            double age = now - changedAt;
            values.Set("brakeBiasChanged", direction != 0 && age < 6);
            values.Set("brakeBiasForward", direction > 0 && age < 1.5);
            values.Set("brakeBiasRearward", direction < 0 && age < 1.5);
        }
    }
}
