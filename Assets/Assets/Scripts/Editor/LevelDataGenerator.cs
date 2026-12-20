using System.IO;
using UnityEditor;
using UnityEngine;

// Editor tool: generates 10 rising-difficulty LevelData assets inside Assets/Config/Levels.
// Uses an Editor script so Unity assigns real .meta script GUIDs to every .asset file.
public static class LevelDataGenerator
{
    const string ConfigFolder = "Assets/Config";
    const string LevelsFolder = "Assets/Config/Levels";

    struct LevelSpec
    {
        public string Name;
        public double GoalCoins;
        public float TimeLimit;
        public int SlotCount;
        public float WeatherChance;
        public double StartingCoins;
        public float WheelCostMultiplier;
        public float IncomeMultiplier;
        public LevelModifier Modifier;
        public float ThreeStarFraction;
        public float TwoStarFraction;

        public LevelSpec(string name, double goalCoins, float timeLimit, int slotCount,
                         float weatherChance, double startingCoins, float wheelCostMultiplier,
                         float incomeMultiplier, LevelModifier modifier, float threeStar, float twoStar)
        {
            Name = name;
            GoalCoins = goalCoins;
            TimeLimit = timeLimit;
            SlotCount = slotCount;
            WeatherChance = weatherChance;
            StartingCoins = startingCoins;
            WheelCostMultiplier = wheelCostMultiplier;
            IncomeMultiplier = incomeMultiplier;
            Modifier = modifier;
            ThreeStarFraction = threeStar;
            TwoStarFraction = twoStar;
        }
    }

    // Tuned via BalanceSimulator: greedy buyer finishes in ~55-62% (normal player ~60-75%).
    static readonly LevelSpec[] Specs =
    {
        new LevelSpec("Dry Creek",       2000,  80f, 2, 0.20f,  50, 1.00f, 1.00f, LevelModifier.None,            0.35f, 0.18f),
        new LevelSpec("Mill Pond",       1850,  85f, 2, 0.25f,  75, 1.15f, 1.10f, LevelModifier.SlowStart,       0.35f, 0.18f),
        new LevelSpec("Shady Brook",     2600,  85f, 3, 0.30f,  70, 1.25f, 1.20f, LevelModifier.FewPads,         0.35f, 0.18f),
        new LevelSpec("Stone Weir",      3300,  90f, 3, 0.35f, 100, 1.35f, 1.30f, LevelModifier.ExpensiveWheels, 0.38f, 0.20f),
        new LevelSpec("Timber Dam",      5000,  90f, 4, 0.60f,  95, 1.50f, 1.45f, LevelModifier.LongDrought,     0.38f, 0.20f),
        new LevelSpec("Twin Rapids",     6100,  90f, 4, 0.45f, 110, 1.70f, 1.65f, LevelModifier.None,            0.40f, 0.20f),
        new LevelSpec("Miller's Gorge",  5800,  95f, 4, 0.55f, 130, 1.85f, 1.80f, LevelModifier.SlowStart,       0.40f, 0.20f),
        new LevelSpec("Sunbaked Valley", 7200,  95f, 4, 0.80f, 140, 2.00f, 2.00f, LevelModifier.LongDrought,     0.40f, 0.22f),
        new LevelSpec("Iron Floodgate",  8800, 100f, 4, 0.65f, 175, 2.15f, 2.25f, LevelModifier.ExpensiveWheels, 0.40f, 0.22f),
        new LevelSpec("Aqua Rescue",     9400, 100f, 4, 0.75f, 180, 2.40f, 2.55f, LevelModifier.FewPads,         0.40f, 0.22f),
    };

    [MenuItem("Aqua Rescue/Generate 10 Levels")]
    public static void Generate()
    {
        EnsureFolder("Assets", "Config");
        EnsureFolder(ConfigFolder, "Levels");

        // Confirm before overwriting any existing LevelData assets so manual Inspector tuning is safe.
        bool anyExists = false;
        for (int i = 0; i < Specs.Length; i++)
        {
            if (AssetDatabase.LoadAssetAtPath<LevelData>(AssetPath(i)) != null)
            {
                anyExists = true;
                break;
            }
        }
        if (anyExists && !EditorUtility.DisplayDialog(
                "Overwrite Level Assets?",
                "Some LevelData assets already exist in Assets/Config/Levels. Overwrite them with defaults?",
                "Overwrite", "Cancel"))
        {
            return;
        }

        for (int i = 0; i < Specs.Length; i++)
        {
            LevelSpec s = Specs[i];
            string path = AssetPath(i);

            LevelData asset = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<LevelData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.levelName = s.Name;
            asset.levelModifier = s.Modifier;
            asset.modifierDescription = "";
            asset.goalCoins = s.GoalCoins;
            asset.timeLimit = s.TimeLimit;
            asset.slotCount = s.SlotCount;
            asset.weatherChance = s.WeatherChance;
            asset.threeStarTimeFraction = s.ThreeStarFraction;
            asset.twoStarTimeFraction = s.TwoStarFraction;
            asset.startingCoins = s.StartingCoins;
            asset.wheelCostMultiplier = s.WheelCostMultiplier;
            asset.incomeMultiplier = s.IncomeMultiplier;
            EditorUtility.SetDirty(asset);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Generated " + Specs.Length + " LevelData assets in " + LevelsFolder);
    }

    static string AssetPath(int index)
    {
        return LevelsFolder + "/Level_" + (index + 1).ToString("00") + ".asset";
    }

    static void EnsureFolder(string parent, string folderName)
    {
        string full = Path.Combine(parent, folderName).Replace("\\", "/");
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, folderName);
    }
}
