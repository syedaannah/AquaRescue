using UnityEngine;

// Tiny foam cubes that drift along the river so the water looks like it flows.
public class FlowDrifter : MonoBehaviour
{
    public float speed = 1.5f;
    public float wrapX = 12f;

    void Update()
    {
        transform.position += Vector3.right * speed * Time.deltaTime;
        if (transform.position.x > wrapX)
            transform.position = new Vector3(-wrapX, transform.position.y, transform.position.z);
    }
}
