using System;
using System.Collections.Generic;
using System.Linq;

namespace User.FXProRpmSync
{
    /// <summary>
    /// The wheel's 15 rev LEDs in real RPM: where each LED lights (0 = unused), its color, and the shift flash.
    /// Every source (car database, generated pattern, SimPro preset) produces one of these; per-car overrides edit
    /// it; RpmLightsMapper.ToSimPro turns it into SimPro's percent-of-max settings.
    /// </summary>
    public class RpmLayout
    {
        public int[] Rpm = new int[RpmLightsMapper.WheelLeds];
        public string[] Colors = Enumerable.Repeat(LedPalette.Off, RpmLightsMapper.WheelLeds).ToArray();

        /// <summary>RPM where all LEDs switch to FlashColor; 0 = no flash.</summary>
        public int FlashRpm;
        public string FlashColor = LedPalette.Blue;
        /// <summary>0 = solid, otherwise SimPro blink units.</summary>
        public int FlashBlinkUnits;
        /// <summary>
        /// The flash is the shift lights blinking out and back in, not a colour (a car whose redline has no colour of its own
        /// but a blink interval: most F1, LMU and ACC cars). USB mode only; SimPro's redline can only flash a colour.
        /// </summary>
        public bool FlashDark;
        /// <summary>Optional (iRacing): the flash as the car's dash plays it, one cycle of frames, each the colour of every
        /// rev LED ("#RRGGBB", null = dark). USB mode plays it on the game's clock; SimPro can't (it keeps FlashColor).</summary>
        public List<(double Seconds, string[] Colors)> FlashFrames;
        // Built once per car. Relative thresholds follow offsets and per-gear calibration.
        internal RevCycle[] GameCycles;
        internal string NeutralPair;
        internal bool ShowRpmInPits;

        // A brake-bias pointer must give the first lamp back as soon as the car calls for it,
        // even in a gear where the sequence starts below the generic near-redline guard.
        internal bool ShiftRowActive(string gear, double rpm)
        {
            if (GameCycles == null) return false;
            var steps = gear != null && Gears != null && Gears.TryGetValue(gear, out var g) ? g.Rpm : Rpm;
            foreach (int start in steps)
                if (start > 0 && rpm >= start) return true;
            return false;
        }

        internal List<(double Seconds, string[] Colors)> FramesAt(double rpm)
        {
            if (FlashRpm <= 0 || rpm < FlashRpm) return null;
            if (GameCycles != null)
                for (int i = GameCycles.Length - 1; i >= 0; --i)
                    if (rpm >= FlashRpm + GameCycles[i].AboveShift) return GameCycles[i].Frames;
            return FlashFrames;
        }

        /// <summary>Optional per-gear LED/flash RPMs ("R","N","1"..) for wheels with SimPro's Advanced mode.</summary>
        public Dictionary<string, GearCurve> Gears;

        /// <summary>Optional: RPM where a lit LED goes dark again (0 = stays lit until the flash), e.g. the BMW M Hybrid
        /// V8's pair moving inward. USB mode only; SimPro's lights can't switch an LED off.</summary>
        public int[] OffRpm;

        /// <summary>
        /// Optional: what the bar shows past the shift point, in stages (RevPhase), each from so many rpm above it. For
        /// cars whose own lights don't end at the flash: two colours taking turns (McLaren 720S GT3), another colour near
        /// the limiter (Corvette Z06 GT3.R), the bar going out but for two dots (BMW M4 GT3). USB mode only.
        /// </summary>
        public List<RevPhase> After;

        /// <summary>The stage past the shift point that shows at rpm (the highest one reached), or null.</summary>
        public RevPhase PhaseAt(double rpm)
        {
            if (After == null || After.Count == 0) return null;
            int shift = ShiftRpm;
            if (shift <= 0) return null;
            int step = StepBelowShift;
            RevPhase best = null;
            double bestAt = 0;
            foreach (var p in After)
            {
                if (p == null) continue;
                double at = shift + p.StartAbove(step);
                if (rpm >= at && (best == null || at >= bestAt)) { best = p; bestAt = at; }
            }
            return best;
        }

        /// <summary>
        /// The last step of the bar: from the highest light below the shift point up to it (0 when there is none). Cars
        /// space their lights closer in the higher gears, and a stage past the shift point can be one more such step on.
        /// </summary>
        public int StepBelowShift
        {
            get
            {
                int shift = ShiftRpm, below = 0;
                foreach (var r in Rpm) if (r > below && r < shift) below = r;
                return below > 0 ? shift - below : 0;
            }
        }

        /// <summary>Whether LED i is lit at rpm (its own RPM reached, and not yet past its off RPM).</summary>
        public bool Lit(int i, double rpm) => Rpm[i] > 0 && rpm >= Rpm[i] && !(OffRpm != null && OffRpm[i] > 0 && rpm >= OffRpm[i]);

        public RpmLayout Clone()
        {
            var c = (RpmLayout)MemberwiseClone();
            c.Rpm = (int[])Rpm.Clone();
            c.Colors = (string[])Colors.Clone();
            c.Gears = Gears?.ToDictionary(g => g.Key, g => g.Value.Clone());
            c.OffRpm = (int[])OffRpm?.Clone();
            c.After = After?.Select(p => p?.Clone()).ToList();
            return c;
        }

        /// <summary>The RPM where the sequence completes: the flash, or else the highest LED.</summary>
        public int ShiftRpm => FlashRpm > 0 ? FlashRpm : Rpm.DefaultIfEmpty(0).Max();

