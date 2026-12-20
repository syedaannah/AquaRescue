using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Spawns level-appropriate ObstacleData prefabs based on level difficulty and drives the warning banner.
public class ObstacleSpawner : MonoBehaviour
{
    public static ObstacleSpawner Instance { get; private set; }

    [Header("Available Obstacles")]
    public ObstacleData[] obstacles;

    [Header("Difficulty Scaling")]
    [Min(1f)] public float initialGraceSeconds = 12f;      // calm start before the first obstacle rolls
    [Range(0.02f, 0.2f)] public float speedUpPerLevel = 0.05f; // each level spawns slightly faster
    [Range(0.3f, 1f)] public float minIntervalMultiplier = 0.55f;
    [Min(1)] public int maxSimultaneousObstacles = 2;

    [Header("Warning Banner UI")]
    public GameObject warningBannerRoot;
    public Image warningAccentBg;
    public Image warningIcon;
    public TextMeshProUGUI warningText;

    readonly Dictionary<ObstacleData, float> timers = new Dictionary<ObstacleData, float>();
    readonly List<Obstacle> activeObstacles = new List<Obstacle>();
    float graceTimer;

    void Awake()
    {
        Instance = this;
        HideWarning();
    }

    public void ResetForLevel()
    {
        // Copy list because ForceClear notifies NotifyCleared and mutates activeObstacles.
        var copy = new List<Obstacle>(activeObstacles);
        foreach (var obs in copy)
            if (obs != null) obs.ForceClear();

        activeObstacles.Clear();
        timers.Clear();
        graceTimer = initialGraceSeconds;
        HideWarning();
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.Running) return;
        if (obstacles == null || obstacles.Length == 0) return;

        if (graceTimer > 0f)
        {
            graceTimer -= Time.deltaTime;
            return;
        }

        if (activeObstacles.Count >= maxSimultaneousObstacles) return;

        int levelNumber = LevelManager.Instance != null ? LevelManager.Instance.CurrentIndex + 1 : 1;
        float intervalMult = Mathf.Max(minIntervalMultiplier, 1f - speedUpPerLevel * (levelNumber - 1));

        foreach (var data in obstacles)
        {
            if (data == null || data.obstaclePrefab == null) continue;
            if (levelNumber < data.minLevel) continue;

            if (!timers.ContainsKey(data)) timers[data] = data.spawnInterval * intervalMult;
            timers[data] -= Time.deltaTime;

            if (timers[data] <= 0f)
            {
                timers[data] = data.spawnInterval * intervalMult;
                Spawn(data);
                if (activeObstacles.Count >= maxSimultaneousObstacles) break;
            }
        }
    }

    public void Spawn(ObstacleData data)
    {
        if (data == null || data.obstaclePrefab == null) return;

        // Avoid stacking two identical Drought obstacles at the same time.
        foreach (var active in activeObstacles)
            if (active != null && active.Data == data && data.obstaclePrefab.GetComponent<DroughtObstacle>() != null)
                return;

        // Pull DebrisObstacle from PoolManager when available to avoid Instantiate/Destroy churn.
        Obstacle obs;
        if (PoolManager.Instance != null && PoolManager.Instance.CanPoolDebris(data.obstaclePrefab))
        {
            obs = PoolManager.Instance.GetDebris();
        }
        else
        {
            var go = Instantiate(data.obstaclePrefab);
            obs = go.GetComponent<Obstacle>();
            if (obs == null)
            {
                Debug.LogError("ObstacleSpawner: Prefab '" + data.obstaclePrefab.name + "' is missing an Obstacle subclass.");
                Destroy(go);
                return;
            }
        }

        activeObstacles.Add(obs);
        obs.Init(data, this);
        RefreshWarningBanner();
    }

    public void NotifyCleared(Obstacle obs)
    {
        activeObstacles.Remove(obs);
        RefreshWarningBanner();
    }

    void RefreshWarningBanner()
    {
        // Show the most recently spawned active obstacle so warnings stay readable and uncluttered.
        Obstacle latest = null;
        for (int i = activeObstacles.Count - 1; i >= 0; i--)
        {
            if (activeObstacles[i] != null && activeObstacles[i].IsActive)
            {
                latest = activeObstacles[i];
                break;
            }
        }

        if (latest == null || latest.Data == null)
        {
            HideWarning();
            return;
        }

        if (warningBannerRoot != null) warningBannerRoot.SetActive(true);
        if (warningText != null) warningText.text = latest.Data.warningMessage;
        if (warningAccentBg != null) warningAccentBg.color = latest.Data.warningColor;
        if (warningIcon != null) warningIcon.color = Color.white;
    }

    void HideWarning()
    {
        if (warningBannerRoot != null) warningBannerRoot.SetActive(false);
    }

    // Viva demo helper: right-click ObstacleSpawner header in Play Mode to trigger the next obstacle immediately.
    [ContextMenu("Test Spawn First Obstacle")]
    void TestSpawnFirst()
    {
        if (obstacles != null && obstacles.Length > 0) Spawn(obstacles[0]);
    }
}
