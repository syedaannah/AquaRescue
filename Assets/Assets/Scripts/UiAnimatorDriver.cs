using UnityEngine;

// Thin driver around an Animator Controller that sets hashed triggers cleanly (no magic strings at call sites).
[RequireComponent(typeof(Animator))]
public class UiAnimatorDriver : MonoBehaviour
{
    [Header("Animator Triggers")]
    public string showTrigger = "Show";
    public string hideTrigger = "Hide";
    public string pulseTrigger = "Pulse";

    Animator animator;
    int showHash;
    int hideHash;
    int pulseHash;

    void Awake()
    {
        animator = GetComponent<Animator>();
        showHash = Animator.StringToHash(showTrigger);
        hideHash = Animator.StringToHash(hideTrigger);
        pulseHash = Animator.StringToHash(pulseTrigger);
    }

    public void PlayShow()
    {
        EnsureReady();
        if (animator == null) return;
        animator.ResetTrigger(hideHash);
        animator.SetTrigger(showHash);
    }

    public void PlayHide()
    {
        EnsureReady();
        if (animator == null) return;
        animator.ResetTrigger(showHash);
        animator.SetTrigger(hideHash);
    }

    public void PlayPulse()
    {
        EnsureReady();
        if (animator == null) return;
        animator.ResetTrigger(pulseHash);
        animator.SetTrigger(pulseHash);
    }

    void EnsureReady()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (showHash == 0) showHash = Animator.StringToHash(showTrigger);
        if (hideHash == 0) hideHash = Animator.StringToHash(hideTrigger);
        if (pulseHash == 0) pulseHash = Animator.StringToHash(pulseTrigger);
    }
}
