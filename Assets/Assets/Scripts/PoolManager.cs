using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

// Central object pool manager built on UnityEngine.Pool.ObjectPool.
// Reuses world-space TextMeshPro number pops, burst ParticleSystems, and DebrisObstacle instances
// to eliminate repeated Instantiate/Destroy allocations (GC spikes) during gameplay.
public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }

    [Header("Pooling Toggle (for Profiler A/B comparison)")]
    public bool usePooling = true; // uncheck in Play Mode to compare GC Alloc without pooling

    [Header("Prefabs")]
    public TextMeshPro popTextPrefab;
    public ParticleSystem burstPrefab;
    public DebrisObstacle debrisPrefab;

    [Header("Pool Capacities")]
    [Min(1)] public int popDefaultCapacity = 32;
    [Min(1)] public int popMaxSize = 250;
    [Min(1)] public int burstDefaultCapacity = 8;
    [Min(1)] public int burstMaxSize = 32;
    [Min(1)] public int debrisDefaultCapacity = 6;
    [Min(1)] public int debrisMaxSize = 24;

    [Header("Profiler Debug Burst")]
    public KeyCode debugSpawnKey = KeyCode.F9;
    [Min(1)] public int debugPopCount = 200;
    public Vector3 debugSpawnCenter = new Vector3(0f, 2.2f, 0f);
    public float debugSpreadRadius = 5f;
    public string debugPopLabel = "+10";

    ObjectPool<TextMeshPro> popPool;
    ObjectPool<ParticleSystem> burstPool;
    ObjectPool<DebrisObstacle> debrisPool;

    Transform poolRoot;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        poolRoot = new GameObject("PooledObjects").transform;
        poolRoot.SetParent(transform, false);

        popPool = new ObjectPool<TextMeshPro>(
            createFunc: CreatePop,
            actionOnGet: obj => obj.gameObject.SetActive(true),
            actionOnRelease: obj => obj.gameObject.SetActive(false),
            actionOnDestroy: obj => { if (obj != null) Destroy(obj.gameObject); },
            collectionCheck: false,
            defaultCapacity: popDefaultCapacity,
            maxSize: popMaxSize
        );

        burstPool = new ObjectPool<ParticleSystem>(
            createFunc: CreateBurst,
            actionOnGet: obj => obj.gameObject.SetActive(true),
            actionOnRelease: obj =>
            {
                obj.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                obj.gameObject.SetActive(false);
            },
            actionOnDestroy: obj => { if (obj != null) Destroy(obj.gameObject); },
            collectionCheck: false,
            defaultCapacity: burstDefaultCapacity,
            maxSize: burstMaxSize
        );

        debrisPool = new ObjectPool<DebrisObstacle>(
            createFunc: CreateDebris,
            actionOnGet: obj => obj.gameObject.SetActive(true),
            actionOnRelease: obj => obj.gameObject.SetActive(false),
            actionOnDestroy: obj => { if (obj != null) Destroy(obj.gameObject); },
            collectionCheck: false,
            defaultCapacity: debrisDefaultCapacity,
            maxSize: debrisMaxSize
        );
    }

    void Update()
    {
        // Debug burst key for Profiler GC Alloc comparison (works with either Input System).
        if (DebugKeyPressed() && Feedback.Instance != null)
        {
            for (int i = 0; i < debugPopCount; i++)
            {
                Vector3 offset = new Vector3(
                    UnityEngine.Random.Range(-debugSpreadRadius, debugSpreadRadius),
                    UnityEngine.Random.Range(0f, 1.5f),
                    UnityEngine.Random.Range(-debugSpreadRadius * 0.5f, debugSpreadRadius * 0.5f));
                Feedback.Instance.NumberPop(debugSpawnCenter + offset, debugPopLabel, new Color(1f, 0.9f, 0.3f));
            }
            Debug.Log($"PoolManager: Spawned {debugPopCount} pops (usePooling={usePooling}).");
        }
    }

    bool DebugKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.f9Key.wasPressedThisFrame)
            return true;
        return false;
#else
        return Input.GetKeyDown(debugSpawnKey);
#endif
    }

    // --- Number Pops (World-Space TextMeshPro) ---
    TextMeshPro CreatePop()
    {
        if (popTextPrefab != null)
            return Instantiate(popTextPrefab, poolRoot);

        var go = new GameObject("PopTMP");
        go.transform.SetParent(poolRoot, false);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.fontSize = 6f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        return tmp;
    }

    public TextMeshPro GetPop()
    {
        return usePooling ? popPool.Get() : CreatePop();
    }

    public void ReleasePop(TextMeshPro pop)
    {
        if (pop == null) return;
        if (usePooling) popPool.Release(pop);
        else Destroy(pop.gameObject);
    }

    // --- Burst Particles ---
    ParticleSystem CreateBurst()
    {
        var ps = Instantiate(burstPrefab, poolRoot);
        return ps;
    }

    public void PlayBurst(Vector3 pos, Color color, int emitCount)
    {
        if (burstPrefab == null) return;
        ParticleSystem ps = usePooling ? burstPool.Get() : CreateBurst();
        ps.transform.position = pos;
        var main = ps.main;
        main.startColor = color;
        ps.Emit(emitCount);

        float lifetime = main.startLifetime.constantMax + 0.25f;
        StartCoroutine(ReleaseBurstAfter(ps, lifetime));
    }

    IEnumerator ReleaseBurstAfter(ParticleSystem ps, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (ps == null) yield break;
        if (usePooling) burstPool.Release(ps);
        else Destroy(ps.gameObject);
    }

    // --- Debris Obstacles ---
    DebrisObstacle CreateDebris()
    {
        return Instantiate(debrisPrefab, poolRoot);
    }

    public bool CanPoolDebris(GameObject prefab)
    {
        return usePooling && debrisPrefab != null && prefab != null &&
               prefab.GetComponent<DebrisObstacle>() != null;
    }

    public DebrisObstacle GetDebris()
    {
        return debrisPool.Get();
    }

    public void ReleaseDebris(DebrisObstacle debris)
    {
        if (debris == null) return;
        if (usePooling) debrisPool.Release(debris);
        else Destroy(debris.gameObject);
    }
}
