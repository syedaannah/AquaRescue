using System.Collections;
using UnityEngine;

// Handles background music (menu vs gameplay) and win/loss stings.
// Drag real AudioClips into the Inspector anytime; procedural fallbacks play if slots are left empty.
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    [Header("Audio Clips (Optional - leave empty for procedural fallback)")]
    public AudioClip menuMusic;
    public AudioClip gameplayMusic;
    public AudioClip winClip;
    public AudioClip loseClip;
    public bool useProceduralFallback = true;

    [Header("Mix & Transitions")]
    [Range(0f, 1f)] public float musicVolume = 0.70f;
    [Range(0f, 1f)] public float stingVolume = 0.95f;
    [Min(0.05f)] public float fadeDuration = 0.5f;

    [Header("Procedural Synth Tuning")]
    public int sampleRate = 44100;
    public float loopDurationSeconds = 8f;
    public float stingDurationSeconds = 1.25f;

    const string MutedKey = "aqua_music_muted";

    public bool IsMuted { get; private set; }

    AudioSource musicSource;
    AudioSource sfxSource;
    AudioClip activeMenuClip;
    AudioClip activeGameplayClip;
    AudioClip activeWinClip;
    AudioClip activeLoseClip;
    Coroutine fadeRoutine;
    AudioClip currentTrack;

    void Awake()
    {
        // Keep one MusicManager alive across scene reloads so music never duplicates or pops.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.volume = 0f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;

        // Restore player's mute preference across sessions.
        IsMuted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
        ApplyMute();

        activeMenuClip = menuMusic != null ? menuMusic : (useProceduralFallback ? CreateMenuLoop() : null);
        activeGameplayClip = gameplayMusic != null ? gameplayMusic : (useProceduralFallback ? CreateGameplayLoop() : null);
        activeWinClip = winClip != null ? winClip : (useProceduralFallback ? CreateWinSting() : null);
        activeLoseClip = loseClip != null ? loseClip : (useProceduralFallback ? CreateLoseSting() : null);
    }

    public void ToggleMute()
    {
        SetMuted(!IsMuted);
    }

    public void SetMuted(bool muted)
    {
        IsMuted = muted;
        PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMute();
    }

    void ApplyMute()
    {
        if (musicSource != null) musicSource.mute = IsMuted;
        if (sfxSource != null) sfxSource.mute = IsMuted;
    }

    public void PlayMenuMusic()
    {
        SwitchTrack(activeMenuClip);
    }

    public void PlayGameplayMusic()
    {
        SwitchTrack(activeGameplayClip);
    }

    // Fades down background music and plays the situation-specific win or loss sting once.
    public void PlayResultSting(bool won)
    {
        FadeMusicTo(0f);
        AudioClip sting = won ? activeWinClip : activeLoseClip;
        if (sting != null && sfxSource != null)
            sfxSource.PlayOneShot(sting, stingVolume);
    }

    void SwitchTrack(AudioClip target)
    {
        if (target == null)
        {
            FadeMusicTo(0f);
            return;
        }
        if (currentTrack == target && musicSource.isPlaying)
        {
            FadeMusicTo(musicVolume);
            return;
        }
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(CrossfadeRoutine(target));
    }

    void FadeMusicTo(float targetVolume)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(targetVolume));
    }

    IEnumerator CrossfadeRoutine(AudioClip nextClip)
    {
        yield return FadeRoutine(0f);
        currentTrack = nextClip;
        musicSource.clip = nextClip;
        musicSource.Play();
        yield return FadeRoutine(musicVolume);
    }

    IEnumerator FadeRoutine(float targetVolume)
    {
        float start = musicSource.volume;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(start, targetVolume, t / fadeDuration);
            yield return null;
        }
        musicSource.volume = targetVolume;
    }

    // Calm water-themed chord progression loop (C -> F -> G -> C).
    AudioClip CreateMenuLoop()
    {
        float[][] chords = {
            new[] { 261.63f, 329.63f, 392.00f }, // C
            new[] { 220.00f, 261.63f, 329.63f }, // Am
            new[] { 174.61f, 220.00f, 261.63f }, // F
            new[] { 196.00f, 246.94f, 293.66f }, // G
        };
        return BuildChordLoop("MenuMusic_Proc", chords, 0.55f, 2f);
    }

    // Brighter, slightly livelier arpeggiated loop for active wheel-building gameplay.
    AudioClip CreateGameplayLoop()
    {
        float[] notes = {
            261.63f, 329.63f, 392.00f, 523.25f, // C
            293.66f, 349.23f, 440.00f, 587.33f, // Dm
            349.23f, 440.00f, 523.25f, 659.25f, // Fmaj7
            392.00f, 493.88f, 587.33f, 493.88f, // G
        };
        int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * loopDurationSeconds));
        var data = new float[count];
        float stepDur = loopDurationSeconds / notes.Length;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            int idx = Mathf.Min(notes.Length - 1, (int)(t / stepDur));
            float local = t - idx * stepDur;
            float env = Mathf.Sin(Mathf.Clamp01(local / stepDur) * Mathf.PI);
            float f = notes[idx];
            // Soft fundamental + octave shimmer + gentle bass pulse
            float lead = Mathf.Sin(2f * Mathf.PI * f * t) * 0.45f
                       + Mathf.Sin(2f * Mathf.PI * (f * 2f) * t) * 0.12f;
            float bass = Mathf.Sin(2f * Mathf.PI * (f * 0.5f) * t) * 0.22f;
            data[i] = Mathf.Clamp((lead * env + bass * 0.6f) * 0.68f, -1f, 1f);
        }
        var clip = AudioClip.Create("GameplayMusic_Proc", count, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Rising major fanfare sting on level win.
    AudioClip CreateWinSting()
    {
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5-E5-G5-C6
        return BuildSting("WinSting_Proc", notes, 0.22f);
    }

    // Descending minor/soft sting on timeout loss.
    AudioClip CreateLoseSting()
    {
        float[] notes = { 392.00f, 349.23f, 329.63f, 261.63f }; // G4-F4-E4-C4
        return BuildSting("LoseSting_Proc", notes, 0.28f);
    }

    AudioClip BuildChordLoop(string clipName, float[][] chords, float gain, float chordSeconds)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * loopDurationSeconds));
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            int idx = Mathf.Min(chords.Length - 1, (int)(t / chordSeconds));
            float local = t - idx * chordSeconds;
            float env = Mathf.Sin(Mathf.Clamp01(local / chordSeconds) * Mathf.PI);
            float sample = 0f;
            foreach (float f in chords[idx])
                sample += Mathf.Sin(2f * Mathf.PI * f * t);
            data[i] = (sample / chords[idx].Length) * env * gain;
        }
        var clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip BuildSting(string clipName, float[] notes, float noteGap)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * stingDurationSeconds));
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float sample = 0f;
            for (int n = 0; n < notes.Length; n++)
            {
                float start = n * noteGap;
                if (t < start) continue;
                float dt = t - start;
                float env = Mathf.Exp(-dt * 3.8f);
                sample += Mathf.Sin(2f * Mathf.PI * notes[n] * dt) * env * 0.55f;
            }
            data[i] = Mathf.Clamp(sample, -1f, 1f);
        }
        var clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