        /// <summary>Moves every LED, the flash and any per-gear curves by offset RPM (unused LEDs stay unused).</summary>
        public RpmLayout Offset(int offset)
        {
            var c = Clone();
            int Move(int v) => v <= 0 ? 0 : Math.Max(1, v + offset);
            for (int i = 0; i < c.Rpm.Length; i++) c.Rpm[i] = Move(c.Rpm[i]);
            if (c.OffRpm != null) for (int i = 0; i < c.OffRpm.Length; i++) c.OffRpm[i] = Move(c.OffRpm[i]);
            c.FlashRpm = Move(c.FlashRpm);
            if (c.Gears != null)
                foreach (var g in c.Gears.Values)
                {
                    for (int i = 0; i < g.Rpm.Length; i++) g.Rpm[i] = Move(g.Rpm[i]);
                    g.FlashRpm = Move(g.FlashRpm);
                }
            return c;
        }

        /// <summary>One gear's curve as a plain layout (for wheels that can't do per-gear curves themselves).</summary>
        public RpmLayout ForGear(string gear)
        {
            // Only the selected curve is used. Avoid cloning every other gear on every USB tick.
            var c = (RpmLayout)MemberwiseClone();
            c.Gears = null;
            c.Colors = (string[])Colors.Clone();
            c.OffRpm = (int[])OffRpm?.Clone();
            c.After = After?.Select(p => p?.Clone()).ToList();
            if (Gears != null && Gears.TryGetValue(gear, out var g))
            {
                c.Rpm = (int[])g.Rpm.Clone();
                c.FlashRpm = g.FlashRpm;
                if (c.After != null)
                    foreach (var phase in c.After)
                        if (phase?.GearOffsets != null && phase.GearOffsets.TryGetValue(gear, out var delta))
                            phase.AboveShiftRpm = delta;
                c.GameCycles = g.GameCycles ?? GameCycles;
                if (c.GameCycles != null) c.FlashFrames = c.GameCycles[0].Frames;
            }
            else c.Rpm = (int[])Rpm.Clone();
            return c;
        }

        /// <summary>As fractions of the shift point, for the animated previews.</summary>
        public LedLayout ToPreview()
        {
            double shift = Math.Max(1, ShiftRpm);
            var p = new LedLayout
            {
                FlashColor = FlashRpm > 0 && !FlashDark ? FlashColor : null,
                FlashBlinks = FlashBlinkUnits > 0,
            };
            for (int i = 0; i < Rpm.Length; i++)
            {
                p.Fractions[i] = Rpm[i] <= 0 ? 0 : Rpm[i] / shift;
                p.Colors[i] = Colors[i];
            }
            return p;
        }

        // ---------- Builders ----------

        /// <summary>From a car's real shift lights: its N LEDs stretched over the wheel's 15, colors snapped to the palette.</summary>
        /// <param name="exactColours">The car's own colours (USB mode drives any RGB); else snapped to SimPro's palette.</param>
        public static RpmLayout FromProfile(CarLedProfile car, bool includeGears, bool exactColours = false)
        {
            // Most common curve = the "default" curve (also used for gears the car data doesn't list).
            var defaultCurve = car.MainCurve ?? car.GearRpm.Values
                .GroupBy(v => string.Join(",", v)).OrderByDescending(g => g.Count()).First().First();

            string Colour(string c) => exactColours ? ExactColour(c) : RpmLightsMapper.ToSimProColor(c);
            var map = exactColours && car.FixedShiftRow ? CentredRow(car.LedNumber, car.PairedShiftRow) : SourceMap(car, defaultCurve);
            var layout = new RpmLayout();
            var redColor = Colour(car.Colors[0]);
            for (int j = 0; j < RpmLightsMapper.WheelLeds; j++)
            {
                int src = map[j];
                if (src == 0) continue; // Outside a fixed-size shift row.
                var color = Colour(car.Colors[src]);
                bool off = color == null || defaultCurve[src] <= 0;
                layout.Rpm[j] = off ? 0 : defaultCurve[src];
                layout.Colors[j] = off ? LedPalette.Off : color;
                if (car.OffRpm != null && !off && src < car.OffRpm.Length && car.OffRpm[src] > 0)
                    (layout.OffRpm ?? (layout.OffRpm = new int[RpmLightsMapper.WheelLeds]))[j] = car.OffRpm[src];
            }
            // The flash: the redline colour, or (no colour but a blink interval) the lit lights blinking out and back. It can't
            // come before the last light (a few records have a redline below their last LED).
            bool dark = redColor == null && car.RedlineBlinkIntervalMs > 0;
            bool flashes = defaultCurve[0] > 0 && (redColor != null || dark);
            layout.FlashRpm = flashes ? Math.Max(defaultCurve[0], layout.Rpm.Max()) : 0;
            layout.FlashDark = flashes && dark;
            layout.FlashColor = redColor ?? LedPalette.Blue;
            layout.FlashBlinkUnits = car.RedlineBlinkIntervalMs > 0
                ? Math.Max(1, (int)Math.Round(car.RedlineBlinkIntervalMs / RpmLightsMapper.BlinkMsPerUnit)) : 0;
            if (car.FlashFrames != null && layout.FlashRpm > 0)
                layout.FlashFrames = car.FlashFrames.Select(f => (f.Seconds, Enumerable.Range(0, RpmLightsMapper.WheelLeds)
                    .Select(j => map[j] > 0 && map[j] < f.Colours.Length && f.Colours[map[j]] != null ? Colour(f.Colours[map[j]]) : null).ToArray())).ToList();

            if (includeGears && (car.GearRpm.Values.Any(v => !v.SequenceEqual(defaultCurve)) ||
                (exactColours && car.MultiBlink?.Gears?.Count > 0)))
            {
                layout.Gears = new Dictionary<string, GearCurve>();
                foreach (var gear in RpmLightsMapper.SimProGears)
                {
                    var curve = car.GearRpm.TryGetValue(gear, out var c) ? c : defaultCurve;
                    var gc = new GearCurve();
                    for (int j = 0; j < RpmLightsMapper.WheelLeds; j++)
                        // 0 in a gear's curve = lit from idle (e.g. the Porsche Cup's 1st gear), not unused.
                        gc.Rpm[j] = layout.Rpm[j] > 0 ? Math.Max(1, curve[map[j]]) : 0;
                    // a light this gear never lights (CarLightsDatabase.NeverRpm) doesn't push the flash out of reach
                    gc.FlashRpm = layout.FlashRpm > 0 ? Math.Max(curve[0], gc.Rpm.Where(v => v < CarLightsDatabase.NeverRpm).DefaultIfEmpty(0).Max()) : 0;
                    layout.Gears[gear] = gc;
                }
            }
            if (exactColours && car.MultiBlink != null) layout.SetGameCycles(car, map);
            if (exactColours && car.FixedShiftRow && (car.SteadyShiftRow || car.PostShift != null))
            {
                // Only real lamp positions take the shift colour. The stage editor
                // can still replace or disable what comes next.
                var solid = layout.Rpm.Select(rpm => rpm > 0 ? layout.FlashColor : null).ToArray();
                layout.FlashFrames = new List<(double, string[])> { (1.0, solid) };
                layout.GameCycles = new[] { new RevCycle { AboveShift = 0, Frames = layout.FlashFrames } };
                if (car.PostShift != null)
                {
                    var stage = car.PostShift.Clone();
                    if (stage.AlternateSlots != null)
                        stage.AlternateSlots = new string(map.Select(src => src == 0 ? '.' : stage.AlternateSlots[src - 1]).ToArray());
                    layout.After = new List<RevPhase> { stage };
                }
            }
            return layout;
        }

