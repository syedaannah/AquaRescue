using UnityEngine;

// Moves the vertices of a grid mesh up and down so the river has gentle waves that flow along +X.
[RequireComponent(typeof(MeshFilter))]
public class WaterWaves : MonoBehaviour
{
    public float amplitude = 0.06f;   // wave height
    public float waveLength = 2.5f;   // distance between wave crests
    public float speed = 1.2f;        // how fast the waves travel

    Mesh mesh;
    Vector3[] verts;
    Vector2[] baseXZ;

    void Awake()
    {
        mesh = GetComponent<MeshFilter>().mesh;   // .mesh makes a copy, so the saved asset is never changed
        verts = mesh.vertices;
        baseXZ = new Vector2[verts.Length];
        for (int i = 0; i < verts.Length; i++) baseXZ[i] = new Vector2(verts[i].x, verts[i].z);
    }

    void Update()
    {
        float k = 2f * Mathf.PI / waveLength;
        float t = Time.time * speed;
        for (int i = 0; i < verts.Length; i++)
        {
            float x = baseXZ[i].x, z = baseXZ[i].y;
            // Three sine waves with different directions and speeds added together look more natural than one.
            float h = Mathf.Sin(k * x - t)
                    + 0.6f * Mathf.Sin(k * 0.7f * z + t * 0.8f + x * 0.3f)
                    + 0.4f * Mathf.Sin(k * 0.95f * (x + z) - t * 1.3f);
            verts[i].y = amplitude * h * 0.5f;
        }
        mesh.vertices = verts;
        mesh.RecalculateNormals();   // new normals make the light shimmer on the waves
    }
}
