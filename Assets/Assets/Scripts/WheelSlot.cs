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

    [Header("Label (readability)")]
    public float labelSizeMultiplier = 0.6f;    // shrinks the floating text so neighbours don't overlap
    public float staggerHeight = 0f;            // set above 0 only if you want alternate labels raised
    public Color shadowColor = new Color(0f, 0f, 0f, 0.85f);
    public Vector3 shadowOffset = new Vector3(0.03f, -0.03f, 0.02f);

    [Header("Wheel Evolutions (optional, sorted by unlockWheelLevel)")]
    public EvolutionData[] evolutions;

    public int Level { get; private set; }
    public int SlotIndex { get; set; } // assigned by EconomyManager so each pad has its own price tier
    public bool IsDisabledByObstacle { get; private set; }
    public EvolutionData CurrentEvolution { get; private set; }
    public float EvolutionIncomeMultiplier => CurrentEvolution != null ? CurrentEvolution.incomeMultiplier : 1f;

    string obstacleDisabledTag;

    TextMesh labelShadow;       // dark copy behind the label, keeps it readable on grass and water
    Vector3 labelBaseLocalPos;

    GameObject spawnedVisual;
    WheelVisual spawnedWheelVisual;
    Camera cam;

    void Start()
    {
        cam = Camera.main;
        SetupLabel();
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
        if (cam == null) return;
        // Face the camera, and lift every second pad's label so neighbouring labels don't overlap.
        label.transform.rotation = cam.transform.rotation;
        label.transform.localPosition = labelBaseLocalPos + Vector3.up * staggerHeight * (SlotIndex % 2);
    }

    // Makes the label smaller and adds a dark shadow copy behind it.
    void SetupLabel()
    {
        label.characterSize *= labelSizeMultiplier;
        labelBaseLocalPos = label.transform.localPosition;

        var go = new GameObject("LabelShadow");
        go.transform.SetParent(label.transform, false);
        go.transform.localPosition = shadowOffset;
        labelShadow = go.AddComponent<TextMesh>();
        labelShadow.font = label.font;
        labelShadow.fontSize = label.fontSize;
        labelShadow.characterSize = label.characterSize;
        labelShadow.anchor = label.anchor;
        labelShadow.alignment = label.alignment;
        labelShadow.color = shadowColor;
        go.GetComponent<MeshRenderer>().sharedMaterial = label.GetComponent<MeshRenderer>().sharedMaterial;
    }

    // One place that sets the label text and colour (and keeps the shadow in sync).
    void SetLabel(string text, Color color)
    {
        label.text = text;
        label.color = color;
        if (labelShadow != null) labelShadow.text = text;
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
            SetLabel("[" + tag + "]\nIncome paused", new Color(1f, 0.45f, 0.35f));
            return;
        }
        // Evolution name gets its own line so each line stays short.
        string evoLine = CurrentEvolution != null ? CurrentEvolution.evolutionName + "\n" : "";
        double income = config.IncomeAt(Level) * EvolutionIncomeMultiplier;

        if (Level >= config.maxLevel)
        {
            SetLabel(evoLine + "Lv " + Level + " MAX\n+" + BigNumber.Format(income) + "/s", Color.yellow);
            return;
        }
        double cost = config.UpgradeCost(Level, SlotIndex);
        string text = Level == 0
            ? "BUY WHEEL\n" + BigNumber.Format(cost)
            : evoLine + "Lv " + Level + "  +" + BigNumber.Format(income) + "/s\nUpgrade " + BigNumber.Format(cost);
        SetLabel(text, eco.Money >= cost ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 0.7f, 0.7f));
    }
}
