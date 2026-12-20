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

    // Difficulty RISES: a greedy buyer finishes at ~31% of the time limit on level 1 and ~87% on level 10.
    // Each level also adds a different twist (modifier), and weather/obstacles ramp up with the level number.
    // Check with Aqua Rescue > Simulate Balance. If a level is off, change only its goalCoins.
    static readonly LevelSpec[] Specs =
    {
        //                 name               goal   time pads weather start  cost  income modifier                      3star 2star
        new LevelSpec("Dry Creek",       1150,   90f, 2, 0.25f,  50, 1.00f, 1.00f, LevelModifier.None,            0.55f, 0.28f),
        new LevelSpec("Mill Pond",       1200,   95f, 2, 0.30f,  90, 1.10f, 1.05f, LevelModifier.SlowStart,       0.52f, 0.26f),
        new LevelSpec("Shady Brook",     3400,  100f, 4, 0.35f,  60, 1.20f, 1.10f, LevelModifier.FewPads,         0.46f, 0.23f),
        new LevelSpec("Stone Weir",      3750,  100f, 3, 0.40f,  80, 1.30f, 1.20f, LevelModifier.ExpensiveWheels, 0.42f, 0.21f),
        new LevelSpec("Timber Dam",      8450,  105f, 4, 0.50f,  80, 1.45f, 1.30f, LevelModifier.LongDrought,     0.36f, 0.18f),
        new LevelSpec("Twin Rapids",    11800,  110f, 4, 0.55f, 100, 1.60f, 1.40f, LevelModifier.None,            0.30f, 0.15f),
        new LevelSpec("Miller's Gorge",  9100,  110f, 3, 0.60f, 100, 1.80f, 1.55f, LevelModifier.SlowStart,       0.25f, 0.13f),
        new LevelSpec("Sunbaked Valley",19650,  115f, 4, 0.70f, 110, 2.00f, 1.70f, LevelModifier.LongDrought,     0.20f, 0.10f),
        new LevelSpec("Iron Floodgate", 21650,  120f, 4, 0.75f, 120, 2.20f, 1.85f, LevelModifier.ExpensiveWheels, 0.16f, 0.08f),
        new LevelSpec("Aqua Rescue",    26350,  130f, 4, 0.85f, 130, 2.40f, 2.00f, LevelModifier.FewPads,         0.10f, 0.05f),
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
