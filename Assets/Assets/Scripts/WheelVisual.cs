using UnityEngine;

// Lives on each wheel evolution prefab (Wooden, Iron, Turbine). Drives rotation from EvolutionData.
public class WheelVisual : MonoBehaviour
{
    [Header("Rotation")]
    public Transform spinPivot; // defaults to this transform if left empty
    public Vector3 spinAxis = Vector3.back; // spins around local Z to match river flow
    public float fallbackSpinSpeed = 50f;
    public float speedGainPerLevel = 0.12f; // subtle extra speed per level within the same evolution

    EvolutionData data;
    WheelSlot parentSlot;
    int wheelLevel = 1;

    void Awake()
    {
        if (spinPivot == null) spinPivot = transform;
        parentSlot = GetComponentInParent<WheelSlot>();
    }

    public void Initialize(EvolutionData evolutionData, int level)
    {
        data = evolutionData;
        wheelLevel = Mathf.Max(1, level);
        parentSlot = GetComponentInParent<WheelSlot>();
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.Running) return;
        if (parentSlot != null && parentSlot.IsDisabledByObstacle) return;

        float baseSpeed = data != null ? data.spinSpeed : fallbackSpinSpeed;
        float speed = baseSpeed * (1f + speedGainPerLevel * (wheelLevel - 1));
        spinPivot.Rotate(spinAxis * (speed * Time.deltaTime), Space.Self);
    }
}
