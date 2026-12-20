using UnityEngine;

// One spot on the river. Level 0 = empty. Shows a price label and spins its wheel.
public class WheelSlot : MonoBehaviour
{
    public GameConfig config;
    public Transform wheelPivot;
    public TextMesh label;
    public Renderer[] wheelRenderers;
    public Color[] levelColors;
    public float spinPerLevel = 45f;
    public float scaleBase = 0.7f;
    public float scalePerLevel = 0.12f;

    [Header("Wheel Evolutions (optional, sorted by unlockWheelLevel)")]
    public EvolutionData[] evolutions;

    public int Level { get; private set; }
    public int SlotIndex { get; set; } // assigned by EconomyManager so each pad has its own price tier
    public bool IsDisabledByObstacle { get; private set; }
    public EvolutionData CurrentEvolution { get; private set; }
    public float EvolutionIncomeMultiplier => CurrentEvolution != null ? CurrentEvolution.incomeMultiplier : 1f;

    string obstacleDisabledTag;

    GameObject spawnedVisual;
    WheelVisual spawnedWheelVisual;
    Camera cam;

    void Start()
    {
        cam = Camera.main;
        EconomyManager.Instance.Changed += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (EconomyManager.Instance != null) EconomyManager.Instance.Changed -= Refresh;
    }

    void Update()
    {
        // When an evolution prefab with WheelVisual is active, it handles its own data-driven spin speed.
        if (spawnedWheelVisual != null) return;
        if (Level > 0 && !IsDisabledByObstacle && GameManager.Instance.Running)
            wheelPivot.Rotate(0f, 0f, -spinPerLevel * Level * Time.deltaTime);
    }

    void LateUpdate()
    {
        if (cam != null) label.transform.rotation = cam.transform.rotation;
    }

    public void SetLevel(int newLevel)
    {
        int prevLevel = Level;
        EvolutionData prevEvo = CurrentEvolution;

        Level = Mathf.Clamp(newLevel, 0, config.maxLevel);
        wheelPivot.gameObject.SetActive(Level > 0);

        if (Level <= 0)
        {
            ClearSpawnedVisual();
            CurrentEvolution = null;
        }
        else
        {
            wheelPivot.localScale = Vector3.one * (scaleBase + scalePerLevel * Level);
            EvolutionData nextEvo = GetEvolutionForLevel(Level);

            if (nextEvo != null && nextEvo.wheelPrefab != null)
            {
                // Swap prefab only when the evolution tier changes so upgrading within a tier avoids needless destroys.
                bool tierChanged = nextEvo != prevEvo || spawnedVisual == null;
                if (tierChanged)
                    SwapEvolutionPrefab(nextEvo);
                else if (spawnedWheelVisual != null)
                    spawnedWheelVisual.Initialize(nextEvo, Level);

                CurrentEvolution = nextEvo;

                // Trigger evolution burst only on an upward transition during gameplay (never on initial reset).
                if (prevLevel > 0 && Level > prevLevel && nextEvo != prevEvo && Feedback.Instance != null)
                    Feedback.Instance.EvolutionBurst(transform.position, nextEvo.evolutionName, nextEvo.burstColor);
            }
            else
            {
                ClearSpawnedVisual();
                CurrentEvolution = null;
                SetLegacyWheelVisible(true);
                Color c = levelColors[Mathf.Min(Level - 1, levelColors.Length - 1)];
                foreach (var r in wheelRenderers) r.material.color = c;
            }
        }
        Refresh();
    }

    EvolutionData GetEvolutionForLevel(int level)
    {
        if (evolutions == null || evolutions.Length == 0 || level <= 0) return null;
        EvolutionData best = null;
        foreach (var evo in evolutions)
        {
            if (evo == null || evo.unlockWheelLevel > level) continue;
            if (best == null || evo.unlockWheelLevel > best.unlockWheelLevel)
                best = evo;
        }
        return best;
    }

    void SwapEvolutionPrefab(EvolutionData evo)
    {
        ClearSpawnedVisual();
        SetLegacyWheelVisible(false);

        spawnedVisual = Instantiate(evo.wheelPrefab, wheelPivot, false);
        spawnedVisual.transform.localPosition = Vector3.zero;
        spawnedVisual.transform.localRotation = Quaternion.identity;
        spawnedVisual.transform.localScale = Vector3.one;

        spawnedWheelVisual = spawnedVisual.GetComponent<WheelVisual>();
        if (spawnedWheelVisual != null)
            spawnedWheelVisual.Initialize(evo, Level);
    }

    void ClearSpawnedVisual()
    {
        if (spawnedVisual != null)
        {
            Destroy(spawnedVisual);
            spawnedVisual = null;
            spawnedWheelVisual = null;
        }
    }

    void SetLegacyWheelVisible(bool visible)
    {
        if (wheelRenderers == null) return;
        foreach (var r in wheelRenderers)
            if (r != null) r.enabled = visible;
    }

    public void Pop(double amount)
    {
        Feedback.Instance.NumberPop(transform.position + Vector3.up * 2.2f,
                                    "+" + BigNumber.Format(amount), new Color(1f, 0.9f, 0.3f));
    }

    // Called by FloodObstacle / DebrisObstacle to pause spinning & income without losing the wheel level.
    public void SetObstacleDisabled(bool disabled, string reasonTag)
    {
        IsDisabledByObstacle = disabled;
        obstacleDisabledTag = disabled ? reasonTag : null;
        Refresh();
    }

    void Refresh()
    {
        var eco = EconomyManager.Instance;
        if (eco == null) return;
        if (IsDisabledByObstacle)
        {
            string tag = string.IsNullOrEmpty(obstacleDisabledTag) ? "BLOCKED" : obstacleDisabledTag;
            label.text = "[" + tag + "]\nIncome paused";
            label.color = new Color(1f, 0.45f, 0.35f);
            return;
        }
        string evoPrefix = CurrentEvolution != null ? CurrentEvolution.evolutionName + " · " : "";
        double income = config.IncomeAt(Level) * EvolutionIncomeMultiplier;

        if (Level >= config.maxLevel)
        {
            label.text = evoPrefix + "Lv " + Level + " MAX\n+" + BigNumber.Format(income) + "/s";
            label.color = Color.yellow;
            return;
        }
        double cost = config.UpgradeCost(Level, SlotIndex);
        label.text = Level == 0
            ? "BUY WHEEL\n" + BigNumber.Format(cost)
            : evoPrefix + "Lv " + Level + "  +" + BigNumber.Format(income) + "/s\nUpgrade " + BigNumber.Format(cost);
        label.color = eco.Money >= cost ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 0.7f, 0.7f);
    }
}
