using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using User.FXProRpmSync;
using static FeatureTests;

static class MustangFuelTests
{
    static bool Near(double a, double b) => Math.Abs(a - b) < 0.00001;

    public static void Run()
    {
        const string pre = "[other]\ntrack\\layout=1,1,-1,-1,-1,-1\n[fordmustanggt3]\ntrack=1,5,-1,-1,-1,-1\ntrack\\layout=";
        const string row = "2,10.56,10.97,-1,-1,-1,-1,-1,-1,-1,-1 ;  ";
        double[] Read(string payload) => MustangFuel.Parse(new StringReader(pre + payload), "Track Layout");
        double[] kg = Read(row);
        Check("Mustang fuel: explicit opt in", MustangFuel.Requested(new[]{"js:return $prop('FXProRpmSyncPlugin.MustangFuelLitresPerLap');"}) &&
            !MustangFuel.Requested(new[]{"fuel","fuelRemainingLaps"}) && !MustangFuel.Requested(null));
        Check("Mustang fuel: only iRacing Ford", MustangFuel.Applies("iRacing","fordmustanggt3") &&
            !MustangFuel.Applies("Other","fordmustanggt3") && !MustangFuel.Applies("IRacing","other"));
        Check("Mustang fuel: exact car and layout, kg samples", kg != null && kg.SequenceEqual(new[]{10.56,10.97}));
        Check("Mustang fuel: shorter history", Read("1,2.4,-1,-1,-1,-1").SequenceEqual(new[]{2.4}));
        Check("Mustang fuel: no borrowing a different layout", MustangFuel.Parse(new StringReader(pre + row), "track layout2") == null);
        Check("Mustang fuel: no malformed history", new[] {"", "0,-1,-1,-1,-1,-1", "3,2,1,-1,-1,-1",
            "1,NaN,-1,-1,-1,-1","1,0,-1,-1,-1,-1","1,Infinity,-1,-1,-1,-1","1,5,-1","1,400,-1,-1,-1,-1",
            "1,-1,2,-1,-1,-1","1,2.1,-1,-1,err,-1", "0,1.0,2.3,-1,-1,-1"}.All(x => Read(x) == null));
        int reads = 0;
        var late = new TaskCompletionSource<double[]>();
        var model = new MustangFuel(key => { reads++; return key == "wait" ? late.Task : Task.FromResult(key == "track" ? kg : null); });
        double r = (10.56 + 10.97) / 1.5;
        void Observe(string key, double time, double d = 0.75) => model.Sample(key, d, time, 55, 0, 0.95, 0, 0, true);
        Observe("wait", 4);
        Check("Mustang fuel: no blocking on file", model.Reference == 0);
        Observe("track", 5);
        late.SetResult(new[]{2.0});
        Observe("track", 6);
        Check("Mustang fuel: late read cannot cross tracks", reads == 2 && Near(model.Reference, r));
        for (int i = 0; i < 10; i++) Observe("track", 6 + i / 10.0);
        Check("Mustang fuel: one read per track", reads == 2);
        Observe("track", 1);
        Check("Mustang fuel: new session on same layout", reads == 3 && Near(model.Reference, r));
        Observe("unknown", 8);
        Check("Mustang fuel: missing file falls back", model.Reference == 0);
        Observe("track", 10, double.NaN);
        Check("Mustang fuel: no guess for unknown density", model.Reference == 0);
        Observe("track", 11);
        Check("Mustang fuel: delayed density", Near(model.Reference, r));
        void Replay(string action)
        {
            model.Clear();
            if (action != "partial") Observe("track", 9);
            for (int i = 0; i <= 120; i++)
            {
                double fuel = 55 - 14.54 * i / 120;
                if (action == "refuel" && i >= 45) fuel += 1;
                if (action == "cut" && i >= 14 && i < 30) continue;
                model.Sample("track", .75, 10 + i, fuel, i == 120 ? 2 : 1, i / 120.0 % 1, i, 0, i != 70 || action != "pit");
            }
            Check("Mustang fuel: hold until publication " + action, Near(model.Reference, r));
            model.Sample("track",.75,130.6,40.44,2,.001,.6,action == "invalid" ? 0 : 120,true);
            model.Sample("track",.75,130.9,40.43,2,.002,.9,action == "invalid" ? 0 : 120,true);
        }
        Replay("clean");
        Check("Mustang fuel: count a timed lap once", Near(model.Reference, (2 * r + 14.54) / 3));
        foreach (var a in new[]{"refuel","cut","pit","partial","invalid"})
        {
            Replay(a);
            Check("Mustang fuel: no history change for " + a, Near(model.Reference, r));
        }
        model.Clear();
        Check("Mustang fuel: clear when disabled", model.Reference == 0);
    }
}
