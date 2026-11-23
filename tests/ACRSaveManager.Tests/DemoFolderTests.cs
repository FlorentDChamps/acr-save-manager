using System.Globalization;
using System.IO;
using System.Text.Json;
using ACRSaveManager.Services;
using ACRSaveManager.Tests.Fixtures;

namespace ACRSaveManager.Tests;

/// <summary>
/// Writes the folder the README screenshots are taken in: the two saves, a
/// library of rallies and the app's settings, all made up (fictional
/// pseudonyms; stage, car and calendar names are the game's own, from the
/// catalog). Point ACRSM_DEMO at an empty folder, or at one this test wrote
/// before, or it is reported as skipped. tools/shoot-window.ps1 tells the
/// rest of the way.
/// </summary>
public class DemoFolderTests
{
    private const string Marker = ".acrsm-demo";

    private static readonly string? Dir =
        Environment.GetEnvironmentVariable("ACRSM_DEMO") is { Length: > 0 } d ? Path.GetFullPath(d) : null;

    private sealed class DemoFactAttribute : FactAttribute
    {
        public DemoFactAttribute()
        {
            if (Dir is null) Skip = "ACRSM_DEMO is not set to the folder to write the demo in.";
        }
    }

    private static readonly GameCatalog Catalog = GameCatalog.Default;
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    [DemoFact]
    public void Writes_the_demo_folder()
    {
        string dir = Dir!;
        // Never over a folder of anything else, the game's own SaveGames above all.
        if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any()
            && !File.Exists(Path.Combine(dir, Marker)))
        {
            Assert.Fail($"{dir} is neither empty nor a demo folder written before: pick an empty one.");
        }
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, Marker), "Made-up saves for the README screenshots.\n");

        string saves = Path.Combine(dir, "SaveGames");
        Directory.CreateDirectory(saves);
        string setupPath = Path.Combine(saves, "CarSetupsDataSaveSlot.sav");
        string playerPath = Path.Combine(saves, "PlayerDataSaveSlot.sav");
        File.WriteAllBytes(setupPath, SaveBuilder.CarSetups(Setups()));

        var rallies = Rallies();
        foreach (var rally in rallies)
        {
            Assert.Empty(rally.Problems(Catalog));
            RallyLibrary.Save(Path.Combine(dir, "rallies"), rally, Catalog);
        }
        File.WriteAllBytes(playerPath, PlayerSave(rallies));

        // The app's settings, next to its exe: light theme, the window at the
        // size of the Setup tab screenshot, the two demo saves open.
        File.WriteAllText(Path.Combine(dir, "ACRSaveManager.config"), JsonSerializer.Serialize(new
        {
            Dark = false,
            HasTheme = true,
            DismissedUpdateVersion = "",
            WinLeft = 80.0,
            WinTop = 60.0,
            WinWidth = 960.0,
            WinHeight = 750.0,
            WinMaximized = false,
            SetupPath = setupPath,
            SavePath = playerPath,
            BackupOnImport = true,
            BackupsKept = 10,
        }, Indented));

        // What the app will show: every setup, both weekends, the library.
        Assert.Equal(8, CarSetupsParser.ParseSetups(File.ReadAllBytes(setupPath)).Count);
        byte[] player = File.ReadAllBytes(playerPath);
        var list = EventList.Find(player);
        Assert.Equal("MontecarloWeekendMedium",
            RallyWeekend.Find(player, list.Events.First(e => e.Name == "DefaultRally").Start)!.Calendar);
        Assert.Equal("SwedenWeekendShort",
            RallyWeekend.Find(player, list.Events.First(e => e.Name == "DefaultOnlineRally").Start)!.Calendar);
        Assert.Equal(rallies.Length, RallyLibrary.List(Path.Combine(dir, "rallies"), Catalog).Count(e => e.Rally is not null));
    }

    // ── Setups ────────────────────────────────────────────────────────────────

    private static long At(int month, int day, int hour, int minute) =>
        new DateTime(2026, month, day, hour, minute, 0).Ticks;

    private static Setup[] Setups()
    {
        const string Build = "0.7.0.109370", OldBuild = "0.6.0.100866";
        return
        [
            // three of one car, for the comparison
            new("Sisteron dry", "SkodaFabiaRSRally2", "PaceNoteFan", "MonteCarloS2Sisteron", "Tarmac",
                At(11, 14, 20, 14), Build, Pairs: Fabia()),
            new("Sisteron wet", "SkodaFabiaRSRally2", "PaceNoteFan", "MonteCarloS2Sisteron", "Tarmac",
                At(11, 15, 21, 37), Build, Pairs: Fabia(wet: true)),
            new("Vargåsen ice", "SkodaFabiaRSRally2", "Hairpin_Hero", "SwedenS1Vargasen", "Snow",
                At(11, 19, 18, 2), Build, Pairs: Fabia(ice: true)),
            new("Gravel base", "HyundaiI20NRally2", "PaceNoteFan", "WalesS3HafrenNorth", "Gravel",
                At(9, 21, 20, 14), OldBuild, Pairs: Basic(45000, 42000, 30)),
            new("Soft rear", "HyundaiI20NRally2", "", "WalesS3HafrenNorth", "Gravel",
                At(9, 22, 22, 10), OldBuild, Pairs: Basic(45000, 36000, 29)),
            new("Long gearing", "LanciaRally037Evo2", "Hairpin_Hero", "GreeceS3Elatia", "Gravel",
                At(11, 8, 19, 5), Build, Pairs: Basic(38000, 35000, 28)),
            new("Saverne sprint", "AlpineA110", "Hairpin_Hero", "Saverne", "Tarmac",
                At(11, 21, 11, 33), Build, Pairs: Basic(30000, 26000, 31)),
            new("Loutraki hot", "Peugeot208Rally4", "PaceNoteFan", "GreeceS4Loutraki", "Gravel",
                At(11, 23, 16, 48), Build, Pairs: Basic(34000, 30000, 27)),
        ];
    }

    private static string N(double v) => v.ToString("F6", CultureInfo.InvariantCulture);

    private static readonly string[] Wheels = ["FrontLeft", "FrontRight", "RearLeft", "RearRight"];

    private static bool IsFront(string wheel) => wheel.StartsWith("Front", StringComparison.Ordinal);

    /// <summary>The 65 parameters the game keeps for a Fabia, with made-up values.</summary>
    private static (string, string)[] Fabia(bool wet = false, bool ice = false)
    {
        string disc = "(Discs:Skoda_355mm_Fabia_RS_Evo_355x32_Baffled_5x120_SkodaDisc01)";
        string caliper = "(Calipers:Alcon_2349_H_4x38.1/41.3_AlconCaliper02)";
        string pads = wet ? "(Pads:Type20_Soft)" : "(Pads:Type20_Medium)";
        var p = new List<(string, string)> { ("Gearbox.GearboxMain.GearsSet", ice ? "(GearsSets:SkodaFabiaRSRally2Set1)" : "(GearsSets:SkodaFabiaRSRally2Set0)") };
        foreach (string w in Wheels)
            p.AddRange([($"Brakes.{w}.Disc", disc), ($"Brakes.{w}.Caliper", caliper), ($"Brakes.{w}.PadCompound", pads)]);
        p.AddRange(
        [
            ("Brakes.BrakesMain.FrontBias", N(ice ? 0.56 : wet ? 0.55 : 0.53)),
            ("Brakes.BrakesMain.MasterCylinderFront", "(MasterCylinders:19.05)"),
            ("Brakes.BrakesMain.MasterCylinderRear", "(MasterCylinders:20.64)"),
            ("Brakes.BrakesMain.HandbrakeForce", N(1)),
            ("Differentials.Front.LSDRamps", "(LSDRampAngles:44_85)"),
            ("Differentials.Front.LSDPreload", N(ice ? 60 : 85)),
            ("Differentials.Front.LSDFrictionPlates", "6"),
            ("Differentials.Rear.LSDRamps", ice ? "(LSDRampAngles:30_60)" : "(LSDRampAngles:44_85)"),
            ("Differentials.Rear.LSDPreload", N(ice ? 80 : 115)),
            ("Differentials.Rear.LSDFrictionPlates", "6"),
        ]);
        foreach (string w in Wheels)
        {
            bool front = IsFront(w);
            double spring = ice ? (front ? 42000 : 40000) : wet ? (front ? 50000 : 46000) : (front ? 55000 : 50000);
            p.AddRange([($"Suspensions.{w}.AdjusterRing", N(front ? 0.063 : 0.056)), ($"Suspensions.{w}.SpringStiffness", N(spring))]);
        }
        p.AddRange([("Axles.Front.ARBStiffness", N(wet || ice ? 9750 : 11750)), ("Axles.Rear.ARBStiffness", N(ice ? 12750 : 16750))]);
        foreach (string w in Wheels)
        {
            bool front = IsFront(w);
            double pressure = (front ? 26 : 27) - (wet ? 1 : 0) - (ice ? 2 : 0);
            double camber = ice ? (front ? -1.0 : -0.8) : (front ? -1.7 : -1.3);
            p.AddRange([($"Wheels.{w}.TyrePressure", N(pressure)), ($"Wheels.{w}.Camber", N(camber)),
                        ($"Wheels.{w}.Toe", N(front ? 0 : ice ? 0.0003 : 0))]);
        }
        p.AddRange([("Wheels.Steering.FFBPlayerMultiplier", N(1)), ("Other.Lights.AdditionalLights", wet ? "1" : "0"),
                    ("Other.Electronic.ABS", "0"), ("Other.Electronic.TCS", "0")]);
        foreach (string w in Wheels)
        {
            double soft = (wet ? 0.85 : 1) * (ice ? 0.8 : 1), rear = IsFront(w) ? 0 : 500;
            p.AddRange([($"Dampers.{w}.SlowBump", N((4250 + rear) * soft)), ($"Dampers.{w}.SlowRebound", N((5500 + rear / 2) * soft)),
                        ($"Dampers.{w}.FastBump", N((3750 + rear) * soft)), ($"Dampers.{w}.FastRebound", N((5000 + rear / 2) * soft))]);
        }
        return [.. p];
    }

    /// <summary>Springs, anti-roll bars, pressures and bias: enough for a setup the list only names.</summary>
    private static (string, string)[] Basic(double frontSpring, double rearSpring, double pressure)
    {
        var p = new List<(string, string)> { ("Brakes.BrakesMain.FrontBias", N(0.58)) };
        foreach (string w in Wheels)
            p.Add(($"Suspensions.{w}.SpringStiffness", N(IsFront(w) ? frontSpring : rearSpring)));
        p.AddRange([("Axles.Front.ARBStiffness", N(12000)), ("Axles.Rear.ARBStiffness", N(9000))]);
        foreach (string w in Wheels)
            p.AddRange([($"Wheels.{w}.TyrePressure", N(pressure)), ($"Wheels.{w}.Camber", N(IsFront(w) ? -2 : -1))]);
        return [.. p];
    }

    // ── Rallies ───────────────────────────────────────────────────────────────

    /// <summary>The library: the first two also go into the save's offline and online weekends, the third into Single Stage.</summary>
    private static Rally[] Rallies() =>
    [
        Make("Monte Carlo winter", "MontecarloWeekendMedium", 11, [(0, 0, 0), (1, 0, 0), (8, 0, 0.3f), (2, 0, 0), (5, 0.4f, 0), (0, 0.1f, 0)]),
        Make("Sweden sprint", "SwedenWeekendShort", 12, [(9, 0, 0.8f), (8, 0, 0.7f), (10, 0, 0.9f)]),
        Make("Wales in the rain", "WalesWeekendMedium", 13, [(6, 0.7f, 0), (5, 0.6f, 0), (3, 0.5f, 0), (6, 0.8f, 0), (7, 0.9f, 0), (2, 0.5f, 0)]),
        Make("Greece endurance", "GreeceWeekendLong", 14, [(0, 0, 0)]),
        Make("Alsace tarmac", "AlsaceWeekendMedium", 15, [(1, 0, 0), (0, 0, 0), (2, 0.2f, 0)]),
    ];

    /// <summary>
    /// One of the game's calendars as a new rally of the app, each stage given
    /// the next weather, wetness and snow of <paramref name="weathers"/> (the
    /// last one repeats).
    /// </summary>
    private static Rally Make(string name, string calendarId, int seed, (byte Weather, float Wetness, float Snow)[] weathers)
    {
        var random = new Random(seed);
        var rally = Rally.New(name, Catalog, random);
        var calendar = Catalog.CalendarInfoOf(calendarId) ?? throw new InvalidOperationException($"No calendar {calendarId}.");
        var weekend = RallyWeekendEdit.FromCalendar(rally.Weekend, calendar, random);
        var stages = weekend.Stages.Select((s, i) =>
        {
            var (weather, wetness, snow) = weathers[Math.Min(i, weathers.Length - 1)];
            return s with { Weather = s.Weather with { Weather = weather, TargetWeather = weather, Wetness = wetness, Snow = snow } };
        }).ToList();
        return rally with { Weekend = weekend with { Stages = stages } };
    }

    /// <summary>A player save with the first two rallies in its weekends, the third in Single Stage, and a Fabia.</summary>
    private static byte[] PlayerSave(Rally[] rallies)
    {
        byte[] save = SaveBuilder.PlayerData(playerName: "PaceNoteFan", online: true, onlineRally: true,
                                             stage: rallies[2].Weekend.Stages[0].Stage);
        save = RallyWeekendEdit.Replace(save, rallies[0], ["DefaultRally"], Catalog).Data;
        save = RallyWeekendEdit.Replace(save, rallies[1], ["DefaultOnlineRally"], Catalog).Data;
        save = SingleStageEdit.Replace(save, rallies[2], Catalog).Data;
        return CarSelection.Replace(save, "SkodaFabiaRSRally2").Data;
    }
}
