using System;

namespace User.FXProRpmSync
{
    /// <summary>
    /// A pair of expensive transitions (e.g. ignition and the initial instruments) can slow
    /// a dash temporarily. Give it another try once it has run steadily at the lower rate.
    /// All times are seconds on the controller's monotonic clock.
    /// </summary>
    internal sealed class DashAutoRate
    {
        private double start = -1;
        private int frames, late, slowWindows, cleanWindows, cooldown = 4;
        public bool Lowered { get; private set; }

        public void Reset()
        {
            Lowered = false;
            start = -1;
            frames = late = slowWindows = cleanWindows = 0;
            cooldown = 4;
        }

        public int Observe(int wanted, bool enabled, double now, double gap)
        {
            if (wanted <= 30 || !enabled)
            {
                if (start >= 0) Reset();
                return wanted;
            }
            int current = Lowered ? 30 : wanted;
            if (start < 0) { start = now; return current; }
            frames++;
            if (gap * current >= 2) late += (int)Math.Min(10, gap * current - 1);
            if (now - start < 3) return current;

            if (!Lowered)
            {
                slowWindows = late * 6 > frames + late ? slowWindows + 1 : 0;
                cleanWindows = slowWindows == 0 ? cleanWindows + 1 : 0;
                if (cleanWindows >= 10) cooldown = 4;
                if (slowWindows >= 2) { Lowered = true; slowWindows = cleanWindows = 0; }
            }
            else
            {
                // Require both very few missed ticks and actual throughput. A single long stall
                // must not look like a quiet window just because the lateness counter is capped.
                bool steady = late <= 2 && frames >= (now - start) * 29;
                cleanWindows = steady ? cleanWindows + 1 : 0;
                if (cleanWindows >= cooldown)
                {
                    Lowered = false;
                    cleanWindows = 0;
                    cooldown = Math.Min(40, cooldown * 2);
                }
            }
            frames = late = 0;
            start = now;
            return Lowered ? 30 : wanted;
        }
    }
}
