using UnityEngine;

// Defines one river hazard/obstacle type spawned by ObstacleSpawner.
[CreateAssetMenu(menuName = "Aqua Rescue/Obstacle Data")]
public class ObstacleData : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "Obstacle";
    public GameObject obstaclePrefab; // prefab with a subclass of Obstacle attached

    [Header("Spawning & Timing")]
    [Min(1f)] public float spawnInterval = 22f; // base seconds between spawns (scaled faster on later levels)
    [Min(0f)] public float duration = 8f;       // 0 = stays until player clicks it away
    [Min(1)] public int minLevel = 1;           // earliest level number where this obstacle can appear

    [Header("Warning Banner")]
    public string warningMessage = "OBSTACLE!";
    public Color warningColor = new Color(0.97f, 0.42f, 0.22f, 1f);

    [Header("Optional Gameplay Value")]
    [Min(0f)] public float coinDrainPerSecond = 8f; // used by LeakObstacle (ignored by others)
    [Min(0f)] public float floatSpeed = 2.6f;       // used by DebrisObstacle (ignored by others)
}
