using System;
using System.Collections.Generic;
using System.Globalization;

namespace User.FXProRpmSync
{
    /// <summary>
    /// A tap on the flasher can be shorter than a SimHub formula round. Read the raw controls
    /// on the telemetry thread, before thinning the feed for the LCD. Keep each session separate.
    /// </summary>
    internal sealed class TemerarioInstruments
    {
        internal const string Beam = "temerarioHighBeam", Wiper = "temerarioWiper",
            GainLoss = "temerarioGainLoss", Sign = "temerarioDeltaSign", Predicted = "temerarioPredictedLap";
        private const string Raw = "prop:DataCorePlugin.GameRawData.Telemetry.";
        internal const string Toggle = Raw + "dcToggleWindshieldWipers", Sweep = Raw + "dcTriggerWindshieldWipers",
            Optimal = Raw + "LapDeltaToSessionOptimalLap", Best = Raw + "LapDeltaToSessionBestLap";
        private double previous = double.NaN, beamUntil, sweepUntil;
        private bool held, wiping;

        // Only a dash asking for these instruments pays for the raw reads.
        internal static IEnumerable<string> Expand(IEnumerable<string> bindings)
        {
            bool delta = false;
            foreach (string key in bindings)
            {
                yield return key;
                if (string.Equals(key, Beam, StringComparison.OrdinalIgnoreCase)) yield return PorscheHeadlights.Flash;
                if (string.Equals(key, Wiper, StringComparison.OrdinalIgnoreCase))
                {
                    yield return Toggle;
                    yield return Sweep;
                }
                if (!delta && (string.Equals(key, GainLoss, StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(key, Sign, StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(key, Predicted, StringComparison.OrdinalIgnoreCase)))
                {
                    delta = true;
                    yield return Optimal;
                    yield return Optimal + "_OK";
                    yield return Best;
                    yield return Best + "_OK";
                }
            }
        }

        private static double? Valid(DashValues v, string field, string valid)
        {
            if (v.Truthy(valid) != true) return null;
            double? d = v.Number(field);
            return d.HasValue && Math.Abs(d.Value) < 999.995 ? d : null;
        }

        private void Clear()
        {
            previous = double.NaN;
            beamUntil = sweepUntil = double.NegativeInfinity;
            held = wiping = false;
        }

        internal void Sample(DashValues v)
        {
            if (v?.Running != true || v.Preview || v.InMenu ||
                !string.Equals(v.Game, "IRacing", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(v.CarId, TemerarioSides.CarId, StringComparison.OrdinalIgnoreCase))
            {
                if (!double.IsNaN(previous)) Clear();
                return;
            }

            // Before the first timed lap only some sectors have a reference. Zero is neutral.
            if (v.Has(Optimal + "_OK") || v.Has(Best + "_OK"))
            {
                double? bestDelta = Valid(v, Best, Best + "_OK");
                double d = Valid(v, Optimal, Optimal + "_OK") ?? bestDelta ?? 0;
                int ticks = (int)Math.Round(Math.Abs(d) * 100, MidpointRounding.AwayFromZero);
                string text = d == 0 ? "000:00" : (d < 0 ? "-" : "") +
                    (ticks / 100).ToString("000", CultureInfo.InvariantCulture) + ":" +
                    (ticks % 100).ToString("00", CultureInfo.InvariantCulture);
                v.Set(Sign, Math.Sign(d));
                v.Set(GainLoss, text);
                // A sector-optimal delta has a different baseline. Add only a valid best-lap delta
                // to the best lap, and retain the standard tracker fallback between references.
                double? lap = v.Number("bestLapTime");
                if (!v.InPitLane && lap > 0 && bestDelta.HasValue && Math.Abs(bestDelta.Value) <= lap.Value / 2)
                    v.Set(Predicted, lap.Value + bestDelta.Value);
                else v.Set(Predicted, v.Raw("predictedLapOrBest"));
            }

            else
            {
                v.Set(Sign, 0);
                v.Set(GainLoss, "000:00");
                v.Set(Predicted, v.Raw("predictedLapOrBest"));
            }

            double now = v.SessionTime;
            if (double.IsNaN(now) || double.IsInfinity(now) || !v.EngineOn)
            {
                Clear();
                return;
            }
            if (double.IsNaN(previous) || now < previous - .05 || now - previous > 1) Clear();
            previous = now;
            bool pressing = v.Truthy(PorscheHeadlights.Flash) == true;
            if (pressing && !held) beamUntil = now + .75;
            held = pressing;
            v.Set(Beam, now + .00001 < beamUntil);

            // The input can be a maintained switch or a one-shot command. Never infer a
            // latched state or a sweep rate when the game is no longer reporting activation.
            bool active = v.Truthy(Toggle) == true || v.Truthy(Sweep) == true;
            if (active && !wiping) sweepUntil = now + .75;
            wiping = active;
            v.Set(Wiper, active || now + .00001 < sweepUntil);
        }
    }
}