        // Zero marks the unused ends. All actual lamp indices are one-based.
        internal static int[] CentredRow(int n, bool paired)
        {
            var map = new int[RpmLightsMapper.WheelLeds];
            int offset = (map.Length - n) / 2;
            // An even number of mirrored lamps on an odd bar leaves the single centre LED dark.
            for (int i = 0; i < n; ++i) map[offset + i + (paired && i >= n / 2 ? 1 : 0)] = i + 1;
            return map;
        }

        private void SetGameCycles(CarLedProfile car, int[] map)
        {
            var rev = car.MultiBlink;
            var main = RevCycle.Map(rev, car.BlinkSlots, map, car.FixedShiftRow);
            if (main == null) return;
            var gears = new Dictionary<string, RevCycle[]>();
            if (Gears != null)
                foreach (var key in Gears.Keys)
                {
                    if (rev.Gears == null || !rev.Gears.TryGetValue(key, out var g)) continue;
                    var cycles = RevCycle.Map(g, car.BlinkSlots, map, car.FixedShiftRow);
                    if (cycles == null) return;
                    gears[key] = cycles;
                }
            GameCycles = main;
            ShowRpmInPits = car.ShowRpmInPits;
            FlashRpm = RevCycle.Start(rev, car.FixedShiftRow);
            FlashFrames = main[0].Frames;
            FlashColor = rev.BlinkColour ?? FlashColor;
            if (car.PairedShiftRow) NeutralPair = FlashColor;
            if (Gears == null) return;
            foreach (var pair in Gears)
            {
                bool found = gears.TryGetValue(pair.Key, out var cycles);
                pair.Value.GameCycles = found ? cycles : main;
                var row = found ? rev.Gears[pair.Key] : rev;
                pair.Value.FlashRpm = RevCycle.Start(row, car.FixedShiftRow);
            }
        }

        /// <summary>
        /// Which of the car's LEDs (1..N in its data) each of the wheel's 15 shows, keeping order so symmetric patterns
        /// stay symmetric. A car with fewer LEDs is stretched by giving the extra slots to lit LEDs only: an unused LED
        /// (a gap in the pattern) stays one slot wide, as on the real car (the BMW M4 GT3's 12, with a gap each side,
        /// becomes G G G · Y Y R R R Y Y · G G G, not G G · · Y Y R R R Y Y · · G G). More LEDs than 15 are sampled evenly.
        /// </summary>
        internal static int[] SourceMap(CarLedProfile car, int[] curve)
        {
            int n = car.LedNumber, w = RpmLightsMapper.WheelLeds;
            bool Off(int src) => src >= curve.Length || curve[src] <= 0 || RpmLightsMapper.ToSimProColor(car.Colors[src]) == null;
            var map = Stretch(n, w, Off);
            return Mirrored(n, w, Off, curve, map) ?? map;
        }

