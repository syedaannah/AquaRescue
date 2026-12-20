using UnityEngine;

// Floats down the river with a trigger collider. Touching a wheel blocks its income until clicked away.
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class DebrisObstacle : Obstacle
{
    [Header("River Path")]
    public float spawnX = -11.5f;
    public float despawnX = 12.5f;
    public float riverY = 0.65f;
    public float riverZ = 0f;
    public Vector3 stuckOffset = new Vector3(0f, 0.9f, -0.95f);
    public float tumbleSpeed = 42f;
    public string blockedTag = "BLOCKED";

    WheelSlot blockedSlot;
    bool isStuck;

    protected override void OnActivated()
    {
        // Reset pooled state cleanly so reused debris never starts stuck from a previous spawn.
        isStuck = false;
        blockedSlot = null;

        // Trigger collider + kinematic Rigidbody guarantees Unity fires OnTriggerEnter reliably.
        var col = GetComponent<Collider>();
        col.isTrigger = true;
        var rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        transform.position = new Vector3(spawnX, riverY, riverZ);
        transform.rotation = Quaternion.identity;
    }

    protected override void OnTick(float dt)
    {
        if (isStuck) return;

        float speed = Data != null ? Data.floatSpeed : 2.6f;
        transform.position += Vector3.right * (speed * dt);
        transform.Rotate(0f, tumbleSpeed * dt, 0f, Space.Self);

        if (transform.position.x >= despawnX)
            ForceClear();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsActive || isStuck) return;

        var slot = other.GetComponentInParent<WheelSlot>();
        if (slot == null || slot.Level <= 0 || slot.IsDisabledByObstacle) return;

        isStuck = true;
        blockedSlot = slot;
        blockedSlot.SetObstacleDisabled(true, blockedTag);
        transform.position = blockedSlot.transform.position + stuckOffset;

        if (Feedback.Instance != null)
            Feedback.Instance.NumberPop(transform.position + Vector3.up * 1.8f,
                                        "DEBRIS!\nClick to clear", Data != null ? Data.warningColor : Color.yellow);
    }

    public override void OnClicked()
    {
        if (Feedback.Instance != null)
            Feedback.Instance.NumberPop(transform.position + Vector3.up * 1.6f, "Cleared!", new Color(0.5f, 1f, 0.6f));
        ForceClear();
    }

    protected override void OnCleanup()
    {
        if (blockedSlot != null)
        {
            blockedSlot.SetObstacleDisabled(false, null);
            blockedSlot = null;
        }
        isStuck = false;
    }

    protected override void ReleaseObject()
    {
        if (PoolManager.Instance != null)
            PoolManager.Instance.ReleaseDebris(this);
        else
            Destroy(gameObject);
    }
}
