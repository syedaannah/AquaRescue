using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu: Aqua Rescue > Polish Environment. Builds waves, banks, trees, bushes, rocks, logs and clouds.
// Safe to run twice: it deletes its own old objects (the "EnvironmentDecor" parent) first.
public static class PolishEnvironment
{
    const string RootName = "EnvironmentDecor";

    [MenuItem("Aqua Rescue/Polish Environment (water, trees, clouds)")]
    public static void Run()
    {
        var oldRoot = GameObject.Find(RootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        // Read the size of the existing river and ground so the new objects line up with them.
        Bounds river = FindBounds("River", new Bounds(new Vector3(0, 0.02f, 0), new Vector3(26, 0.1f, 5)));
        Bounds ground = FindBounds("Ground", new Bounds(new Vector3(0, -0.25f, 0), new Vector3(26, 0.5f, 18)));
        HideOld("River");

        float cx = river.center.x, cz = river.center.z;
        float halfW = river.extents.x, halfD = river.extents.z;
        float waterY = river.max.y + 0.03f;
        float groundTop = ground.max.y;

        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        Random.InitState(42);   // same layout every time you run it

        var root = new GameObject(RootName).transform;

        // ---------- Materials ----------
        var water = Mat("Env_Water", new Color(0.12f, 0.5f, 0.9f), 0.9f);
        var sand = Mat("Env_Sand", new Color(0.85f, 0.78f, 0.55f), 0.1f);
        var rockM = Mat("Env_Rock", new Color(0.5f, 0.5f, 0.53f), 0.2f);
        var trunk = Mat("Env_Trunk", new Color(0.4f, 0.28f, 0.18f), 0.1f);
        var leafA = Mat("Env_LeafA", new Color(0.18f, 0.48f, 0.2f), 0.1f);
        var leafB = Mat("Env_LeafB", new Color(0.3f, 0.62f, 0.27f), 0.1f);
        var grassL = Mat("Env_GrassLight", new Color(0.42f, 0.72f, 0.33f), 0.1f);
        var grassD = Mat("Env_GrassDark", new Color(0.27f, 0.54f, 0.24f), 0.1f);
        var hillM = Mat("Env_Hill", new Color(0.25f, 0.5f, 0.23f), 0.1f);
        var cloudM = Mat("Env_Cloud", Color.white, 0f);
        cloudM.EnableKeyword("_EMISSION");
        cloudM.SetColor("_EmissionColor", new Color(0.6f, 0.6f, 0.6f));

        // ---------- Water with waves ----------
        var waterGo = new GameObject("WaterSurface");
        waterGo.transform.SetParent(root, false);
        waterGo.transform.position = new Vector3(cx, waterY, cz);
        waterGo.AddComponent<MeshFilter>().sharedMesh = BuildWaterMesh(river.size.x, river.size.z);
        waterGo.AddComponent<MeshRenderer>().sharedMaterial = water;
        waterGo.AddComponent<WaterWaves>();

        // ---------- Sandy banks (one on each side of the river) ----------
        float bankZ = halfD + 0.4f;
        foreach (float side in new[] { -1f, 1f })
        {
            Prim("Bank", PrimitiveType.Cube, new Vector3(cx, groundTop + 0.06f, cz + side * bankZ),
                 new Vector3(river.size.x, 0.12f, 0.8f), sand, root);
        }

        // ---------- Grass patches in different greens ----------
        float frontMin = ground.min.z + 1f, frontMax = cz - halfD - 1.4f;
        float backMin = cz + halfD + 1.4f, backMax = ground.max.z - 1f;
        for (int i = 0; i < 40; i++)
        {
            bool back = Random.value > 0.5f;
            float z = back ? Random.Range(backMin, backMax) : Random.Range(frontMin, frontMax);
            float x = Random.Range(ground.min.x + 1.5f, ground.max.x - 1.5f);
            float d = Random.Range(1.5f, 3.5f);
            Prim("GrassPatch", PrimitiveType.Cylinder, new Vector3(x, groundTop + 0.005f + i * 0.0003f, z),
                 new Vector3(d, 0.005f, d * 0.7f), Random.value > 0.5f ? grassL : grassD, root);
        }

        // ---------- Hills at the back ----------
        for (int i = 0; i < 6; i++)
        {
            float x = Mathf.Lerp(ground.min.x, ground.max.x, i / 5f) + Random.Range(-1f, 1f);
            Prim("Hill", PrimitiveType.Sphere, new Vector3(x, groundTop - 0.9f, ground.max.z - 1.2f),
                 new Vector3(Random.Range(6f, 9f), 2.5f, Random.Range(4f, 6f)), hillM, root);
        }

        // ---------- Trees behind the river (they never cover the wheel pads) ----------
        int trees = 18;
        for (int i = 0; i < trees; i++)
        {
            float x = Random.Range(ground.min.x + 1f, ground.max.x - 1f);
            float z = Random.Range(backMin + 0.3f, ground.max.z - 3f);
            MakeTree(root, new Vector3(x, groundTop, z), Random.Range(1.4f, 2.6f), trunk, leafA, leafB);
        }

        // ---------- Bushes and rocks ----------
        for (int i = 0; i < 14; i++)   // bushes behind the river
        {
            float x = Random.Range(ground.min.x + 1f, ground.max.x - 1f);
            float z = Random.Range(backMin, backMax - 1f);
            float s = Random.Range(0.5f, 0.9f);
            Prim("Bush", PrimitiveType.Sphere, new Vector3(x, groundTop + s * 0.3f, z),
                 new Vector3(s * 1.3f, s * 0.8f, s), Random.value > 0.5f ? leafA : leafB, root);
        }
        for (int i = 0; i < 12; i++)   // rocks along both banks
        {
            float side = i % 2 == 0 ? 1f : -1f;
            float x = Random.Range(cx - halfW + 1f, cx + halfW - 1f);
            float z = cz + side * (halfD + Random.Range(0.35f, 0.9f));
            float s = Random.Range(0.25f, 0.55f);
            var rock = Prim("Rock", PrimitiveType.Sphere, new Vector3(x, groundTop + s * 0.15f, z),
                            new Vector3(s * 1.4f, s * 0.7f, s), rockM, root);
            rock.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        }
        // low bushes in the front corners only (kept low so they don't hide the river)
        foreach (float sx in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
            {
                float x = cx + sx * (halfW * 0.6f + Random.Range(0f, halfW * 0.3f));
                float z = Random.Range(frontMin, frontMax);
                Prim("FrontBush", PrimitiveType.Sphere, new Vector3(x, groundTop + 0.2f, z),
                     new Vector3(0.9f, 0.5f, 0.7f), leafB, root);
            }

        // ---------- Logs: two floating in the river, one on the bank ----------
        for (int i = 0; i < 2; i++)
        {
            var log = Prim("FloatingLog", PrimitiveType.Cylinder,
                           new Vector3(cx - halfW * 0.5f + i * halfW * 0.7f, waterY + 0.08f, cz + (i == 0 ? 1.0f : -1.0f)),
                           new Vector3(0.4f, 0.9f, 0.4f), trunk, root);
            log.transform.rotation = Quaternion.Euler(0, Random.Range(-20f, 20f), 90);
            var drift = log.AddComponent<FlowDrifter>();
            drift.speed = 0.7f;
            drift.wrapX = halfW;
            log.AddComponent<FloatBob>();
        }
        var bankLog = Prim("BankLog", PrimitiveType.Cylinder,
                           new Vector3(cx + halfW * 0.35f, groundTop + 0.2f, cz + bankZ + 0.2f),
                           new Vector3(0.4f, 1.1f, 0.4f), trunk, root);
        bankLog.transform.rotation = Quaternion.Euler(0, 25, 90);

        // ---------- Clouds ----------
        for (int i = 0; i < 6; i++)
        {
            var cloud = new GameObject("Cloud").transform;
            cloud.SetParent(root, false);
            cloud.position = new Vector3(Random.Range(-ground.extents.x, ground.extents.x),
                                         Random.Range(6f, 8f), cz + halfD + Random.Range(6f, 11f));
            for (int p = 0; p < 4; p++)
            {
                var puff = Prim("Puff", PrimitiveType.Sphere,
                                cloud.position + new Vector3(p * 1.3f - 2f, Random.Range(-0.2f, 0.3f), Random.Range(-0.4f, 0.4f)),
                                new Vector3(Random.Range(2f, 3f), Random.Range(1f, 1.6f), Random.Range(1.4f, 2f)), cloudM, cloud);
                puff.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var drift = cloud.gameObject.AddComponent<CloudDrift>();
            drift.speed = Random.Range(0.2f, 0.5f);
            drift.wrapX = ground.extents.x + 4f;
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Environment polished. Press Ctrl+S to save the scene.");
    }

    // ---------- Helpers ----------

    static void MakeTree(Transform parent, Vector3 basePos, float height, Material trunk, Material a, Material b)
    {
        var t = new GameObject("Tree").transform;
        t.SetParent(parent, false);
        t.position = basePos;
        Prim("Trunk", PrimitiveType.Cylinder, basePos + Vector3.up * height * 0.25f,
             new Vector3(0.25f, height * 0.25f, 0.25f), trunk, t);
        Prim("LeavesLow", PrimitiveType.Sphere, basePos + Vector3.up * height * 0.65f,
             new Vector3(height * 0.8f, height * 0.6f, height * 0.8f), a, t);
        Prim("LeavesTop", PrimitiveType.Sphere, basePos + Vector3.up * height * 0.95f,
             new Vector3(height * 0.55f, height * 0.45f, height * 0.55f), b, t);
    }

    static GameObject Prim(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Transform parent)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());   // decoration must never block clicks
        return go;
    }

    static Material Mat(string name, Color c, float smoothness)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Glossiness", smoothness);
        m.SetFloat("_Cull", 0f);   // draw both sides (helps the water mesh)
        EditorUtility.SetDirty(m);
        return m;
    }

    // Flat grid of triangles lying in the XZ plane, centred on the origin.
    static Mesh BuildWaterMesh(float width, float depth)
    {
        int nx = Mathf.Max(2, Mathf.RoundToInt(width / 0.5f));
        int nz = Mathf.Max(2, Mathf.RoundToInt(depth / 0.5f));
        var verts = new Vector3[(nx + 1) * (nz + 1)];
        var tris = new int[nx * nz * 6];
        for (int z = 0; z <= nz; z++)
            for (int x = 0; x <= nx; x++)
                verts[z * (nx + 1) + x] = new Vector3(x * width / nx - width / 2f, 0f, z * depth / nz - depth / 2f);
        int t = 0;
        for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
            {
                int a = z * (nx + 1) + x, b = a + 1, c = a + nx + 1, d = c + 1;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;   // clockwise from above = faces up
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
        var mesh = new Mesh { name = "WaterGrid" };
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset("Assets/Materials/WaterGrid.asset");
        AssetDatabase.CreateAsset(mesh, "Assets/Materials/WaterGrid.asset");
        return mesh;
    }

    static Bounds FindBounds(string objName, Bounds fallback)
    {
        var go = GameObject.Find(objName);
        if (go != null)
        {
            var r = go.GetComponentInChildren<Renderer>();
            if (r != null) return r.bounds;
        }
        Debug.LogWarning("Could not find '" + objName + "' in the scene, using default size.");
        return fallback;
    }

    // Hide the old flat river (kept in the scene, just not drawn).
    static void HideOld(string objName)
    {
        var go = GameObject.Find(objName);
        if (go == null) return;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.enabled = false;
    }
}
