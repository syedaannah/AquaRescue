using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

// All "juice": procedural sounds, pooled particle bursts, Cinemachine impulse shake,
// pooled TextMeshPro number pops, and screen flash.
[RequireComponent(typeof(AudioSource))]
public class Feedback : MonoBehaviour
{
    public static Feedback Instance;

    public GameConfig config;
    public ParticleSystem burst;
    public Image flashImage;
    public Transform camTransform;

    [Header("Cinemachine 3 Shake")]
    // How the impulse reaches the camera:
    // 1. Shake() calls impulseSource.GenerateImpulse(force), which broadcasts a velocity
    //    pulse to CinemachineImpulseManager (a global event bus managed by Cinemachine 3).
    // 2. The fixed CinemachineCamera carries a CinemachineImpulseListener extension that
    //    subscribes to matching impulse channels and converts the pulse into a local offset/shake.
    // 3. CinemachineBrain on the Main Camera blends the active CinemachineCamera's final pose
    //    onto the real Camera transform every frame — so Feedback never touches camTransform directly.
    public CinemachineImpulseSource impulseSource;
    public float impulseForce = 0.35f;

    AudioSource source;
    AudioClip buyClip, denyClip, coinClip, winClip, loseClip;

    void Awake()
    {
        Instance = this;
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();

        buyClip = Tone("buy", 660f, 0.18f, 0.5f, 1.5f);
        denyClip = Tone("deny", 140f, 0.2f, 0.5f, 0f);
        coinClip = Tone("coin", 1200f, 0.06f, 0.3f, 0f);
        winClip = Tone("win", 520f, 0.6f, 0.5f, 1.2f);
        loseClip = Tone("lose", 300f, 0.6f, 0.5f, -0.5f);
    }

    // Simple sine beep; slide changes pitch over time.
    static AudioClip Tone(string clipName, float freq, float length, float volume, float slide)
    {
        const int rate = 44100;
        int count = (int)(rate * length);
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float f = freq * (1f + slide * t);
            data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * volume * (1f - i / (float)count);
        }
        var clip = AudioClip.Create(clipName, count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public void Upgrade(Vector3 pos)
    {
        source.PlayOneShot(buyClip);
        Burst(pos + Vector3.up, new Color(1f, 0.85f, 0.2f));
        Shake();
        Flash(new Color(1f, 1f, 1f));
    }

    // Extra celebratory burst & pop when a wheel evolves into a new prefab tier (e.g., Iron Wheel / Turbine).
    public void EvolutionBurst(Vector3 pos, string evolutionName, Color c)
    {
        source.PlayOneShot(winClip, 0.45f);
        Burst(pos + Vector3.up * 1.2f, c);
        Burst(pos + Vector3.up * 1.2f, Color.white);
        NumberPop(pos + Vector3.up * 3.0f, "EVOLVED!\n" + evolutionName, c);
        Shake();
        Flash(c);
    }

    public void Deny(Vector3 pos)
    {
        source.PlayOneShot(denyClip);
        NumberPop(pos + Vector3.up * 2.6f, "Not enough coins", new Color(1f, 0.4f, 0.4f));
    }

    public void CoinTick() { source.PlayOneShot(coinClip, 0.3f); }

    public void EndJingle(bool win)
    {
        source.PlayOneShot(win ? winClip : loseClip);
        Flash(win ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.4f, 0.4f));
        if (!win) Shake();
    }

    void Burst(Vector3 pos, Color c)
    {
        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.PlayBurst(pos, c, config.burstCount);
            return;
        }
        if (burst == null) return;
        burst.transform.position = pos;
        var m = burst.main;
        m.startColor = c;
        burst.Emit(config.burstCount);
    }

    public void Shake()
    {
        if (impulseSource == null) return;
        float strength = config != null ? config.shakeStrength : impulseForce;
        impulseSource.GenerateImpulseWithForce(strength);
    }

    public void Flash(Color c) { if (flashImage != null) StartCoroutine(FlashRoutine(c)); }

    IEnumerator FlashRoutine(Color c)
    {
        const float length = 0.25f;
        float t = 0f;
        while (t < length)
        {
            t += Time.unscaledDeltaTime;
            c.a = 0.4f * (1f - t / length);
            flashImage.color = c;
            yield return null;
        }
        flashImage.color = Color.clear;
    }

    public void NumberPop(Vector3 pos, string text, Color c)
    {
        if (PoolManager.Instance != null)
        {
            TextMeshPro tmp = PoolManager.Instance.GetPop();
            tmp.transform.position = pos;
            if (camTransform != null) tmp.transform.rotation = camTransform.rotation;
            tmp.text = text;
            tmp.color = c;
            StartCoroutine(PopRoutineTMP(tmp));
            return;
        }

        // Fallback if PoolManager is absent in a standalone test scene.
        var go = new GameObject("PopTMP");
        go.transform.position = pos;
        var fallback = go.AddComponent<TextMeshPro>();
        fallback.fontSize = 6f;
        fallback.alignment = TextAlignmentOptions.Center;
        fallback.fontStyle = FontStyles.Bold;
        fallback.text = text;
        fallback.color = c;
        StartCoroutine(PopRoutineTMP(fallback));
    }

    IEnumerator PopRoutineTMP(TextMeshPro tmp)
    {
        float t = 0f;
        Vector3 start = tmp.transform.position;
        Color c = tmp.color;
        float duration = config != null ? config.popTime : 0.8f;
        float rise = config != null ? config.popRise : 1.5f;

        while (t < duration)
        {
            if (tmp == null) yield break;
            t += Time.deltaTime;
            float k = t / duration;
            tmp.transform.position = start + Vector3.up * (rise * k);
            if (camTransform != null) tmp.transform.rotation = camTransform.rotation;
            c.a = 1f - k;
            tmp.color = c;
            yield return null;
        }

        if (PoolManager.Instance != null)
            PoolManager.Instance.ReleasePop(tmp);
        else if (tmp != null)
            Destroy(tmp.gameObject);
    }

    // Shared helper kept for compatibility with AquaRescueSetup.cs.
    public static TextMesh CreateWorldText(string objName, Transform parent, Vector3 pos, float charSize, Color color)
    {
        var go = new GameObject(objName);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var tm = go.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        return tm;
    }
}
