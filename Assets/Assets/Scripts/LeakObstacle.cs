using UnityEngine;

// Spawns on the river bank and continuously drains coins per second until clicked shut.
[RequireComponent(typeof(Collider))]
public class LeakObstacle : Obstacle
{
    [Header("Spawn Area")]
    public float minX = -5.5f;
    public float maxX = 5.5f;
    public float bankY = 0.65f;
    public float bankZ = -3.1f; // right along the front river edge so it's easy to spot & click
    public float pulseSpeed = 5f;
    public float pulseScale = 0.14f;

    Vector3 baseScale;
    float popTimer;

    protected override void OnActivated()
    {
        baseScale = transform.localScale;
        transform.position = new Vector3(UnityEngine.Random.Range(minX, maxX), bankY, bankZ);
        popTimer = 0f;
    }

    protected override void OnTick(float dt)
    {
        float drainRate = Data != null ? Data.coinDrainPerSecond : 8f;
        double drain = drainRate * dt;

        if (EconomyManager.Instance != null)
            EconomyManager.Instance.DrainCoins(drain);

        // Gentle pulsing scale draws the player's eye to the active leak.
        float wave = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseScale;
        transform.localScale = baseScale * wave;

        popTimer += dt;
        if (popTimer >= 1.5f)
        {
            popTimer = 0f;
            if (Feedback.Instance != null)
                Feedback.Instance.NumberPop(transform.position + Vector3.up * 1.4f,
                                            "-" + BigNumber.Format(drainRate) + "/s",
                                            Data != null ? Data.warningColor : Color.red);
        }
    }

    public override void OnClicked()
    {
        if (Feedback.Instance != null)
            Feedback.Instance.NumberPop(transform.position + Vector3.up * 1.5f, "Leak Fixed!", new Color(0.5f, 1f, 0.6f));
        ForceClear();
    }
}
