using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;

namespace User.FXProRpmSync
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum AbsLightMode { Profile, Car, CarWithAmgSides }

    /// <summary>
    /// FX Pro in iRacing. The cockpit can distinguish individual wheels, but the live ABS signal is global.
    /// Use the same colours on both sides without guessing a corner. '.' blanks a lamp, '-' leaves it alone.
    /// </summary>
    internal sealed class CarAbsLights
    {
        internal readonly string Id, Name, Top, Side;
        private CarAbsLights(string id, string name, string top, string side)
        {
            Id = id; Name = name; Top = top; Side = side;
        }

        internal static readonly CarAbsLights Amg = new CarAbsLights("mercedesamgevogt3", "AMG GT3", ".MM..CCCC..MM..", null);
        internal static readonly CarAbsLights[] Cars =
        {
            Amg,
            new CarAbsLights("porsche992rgt3", "911 GT3 R (992)", null, "MMA"),
            new CarAbsLights("fordmustanggt3", "Mustang GT3", "--MM-------MM--", "--A"),
            new CarAbsLights("mclaren720sgt3", "720S GT3", null, "--G"),
            new CarAbsLights(TemerarioSides.CarId, "Temerario GT3", null, "Y.Y"),
        };

        internal AbsLightMode Mode(AlertRule rule)
        {
            var selected = rule.IRacingAbs;
            if (selected != null && selected.TryGetValue(Id, out var mode) &&
                (mode == AbsLightMode.Car || (this == Amg && mode == AbsLightMode.CarWithAmgSides)))
                return mode;
            return AbsLightMode.Profile;
        }

        internal void Select(AlertRule rule, AbsLightMode mode)
        {
            // Publish one complete snapshot to a renderer that may still have the old one.
            var changed = rule.IRacingAbs == null ? new Dictionary<string, AbsLightMode>()
                                                 : new Dictionary<string, AbsLightMode>(rule.IRacingAbs);
            if (mode == AbsLightMode.Profile) changed.Remove(Id);
            else changed[Id] = mode;
            rule.IRacingAbs = changed.Count == 0 ? null : changed;
        }

        internal static CarAbsLights For(DashValues v, AlertRule rule, out AbsLightMode mode)
        {
            mode = AbsLightMode.Profile;
            if (rule.IRacingAbs == null || v == null || !v.Running || v.InMenu || v.Preview || v.PitLimiter || !v.AbsActive ||
                !string.Equals(v.Game, "IRacing", StringComparison.OrdinalIgnoreCase)) return null;
            foreach (var car in Cars)
                if (string.Equals(v.CarId, car.Id, StringComparison.OrdinalIgnoreCase))
                {
                    mode = car.Mode(rule);
                    return mode == AbsLightMode.Profile ? null : car;
                }
            return null;
        }

        internal bool Replaces(LedGroup group, AbsLightMode mode)
        {
            if (group == LedGroup.Rev) return true;
            return (group == LedGroup.SideLeft || group == LedGroup.SideRight) &&
                   (this != Amg || mode != AbsLightMode.CarWithAmgSides);
        }

        internal static LedColor Colour(char code, byte bright)
        {
            switch (code)
            {
                case 'M': return new LedColor(255, 0, 255, bright);
                case 'C': return new LedColor(0, 255, 255, bright);
                case 'A': return new LedColor(255, 176, 0, bright);
                case 'Y': return new LedColor(255, 255, 0, bright);
                case 'G': return new LedColor(0, 255, 0, bright);
                default: return new LedColor(0, 0, 0, 1);
            }
        }

        internal static void Draw(string pattern, int[] leds, LedColor[] frame, bool[] taken, byte bright, bool reverse = false)
        {
            if (pattern == null || pattern.Length != leds.Length) return;
            for (int i = 0; i < pattern.Length; i++)
            {
                int led = leds[reverse ? leds.Length - 1 - i : i];
                if (taken[led] || pattern[i] == '-') continue;
                taken[led] = true;
                frame[led] = Colour(pattern[i], bright);
            }
        }
    }
}