        /// <summary>`n` lights (1..n, `off` = unused) over `w` slots, keeping order: each unused light takes one slot, the lit ones share the rest.</summary>
        private static int[] Stretch(int n, int w, Func<int, bool> off)
        {
            var map = new int[w];
            if (n <= 1 || w <= 1) { for (int j = 0; j < w; j++) map[j] = 1; return map; }
            int offCount = Enumerable.Range(1, n).Count(off), lit = n - offCount;
            if (n >= w || lit == 0 || offCount >= w)
            {
                for (int j = 0; j < w; j++) map[j] = 1 + (int)Math.Round(j * (n - 1) / (double)(w - 1));
                return map;
            }
            // slot j shows the LED whose span holds its middle
            double litWidth = (w - offCount) / (double)lit;
            var ends = new double[n];
            double at = 0;
            for (int i = 0; i < n; i++) { at += off(i + 1) ? 1 : litWidth; ends[i] = at; }
            for (int j = 0; j < w; j++)
            {
                double mid = j + 0.5;
                int i = 0;
                while (i < n - 1 && mid >= ends[i] - 1e-9) i++;
                map[j] = i + 1;
            }
            return map;
        }

        /// <summary>
        /// A car whose lights are mirrored (the same rpm at both ends, working in) stays mirrored on the wheel. An even number
        /// of lights stretched over the wheel's odd 15 by the rule above comes out a step ahead on one side (the Ligier JS P320's
        /// 10: 1 2 2 3 4 4 5 6 6 7 8 8 9 10 10), so the left half is stretched, the middle takes the innermost light (the
        /// middle one of an odd car) and the right half mirrors the left. Null = the car isn't mirrored, or already is on the
        /// wheel, and the rule above stands (the BMW M4 GT3's gaps came out right and were checked in the game).
        /// </summary>
        private static int[] Mirrored(int n, int w, Func<int, bool> off, int[] curve, int[] map)
        {
            if (n < 3 || n >= w || w % 2 == 0) return null;
            int R(int src) => off(src) ? 0 : curve[src];
            for (int i = 1; i <= n / 2; i++)
                if (off(i) != off(n + 1 - i) || R(i) != R(n + 1 - i)) return null;      // the car isn't mirrored
            int half = w / 2;
            bool mirroredAlready = true;
            for (int j = 0; j < half; j++) if (R(map[j]) != R(map[w - 1 - j])) mirroredAlready = false;
            if (mirroredAlready) return null;
            var left = Stretch(n / 2, half, off);
            var result = new int[w];
            for (int j = 0; j < half; j++) { result[j] = left[j]; result[w - 1 - j] = n + 1 - left[j]; }
            result[half] = n % 2 == 1 ? (n + 1) / 2 : n / 2;
            return result;
        }

        /// <summary>A car data colour ("#AARRGGBB", "#RRGGBB" or a name) as "#RRGGBB"; null when transparent or near black (off).</summary>
        internal static string ExactColour(string s)
        {
            if (RpmLightsMapper.ToSimProColor(s) == null) return null;
            var c = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(s.Trim());
            return $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        }

        /// <summary>
        /// A pattern laid on a car's own shift light numbers: its first lit LED at `first`, its last at `last`, the others between in
        /// the pattern's order (LEDs that share a place in the pattern share an rpm), the flash at `blink` (at `last` when the game gives none).
        /// </summary>
        public static RpmLayout FromAnchors(LedLayout pattern, double first, double last, double blink, int flashBlinkUnits)
        {
            var layout = new RpmLayout();
            var lit = pattern.Fractions.Where(f => f > 0).ToList();
            double lo = lit.Count > 0 ? lit.Min() : 0, hi = lit.Count > 0 ? lit.Max() : 1;
            for (int i = 0; i < RpmLightsMapper.WheelLeds; i++)
            {
                double f = pattern.Fractions[i];
                if (f <= 0) { layout.Rpm[i] = 0; layout.Colors[i] = LedPalette.Off; continue; }
                double k = hi > lo ? (f - lo) / (hi - lo) : 1;
                layout.Rpm[i] = Math.Max(1, (int)Math.Round(first + (last - first) * k));
                layout.Colors[i] = pattern.Colors[i];
            }
            if (pattern.FlashColor != null)
            {
                layout.FlashRpm = (int)Math.Round(blink > last ? blink : last);
                layout.FlashColor = pattern.FlashColor;
                layout.FlashBlinkUnits = pattern.FlashBlinks ? flashBlinkUnits : 0;
            }
            return layout;
        }

        /// <summary>From a pattern (fractions of the shift point), with the shift point at shiftRpm.</summary>
        public static RpmLayout FromPattern(LedLayout pattern, double shiftRpm, int flashBlinkUnits)
        {
            var layout = new RpmLayout();
            for (int i = 0; i < RpmLightsMapper.WheelLeds; i++)
            {
                bool off = pattern.Fractions[i] <= 0;
                layout.Rpm[i] = off ? 0 : Math.Max(1, (int)Math.Round(pattern.Fractions[i] * shiftRpm));
                layout.Colors[i] = off ? LedPalette.Off : pattern.Colors[i];
            }
            if (pattern.FlashColor != null)
            {
                layout.FlashRpm = (int)Math.Round(shiftRpm);
                layout.FlashColor = pattern.FlashColor;
                layout.FlashBlinkUnits = pattern.FlashBlinks ? flashBlinkUnits : 0;
            }
            return layout;
        }
    }

    /// <summary>
    /// A car's own shift light numbers where the game gives them instead of a light layout (iRacing: the first light, the last
    /// light and where the bar blinks; its "shift" rpm sits between them and isn't used). 0 = not given.
    /// </summary>
    public struct ShiftAnchors
    {
        public double First, Shift, Last, Blink;

        /// <summary>A usable ramp: a first light below a last one.</summary>
        public bool Valid => First > 0 && Last > First;

