using UnityEngine;

// Slowly moves an object to the right and wraps it around, used for background clouds.
public class CloudDrift : MonoBehaviour
{
    public float speed = 0.3f;
    public float wrapX = 18f;

    void Update()
    {
        transform.position += Vector3.right * speed * Time.deltaTime;
        if (transform.position.x > wrapX)
            transform.position = new Vector3(-wrapX, transform.position.y, transform.position.z);
    }
}
