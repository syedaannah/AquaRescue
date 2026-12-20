using UnityEngine;

// Base class for all river obstacles. Handles active lifetime, cleanup, and spawner notification.
public abstract class Obstacle : MonoBehaviour
{
    public ObstacleData Data { get; private set; }
    public bool IsActive { get; private set; }

    protected ObstacleSpawner Spawner { get; private set; }
    protected float TimeRemaining { get; private set; }

    public virtual void Init(ObstacleData data, ObstacleSpawner spawner)
    {
        Data = data;
        Spawner = spawner;
        TimeRemaining = data != null ? data.duration : 0f;
        IsActive = true;
        OnActivated();
    }

    protected virtual void Update()
    {
        if (!IsActive) return;
        if (GameManager.Instance != null && !GameManager.Instance.Running) return;

        // Only auto-expire obstacles whose duration > 0 (clickable ones like Debris/Leak use 0).
        if (Data != null && Data.duration > 0f)
        {
            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f)
            {
                OnExpired();
                Cleanup();
                return;
            }
        }

        OnTick(Time.deltaTime);
    }

    // Called by GameManager raycast when the player clicks this obstacle.
    public virtual void OnClicked()
    {
        // Non-clickable timed obstacles simply ignore clicks unless overridden.
    }

    protected abstract void OnActivated();
    protected virtual void OnTick(float dt) { }
    protected virtual void OnExpired() { }
    protected virtual void OnCleanup() { }

    // Safe cleanup called both on click-clear, expiration, and level reset.
    public void ForceClear()
    {
        if (!IsActive) return;
        Cleanup();
    }

    // Override in pooled subclasses (e.g. DebrisObstacle) to return to PoolManager instead of destroying.
    protected virtual void ReleaseObject()
    {
        Destroy(gameObject);
    }

    void Cleanup()
    {
        if (!IsActive) return;
        IsActive = false;
        OnCleanup();
        if (Spawner != null) Spawner.NotifyCleared(this);
        ReleaseObject();
    }
}