        public bool SameAs(ShiftAnchors o) => Math.Abs(o.First - First) < 1 && Math.Abs(o.Last - Last) < 1 && Math.Abs(o.Blink - Blink) < 1;
    }

    /// <summary>How a stage past the shift point looks: the whole bar in one colour, two colours on every other light
    /// (taking turns when it blinks), or only the lights in the middle.</summary>
    [Newtonsoft.Json.JsonConverter(typeof(Newtonsoft.Json.Converters.StringEnumConverter))]
    public enum PhaseLook { All, Alternate, Centre }

    /// <summary>
    /// One stage of the rev bar past the shift point (RpmLayout.After). It starts so many rpm above the shift point
    /// rather than at an rpm of its own, so it follows the car's shift point in every gear and any offset.
    /// </summary>
    public class RevPhase
    {
        /// <summary>Rpm above the shift point (the flash, or the last light) where it starts; 0 = at the shift point, in place of the flash.</summary>
        public int AboveShiftRpm;
        // Internal, read-only after construction. Driver-defined stages use their own single offset.
        internal IReadOnlyDictionary<string, int> GearOffsets;
        // Measured layouts only. '1' and '2' select the two colours, '.' is a physical gap.
        internal string AlternateSlots;
        /// <summary>
        /// Added to AboveShiftRpm: so many steps of the car's own light spacing in that gear (RpmLayout.StepBelowShift).
        /// The McLaren 720S GT3's blue and red come exactly one step after its all blue, in every gear, though the
        /// step is 258 rpm in first and 119 in fifth.
        /// </summary>
        public double AboveSteps;

        /// <summary>Rpm above the shift point where it starts, for a bar whose last step is `step` rpm.</summary>
        public double StartAbove(int step) => Math.Max(0, AboveShiftRpm) + Math.Max(0, AboveSteps) * step;

        public PhaseLook Look = PhaseLook.All;
        public string Color1 = "#eeeeee";
        /// <summary>Alternate: the colour of every other light.</summary>
        public string Color2 = "#ff0054";
        /// <summary>Centre: how many lights in the middle stay lit.</summary>
        public int Count = 2;
        /// <summary>Blinks per second (0 = steady). Alternate: how often the two colours trade places.</summary>
        public double BlinkHz;

        public RevPhase Clone() => (RevPhase)MemberwiseClone();

        [Newtonsoft.Json.JsonIgnore]
        public string Summary =>
            (Look == PhaseLook.Alternate ? "two colours taking turns" : Look == PhaseLook.Centre ? $"{Math.Max(1, Count)} lights in the middle" : "one colour") +
            (AboveSteps > 0 ? $" from {AboveSteps:0.##} light step{(AboveSteps == 1 ? "" : "s")}{(AboveShiftRpm > 0 ? $" and {AboveShiftRpm} rpm" : "")} above"
             : AboveShiftRpm > 0 ? $" from {AboveShiftRpm} rpm above" : " at the shift point");

        /// <summary>The colour of light `i` of `n` at time `now`; null = dark.</summary>
        public string ColourAt(int i, int n, double now)
        {
            bool flip = BlinkHz > 0 && (int)(now * BlinkHz * 2) % 2 == 1;
            switch (Look)
            {
                case PhaseLook.Alternate:
                    if (AlternateSlots != null)
                    {
                        int k = LightEngine.RevSource(i, n, AlternateSlots.Length);
                        if (k >= AlternateSlots.Length || AlternateSlots[k] == '.') return null;
                        return (AlternateSlots[k] == '1') != flip ? Color1 : Color2;
                    }
                    return (i % 2 == 0) != flip ? Color1 : Color2;
                case PhaseLook.Centre:
                    int count = Math.Max(1, Math.Min(n, Count));
                    int first = (n - count) / 2;
                    return i >= first && i < first + count && !flip ? Color1 : null;
                default:
                    return flip ? null : Color1;
            }
        }
    }

    /// <summary>
    /// The lights past the shift point of the cars where they were measured in the game, by car key ("Game | CarId").
    /// Only what is known: a stage that needs an rpm nobody measured is not here (the Corvette Z06 GT3.R's blue near the
    /// limiter; the Car tuning editor has it as a starting point to set by hand). A car's adjustment replaces or removes them.
    /// </summary>
    public static class KnownRevPhases
    {
        /// <summary>
        /// Cars with measured stages that need a dedicated mapping. A complete M4 record
        /// supplies the current RPM boundaries for both blocks and both final colours.
        /// </summary>
        public static bool PreferOwn(string carKey) => carKey != null && (known.ContainsKey(carKey) || OwnProfiles.ContainsKey(carKey));

        /// <summary>A fresh profile with the measured geometry of the car, if known.</summary>
        public static CarLedProfile Profile(string carKey) => Profile(carKey, null);

        internal static CarLedProfile Profile(string carKey, CarRev rev) =>
            carKey != null && OwnProfiles.TryGetValue(carKey, out var make) ? make(rev) : null;

        private static readonly Dictionary<string, Func<CarRev, CarLedProfile>> OwnProfiles =
            new Dictionary<string, Func<CarRev, CarLedProfile>>(StringComparer.OrdinalIgnoreCase)
            {
                ["IRacing | bmwm4gt3"] = BmwM4Gt3,
                ["IRacing | mclaren720sgt3"] = McLaren720S,
            };

