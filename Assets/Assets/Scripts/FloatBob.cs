using UnityEngine;

// Makes an object bob up and down and rock slightly, like a log floating on water.
public class FloatBob : MonoBehaviour
{
    public float bobHeight = 0.05f;
    public float bobSpeed = 1.5f;
    public float rockAngle = 4f;

    float baseY, phase;
    Quaternion baseRot;

    void Start()
    {
        baseY = transform.position.y;
        baseRot = transform.rotation;
        phase = Random.value * 6.28f;   // so two logs don't bob in sync
    }

    void Update()
    {
        float s = Mathf.Sin(Time.time * bobSpeed + phase);
        Vector3 p = transform.position;
        p.y = baseY + s * bobHeight;
        transform.position = p;
        transform.rotation = baseRot * Quaternion.Euler(0f, 0f, s * rockAngle);
    }
}
