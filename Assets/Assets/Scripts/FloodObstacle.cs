using System.Collections.Generic;
using UnityEngine;

// Floods one random active river slot, pausing its spinning & income until the flood ends.
public class FloodObstacle : Obstacle
{
    [Header("Visual Positioning")]
    public Vector3 floodedOverlayOffset = new Vector3(0f, 0.45f, 0f);
    public string disabledTag = "FLOODED";

    WheelSlot targetSlot;

    protected override void OnActivated()
    {
        targetSlot = PickRandomSlot();
        if (targetSlot == null)
        {
            ForceClear();
            return;
        }

        // Sit directly over the flooded pad so the player immediately sees which slot is affected.
        transform.position = targetSlot.transform.position + floodedOverlayOffset;
        targetSlot.SetObstacleDisabled(true, disabledTag);

        if (Feedback.Instance != null)
            Feedback.Instance.NumberPop(transform.position + Vector3.up * 2.2f,
                                        "FLOODED!", Data != null ? Data.warningColor : Color.cyan);
    }

    protected override void OnCleanup()
    {
        if (targetSlot != null)
            targetSlot.SetObstacleDisabled(false, null);
    }

    WheelSlot PickRandomSlot()
    {
        var eco = EconomyManager.Instance;
        if (eco == null || eco.slots == null) return null;

        var candidates = new List<WheelSlot>();
        foreach (var s in eco.slots)
        {
            if (s != null && s.gameObject.activeInHierarchy && !s.IsDisabledByObstacle)
                candidates.Add(s);
        }
        if (candidates.Count == 0) return null;
        return candidates[UnityEngine.Random.Range(0, candidates.Count)];
    }
}