        // The 720S fills eight lamps, lights all ten blue, then replaces six of
        // those blues with red. Keep both gaps and the two red centres. Only use
        // a complete compatible record. Otherwise the existing database path
        // and its one-step estimate are still available.
        private static CarLedProfile McLaren720S(CarRev rev)
        {
            if (rev?.Gears == null) return null;
            const string G = "#00FF00", Y = "#FFC000", O = "#FF4B01", R = "#FF0000", B = "#0857FF", Off = "#00000000";
            const string last = "1212112121";
            var ramp = new[] { G, G, Y, Y, O, O, R, R };
            bool Read(CarRev row, out int[] curve)
            {
                curve = null;
                if (row == null || row.ColourGuessed || row.BlinkRpm != 0 || row.Lights.Count != 10 ||
                    row.Lights.Any(l => !(l.Pos >= 0 && l.Pos <= 1) || l.Stages.Count == 0)) return false;
                var lamps = row.Lights.OrderBy(l => l.Pos).ToArray();
                var slots = CarLightsDatabase.Slots(lamps.Select(l => l.Pos).ToList());
                if (slots.Count != 12 || slots[2] != null || slots[9] != null) return false;
                int blue = lamps[8].Stages[0].Rpm, prev = 0;
                if (blue <= 0 || row.High <= blue || row.High >= CarLightsDatabase.NeverRpm) return false;
                var result = new int[13];
                result[0] = blue;
                for (int i = 0; i < lamps.Length; ++i)
                {
                    var s = lamps[i].Stages;
                    int b = i < 8 ? 1 : 0;
                    bool red = last[i] == '1';
                    if (s.Count != b + (red ? 2 : 1) || s[b].Rpm != blue ||
                        !string.Equals(s[b].Colour, B, StringComparison.OrdinalIgnoreCase) ||
                        (red && (s[b+1].Rpm != row.High || !string.Equals(s[b+1].Colour, R, StringComparison.OrdinalIgnoreCase)))) return false;
                    if (i < 8 && (s[0].Rpm <= prev || s[0].Rpm >= blue ||
                        !string.Equals(s[0].Colour, ramp[i], StringComparison.OrdinalIgnoreCase))) return false;
                    result[i + (i < 2 ? 1 : i < 8 ? 2 : 3)] = prev = s[0].Rpm;
                }
                curve = result;
                return true;
            }
            if (!Read(rev, out var main)) return null;
            var curves = new Dictionary<string, int[]>();
            var offsets = new Dictionary<string, int>();
            foreach (string key in new[] { "R", "N", "1", "2", "3", "4", "5", "6" })
            {
                if (!rev.Gears.TryGetValue(key, out var gear) || !Read(gear, out var values)) return null;
                curves.Add(key, values);
                offsets.Add(key, gear.High - values[0]);
            }
            return new CarLedProfile
            {
                CarName = "McLaren 720S GT3", LedNumber = 12, FixedShiftRow = true,
                MatchedBy = "iRacing 720S lamp stages per gear",
                Colors = new[] { B, G, G, Off, Y, Y, O, O, R, R, Off, B, B },
                MainCurve = main, GearRpm = curves,
                PostShift = new RevPhase
                {
                    Look = PhaseLook.Alternate, Color1 = R, Color2 = B, AboveShiftRpm = rev.High - main[0],
                    GearOffsets = offsets, AlternateSlots = last.Insert(8, ".").Insert(2, "."),
                },
            };
        }

