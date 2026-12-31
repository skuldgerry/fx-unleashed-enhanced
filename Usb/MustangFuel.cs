using GameReaderCommon;
using SimHub.Plugins;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace User.FXProRpmSync
{
    /// <summary>
    /// Optional reference for the iRacing Mustang dash. One read per car/track session,
    /// off the telemetry thread. Only the aggregate in litres is exposed to SimHub.
    /// No history means zero, so the dash can keep its own estimate.
    /// </summary>
    internal sealed class MustangFuel
    {
        internal const string Property = "MustangFuelLitresPerLap";
        private const string Car = "fordmustanggt3";
        private const string Raw = "DataCorePlugin.GameRawData.";
        private readonly Func<string, Task<double[]>> load;
        private Task<double[]> opening;
        private string track;
        private double previousTime, previousFuel, previousPct, startTime, startFuel, pending, duration, reference;
        private int previousLap = -1;
        private bool fullLap;
        private readonly Queue<double> litres = new Queue<double>();

        public MustangFuel(Func<string, Task<double[]>> loadHistory = null)
        {
            load = loadHistory ?? (key => Task.Run(() => Read(key)));
        }

        public double Reference => Volatile.Read(ref reference);

        internal static bool Requested(string[] binds) => binds != null && binds.Any(b => b != null &&
            b.IndexOf("FXProRpmSyncPlugin." + Property, StringComparison.OrdinalIgnoreCase) >= 0);

        private static double[] Read(string key)
        {
            try
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (string.IsNullOrEmpty(docs)) return null;
                string path = Path.Combine(docs, "iRacing", "fueldata.ini");
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (file.Length == 0 || file.Length > 2 * 1024 * 1024) return null;
                    using (var input = new StreamReader(file)) return Parse(input, key);
                }
            }
            catch (Exception) { return null; } // Missing, unreadable or still being written.
        }

        // fueldata.ini stores kg. Match the exact layout, including the configuration.
        // Track identifiers are only compared as strings and never form part of a path.
        internal static double[] Parse(TextReader input, string trackId)
        {
            if (string.IsNullOrWhiteSpace(trackId)) return null;
            string wanted = trackId.Trim().Replace(' ', '\\').Replace('/', '\\');
            bool selected = false;
            for (int i = 0; i < 20000; i++)
            {
                string line = input.ReadLine();
                if (line == null || line.Length > 4096) return null;
                int comment = line.IndexOf(';');
                line = (comment < 0 ? line : line.Substring(0, comment)).Trim();
                if (line.StartsWith("[", StringComparison.Ordinal))
                {
                    selected = string.Equals(line, "[" + Car + "]", StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                int equals = line.IndexOf('=');
                if (!selected || equals <= 0 ||
                    !string.Equals(line.Substring(0, equals).Trim(), wanted, StringComparison.OrdinalIgnoreCase)) continue;
                string[] fields = line.Substring(equals + 1).Split(',');
                if ((fields.Length != 6 && fields.Length != 11) ||
                    !int.TryParse(fields[0].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int cursor) ||
                    cursor >= fields.Length) return null;
                var values = new List<double>(fields.Length - 1);
                for (int j = 1; j < fields.Length; j++)
                {
                    if (!double.TryParse(fields[j], NumberStyles.Float, CultureInfo.InvariantCulture, out double kg)) return null;
                    if (kg == -1) continue;
                    if (!(kg >= 0.05 && kg <= 90) || values.Count != j - 1) return null;
                    values.Add(kg);
                }
                if (values.Count == 0 || (values.Count != cursor && values.Count != fields.Length - 1)) return null;
                return values.ToArray();
            }
            return null;
        }

        public void Clear()
        {
            track = null;
            opening = null;
            previousLap = -1;
            previousTime = pending = 0;
            fullLap = false;
            litres.Clear();
            Volatile.Write(ref reference, 0);
        }

        private void Add(double value)
        {
            if (litres.Count >= 10) litres.Dequeue();
            litres.Enqueue(value);
            Volatile.Write(ref reference, litres.Average());
        }

        internal static bool Applies(string game, string car) =>
            string.Equals(game, "IRacing", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(car, Car, StringComparison.OrdinalIgnoreCase);

        public void Update(GameData data, PluginManager pm)
        {
            try
            {
                var d = data.NewData;
                if (!data.GameRunning || d == null || !Applies(data.GameName, d.CarId) || string.IsNullOrWhiteSpace(d.TrackId))
                {
                    if (track != null) Clear();
                    return;
                }
                double Get(string key)
                {
                    object obj = pm.GetPropertyValue(Raw + key);
                    return obj == null ? double.NaN : Convert.ToDouble(obj, CultureInfo.InvariantCulture);
                }
                double T(string key) => Get("Telemetry." + key);
                Sample(d.TrackId, Get("SessionData.DriverInfo.DriverCarFuelKgPerLtr"), T("SessionTime"), T("FuelLevel"),
                    (int)T("Lap"), T("LapDistPct"), T("LapCurrentLapTime"), T("LapLastLapTime"),
                    T("IsOnTrack") == 1 && T("OnPitRoad") == 0);
            }
            catch (Exception) { Clear(); } // A telemetry provider may be disappearing during a car change.
        }

        internal void Sample(string id, double density, double now, double fuel, int lap, double pct,
            double timer, double last, bool driving)
        {
            if (string.IsNullOrWhiteSpace(id) || !(now >= 0 && now < 1e9))
            {
                if (track != null) Clear();
                return;
            }
            if (id != track || now + 1 < previousTime)
            {
                Clear();
                track = id;
                opening = load(id);
            }
            if (opening != null && opening.IsCompleted && density >= 0.5 && density <= 1.1)
            {
                var kg = opening.Status == TaskStatus.RanToCompletion ? opening.Result : null;
                opening = null;
                if (kg != null && kg.All(x => x > 0 && x / density <= 110))
                    foreach (double value in kg) Add(value / density);
            }
            bool valid = driving && fuel >= 0 && fuel <= 110.1 && lap >= 0 && pct >= 0 && pct <= 1;
            bool continuous = valid && previousLap >= 0 && now >= previousTime && now - previousTime < 2 &&
                              fuel <= previousFuel + 0.02 && previousFuel - fuel < 0.7;
            bool crossed = continuous && lap == previousLap + 1 && previousPct > 0.9 && pct < 0.1;
            if (crossed)
            {
                duration = now - startTime;
                pending = fullLap && duration > 10 && duration < 3600 ? startFuel - fuel : 0;
                startTime = now;
                startFuel = fuel;
                fullLap = true;
            }
            else if (!continuous || lap != previousLap || Math.Abs(pct - previousPct) > 0.25)
            {
                pending = 0;
                fullLap = false;
            }
            // The lap counter crosses the line before the lap time is published.
            if (pending > 0)
            {
                if (now - startTime > 3) pending = 0;
                else if (timer >= 0 && timer < 3 && last > 10 && Math.Abs(last - duration) < 1)
                {
                    if (litres.Count > 0 && pending > 0.5 * Reference && pending < 1.5 * Reference) Add(pending);
                    pending = 0;
                }
            }
            previousTime = now;
            previousLap = valid ? lap : -1;
            previousFuel = fuel;
            previousPct = pct;
        }
    }
}
