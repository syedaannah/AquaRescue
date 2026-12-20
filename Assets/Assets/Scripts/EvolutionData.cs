using UnityEngine;

// Defines one visual & gameplay evolution tier for a water wheel (e.g., Wooden -> Iron -> Turbine).
[CreateAssetMenu(menuName = "Aqua Rescue/Evolution Data")]
public class EvolutionData : ScriptableObject
{
    [Header("Identity")]
    public string evolutionName = "Wooden Wheel";

    [Header("Visual Prefab")]
    public GameObject wheelPrefab; // prefab with WheelVisual attached

    [Header("Unlock & Stats")]
    [Min(1)] public int unlockWheelLevel = 1;       // wheel level that unlocks this evolution
    [Min(0.1f)] public float incomeMultiplier = 1f; // multiplies base income of the slot at this tier
    [Min(0f)] public float spinSpeed = 50f;         // degrees per second driven from data (used by WheelVisual)

    [Header("Evolution Feedback")]
    public Color burstColor = new Color(1f, 0.85f, 0.2f, 1f);
}