        // Ten lamps, two gaps. The two whites after solid red are a separate threshold
        // in each gear. Preserve the gear's interval through calibration and offsets.
        private static CarLedProfile BmwM4Gt3(CarRev rev)
        {
            const string G = "#00FF00", B = "#0097FF", R = "#FF0000", W = "#FFFFFF", Off = "#00000000";
            var fallback = new Dictionary<string, (int green, int blue, int red, int white)>
            {
                ["R"] = (4500, 5500, 6500, 6600), ["N"] = (4500, 5500, 6500, 6600),
                ["1"] = (5477, 6037, 6597, 7157), ["2"] = (5947, 6347, 6747, 7147),
                ["3"] = (5957, 6257, 6597, 6917), ["4"] = (6133, 6405, 6677, 6949),
                ["5"] = (6070, 6310, 6550, 6990), ["6"] = (6200, 6700, 7200, 7245),
            };

            bool Read(CarRev row, out (int green, int blue, int red, int white) at)
            {
                at = default;
                if (row == null || row.ColourGuessed || row.BlinkRpm != 0 || row.Lights.Count != 10 ||
                    row.Lights.Any(l => l.Stages.Count != 3 || !(l.Pos >= 0 && l.Pos <= 1))) return false;
                var lamps = row.Lights.OrderBy(l => l.Pos).ToArray();
                var slots = CarLightsDatabase.Slots(lamps.Select(l => l.Pos).ToList());
                if (slots.Count != 12 || slots[2] != null || slots[9] != null) return false;
                var first = lamps[0].Stages;
                at = (first[0].Rpm, lamps[5].Stages[0].Rpm, first[1].Rpm, first[2].Rpm);
                if (at.green <= 0 || at.blue <= at.green || at.red <= at.blue || at.white <= at.red ||
                    at.white >= CarLightsDatabase.NeverRpm) return false;
                for (int i = 0; i < lamps.Length; i++)
                {
                    var s = lamps[i].Stages;
                    if (s[0].Rpm != (i < 5 ? at.green : at.blue) || s[1].Rpm != at.red || s[2].Rpm != at.white ||
                        !string.Equals(s[0].Colour, i < 5 ? G : B, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(s[1].Colour, R, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(s[2].Colour, i == 4 || i == 5 ? W : null, StringComparison.OrdinalIgnoreCase))
                        return false;
                }
                return true;
            }

            // Do not mix thresholds from different versions of the car.
            var rows = new Dictionary<string, (int green, int blue, int red, int white)>();
            bool complete = Read(rev, out var main);
            foreach (string key in fallback.Keys)
            {
                if (rev?.Gears == null || !rev.Gears.TryGetValue(key, out var gear) || !Read(gear, out var values))
                { complete = false; break; }
                rows.Add(key, values);
            }
            if (!complete) { rows = fallback; main = fallback["4"]; }

            int[] Curve((int green, int blue, int red, int white) v) => new[] { v.red, v.green, v.green, 0,
                v.green, v.green, v.green, v.blue, v.blue, v.blue, 0, v.blue, v.blue };
            return new CarLedProfile
            {
                CarName = "BMW M4 GT3", LedNumber = 12, FixedShiftRow = true,
                MatchedBy = complete ? "iRacing M4 lamp stages per gear" : "M4 measured fallback",
                Colors = new[] { R, G, G, Off, G, G, G, B, B, B, Off, B, B },
                GearRpm = rows.ToDictionary(p => p.Key, p => Curve(p.Value)), MainCurve = Curve(main),
                PostShift = new RevPhase
                {
                    Look = PhaseLook.Centre, Count = 2, Color1 = W, AboveShiftRpm = main.white - main.red,
                    GearOffsets = rows.ToDictionary(p => p.Key, p => p.Value.white - p.Value.red),
                },
            };
        }

        private static readonly Dictionary<string, RevPhase[]> known = new Dictionary<string, RevPhase[]>(StringComparer.OrdinalIgnoreCase)
        {
            // McLaren 720S GT3 (iRacing), measured 2026-10-12 (2674 frames of the car's dash with rpm and gear): the light data
            // is right up to all blue; then the bar turns red and blue on every other light (R B R B R R B R B R on its 10, the
            // ends red), steady, never trading places. It comes one step of the car's own light spacing after the blue in
            // every gear: +250 rpm in 1st, +203 in 2nd, +181 in 3rd, +150 in 4th, +119 in 5th, the spacing being 258, 197,
            // 161, 136 and 119.
            ["IRacing | mclaren720sgt3"] = new[] { new RevPhase { AboveSteps = 1, Look = PhaseLook.Alternate, Color1 = "#FF0000", Color2 = "#0000FF" } },
        };

        /// <summary>A fresh copy of the car's stages, or null when none are known.</summary>
        public static List<RevPhase> For(string carKey)
        {
            if (carKey != null && known.TryGetValue(carKey, out var p)) return p.Select(x => x.Clone()).ToList();
            var stage = Profile(carKey)?.PostShift;
            return stage == null ? null : new List<RevPhase> { stage };
        }
    }

    internal sealed class RevCycle
    {
        internal int AboveShift;
        internal List<(double Seconds, string[] Colors)> Frames;

        // A steady stage can start before the first blink (296). A later red blink (Temerario)
        // must never move the start of the blue cycle up to the end of the range.
        internal static int Start(CarRev rev, bool fixedRow) =>
            fixedRow && rev.High < rev.BlinkRpm ? rev.High : rev.BlinkRpm;

        internal static RevCycle[] Map(CarRev rev, double?[] slots, int[] map, bool steadyShift)
        {
            var source = map.Select(i => i == 0 ? null : slots[i - 1]).ToArray();
            int shift = Start(rev, steadyShift);
            var at = source.Select(s => s == null ? -1 : rev.BlinkPos.FindIndex(p => Math.Abs(p - s.Value) <= 1e-3)).ToArray();
            if (at.Where((k, i) => k < 0 && source[i] != null).Any()) return null;
            var cycles = new List<RevCycle>();
            bool Add(int rpm, List<BlinkFrame> frames)
            {
                var mapped = new List<(double, string[])>();
                foreach (var frame in frames)
                {
                    if (double.IsInfinity(frame.Seconds)) return false;
                    var row = at.Select(k => k < 0 ? null : frame.Colours[k]).ToArray();
                    for (int i = 0; i < row.Length; ++i)
                        if (row[i] != null && (row[i] = RpmLayout.ExactColour(row[i])) == null) return false;
                    mapped.Add((frame.Seconds, row));
                }
                if (!mapped.Any(f => f.Item2.Any(c => c != null))) return false;
                cycles.Add(new RevCycle { AboveShift = rpm - shift, Frames = mapped });
                return true;
            }
            // The shift colour remains solid until the blink threshold of this gear.
            if (steadyShift && rev.High < rev.BlinkRpm)
            {
                var row = at.Select(k => k < 0 ? null : RpmLayout.ExactColour(rev.BlinkColour)).ToArray();
                cycles.Add(new RevCycle { AboveShift = 0, Frames = new List<(double, string[])> { (1.0, row) } });
            }
            if (!Add(rev.BlinkRpm, rev.BlinkFrames)) return null;
            foreach (var cycle in rev.LaterBlinks)
                if (!Add(cycle.Rpm, cycle.Frames)) return null;
            return cycles.ToArray();
        }
    }

    public class GearCurve
    {
        public int[] Rpm = new int[RpmLightsMapper.WheelLeds];
        public int FlashRpm;
        internal RevCycle[] GameCycles;
        public GearCurve Clone() => new GearCurve { Rpm = (int[])Rpm.Clone(), FlashRpm = FlashRpm, GameCycles = GameCycles };
    }

    public enum OverrideKind { Offset, Custom, Pattern, Calibrated }

    /// <summary>A saved per-car adjustment, keyed by "Game | CarId".</summary>
    public class CarOverride
    {
        public string CarKey;
        public string Game;
        public string CarId;
        public string CarName;
        public OverrideKind Kind = OverrideKind.Offset;
        public int OffsetRpm;
        public RpmLayout Custom;
        /// <summary>For Pattern overrides: the pattern/colors to use instead of the car's own lights.</summary>
        public FallbackStyle Style;
        /// <summary>Calibrated: the measured best upshift per gear ("1", "2", ...; ShiftCalibrator).</summary>
        public Dictionary<string, int> ShiftByGear;
        public DateTime UpdatedUtc = DateTime.UtcNow;
        /// <summary>
        /// What this car's bar shows past the shift point (RpmLayout.After), on top of whatever Kind does to the lights
        /// up to it. USB mode only. Null = the car's own, where the plugin knows them (KnownRevPhases); an empty list =
        /// none (the flash stays to the limiter), which is also how the car's own are switched off.
        /// </summary>
        public List<RevPhase> After;

        /// <param name="baseLayout">The car's own lights (database or fallback); null when unknown.</param>
        /// <param name="presetTemplate">The SimPro preset's original rpm_lights, for the "your preset" pattern.</param>
        public RpmLayout Apply(RpmLayout baseLayout, Newtonsoft.Json.Linq.JObject presetTemplate)
        {
            var layout = UpToShift(baseLayout, presetTemplate);
            if (layout == null) return null;
            // this adjustment's own stages, or else the car's (a custom layout or a pattern starts without them)
            var after = After ?? baseLayout?.After;
            layout.After = after == null || after.Count == 0 ? null : after.Where(p => p != null).Select(p => p.Clone()).ToList();
            return layout;
        }

        private RpmLayout UpToShift(RpmLayout baseLayout, Newtonsoft.Json.Linq.JObject presetTemplate)
        {
            switch (Kind)
            {
                case OverrideKind.Custom when Custom != null:
                    return Custom.Clone();
                case OverrideKind.Pattern when Style != null && baseLayout != null:
                    // Same shift point as the car's own lights, different look.
                    return RpmLightsMapper.FromStyle(Style, presetTemplate, baseLayout.ShiftRpm);
                case OverrideKind.Calibrated when ShiftByGear != null && ShiftByGear.Count > 0 && baseLayout != null:
                    return Calibrate(baseLayout, ShiftByGear);
                default:
                    return baseLayout?.Offset(OffsetRpm);
            }
        }

        public string Summary => UpToShiftSummary + (After != null && After.Count > 0 ? $"; past the shift point: {string.Join(", then ", After.Where(p => p != null).OrderBy(p => p.AboveShiftRpm).Select(p => p.Summary))}" : "");

        private string UpToShiftSummary
        {
            get
            {
                switch (Kind)
                {
                    case OverrideKind.Custom when Custom != null:
                        return $"Custom lights, shift at {Custom.ShiftRpm} rpm";
                    case OverrideKind.Pattern when Style != null:
                        return "Pattern: " + LedPatterns.Catalog.First(c => c.Kind == Style.Pattern).Title;
                    case OverrideKind.Calibrated when ShiftByGear != null && ShiftByGear.Count > 0:
                        return "Calibrated shift points: " + string.Join(", ", ShiftByGear.OrderBy(g => g.Key).Select(g => $"{g.Key}→ {g.Value}"));
                    default:
                        return OffsetRpm == 0 ? "Offset 0 rpm (no change)" : $"Offset {OffsetRpm:+0;-0} rpm";
                }
            }
        }

        public CarOverride Clone()
        {
            var c = (CarOverride)MemberwiseClone();
            c.Custom = Custom?.Clone();
            c.Style = Style?.Clone();
            c.ShiftByGear = ShiftByGear == null ? null : new Dictionary<string, int>(ShiftByGear);
            c.After = After?.Select(p => p?.Clone()).ToList();
            return c;
        }

        /// <summary>
        /// The car's own lights moved gear by gear so each gear's shift point (the flash, or the last light) lands on the
        /// measured one; the pattern's spacing stays the car's. Gears without a measurement take the nearest measured
        /// gear's move (the top gear the one below it; R and N first gear's); the default curve the middle one.
        /// </summary>
        public static RpmLayout Calibrate(RpmLayout baseLayout, Dictionary<string, int> shiftByGear)
        {
            var measured = shiftByGear.Where(kv => int.TryParse(kv.Key, out _)).ToDictionary(kv => int.Parse(kv.Key), kv => kv.Value);
            if (measured.Count == 0) return baseLayout.Clone();
            int Move(string gear)
            {
                int n = int.TryParse(gear, out var g) ? g : 1;
                int nearest = measured.Keys.OrderBy(k => Math.Abs(k - n)).ThenByDescending(k => k).First();
                return measured[nearest] - baseLayout.ForGear(gear).ShiftRpm;
            }
            var moves = measured.Keys.OrderBy(k => k).Select(k => Move(k.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToList();
            var result = baseLayout.Offset(moves[moves.Count / 2]);
            result.Gears = new Dictionary<string, GearCurve>();
            foreach (var gear in RpmLightsMapper.SimProGears)
            {
                var one = baseLayout.ForGear(gear).Offset(Move(gear));
                result.Gears[gear] = new GearCurve { Rpm = one.Rpm, FlashRpm = one.FlashRpm, GameCycles = one.GameCycles };
            }
            return result;
        }
    }
}
