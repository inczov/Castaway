using System.Collections.Generic;
using UnityEngine;

namespace Castaway.World
{
    /// <summary>
    /// Runtime-generated tropical island: an irregular noisy landmass with a
    /// vertex-colour blended sand/grass/rock terrain shader, a dense belt of
    /// palms, cliffs, a wreck and hand-placed set dressing on the beach.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class ProceduralIsland : MonoBehaviour
    {
        [Header("Shape")]
        [SerializeField] private float radius = 18f;
        [SerializeField] private int rings = 32;
        [SerializeField] private int segments = 80;
        [SerializeField] private float heightScale = 5f;
        [SerializeField] private float noiseScale = 0.11f;

        [Header("Materials")]
        [SerializeField] private Material terrainMaterial;

        [Header("Vegetation")]
        [SerializeField] private List<GameObject> palmPrefabs = new List<GameObject>();
        [SerializeField] private int palmCount = 14;

        [Header("Resources")]
        [SerializeField] private List<GameObject> rockPrefabs = new List<GameObject>();
        [SerializeField] private int rockCount = 8;
        [SerializeField] private GameObject cratePrefab;

        [Header("Coast")]
        [SerializeField] private List<GameObject> cliffPrefabs = new List<GameObject>();
        [SerializeField] private int cliffCount = 9;
        [SerializeField] private GameObject dockPrefab;

        [Header("Set Dressing")]
        [SerializeField] private List<GameObject> decorPrefabs = new List<GameObject>();
        [SerializeField] private int decorCount = 10;
        [SerializeField] private GameObject wreckPrefab;

        [Header("Components")]
        [SerializeField] private MeshFilter meshFilter;
        [SerializeField] private MeshRenderer meshRenderer;
        [SerializeField] private MeshCollider meshCollider;

        private float noiseOffsetX;
        private float noiseOffsetZ;
        private bool generated;
        private Transform resourcesRoot;
        private Transform decorRoot;

        public bool Explored { get; private set; }

        public float Radius
        {
            get { return radius; }
        }

        private void Awake()
        {
            if (meshFilter == null) meshFilter = GetComponent<MeshFilter>();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            if (meshCollider == null) meshCollider = GetComponent<MeshCollider>();
        }

        public void Generate(int seed)
        {
            if (generated)
            {
                return;
            }
            generated = true;

            System.Random random = new System.Random(seed);
            noiseOffsetX = (float)random.NextDouble() * 100f;
            noiseOffsetZ = (float)random.NextDouble() * 100f;

            BuildMesh();
            ScatterPalms(random);
            ScatterRocks(random);
            ScatterCliffs(random);
            ScatterDecor(random);
            PlaceDock(random);
            PlaceWreck(random);
            PlaceCrate(random);
        }

        private void BuildMesh()
        {
            int lineCount = 1 + rings * segments;
            List<Vector3> vertices = new List<Vector3>(lineCount);
            List<Vector2> uvs = new List<Vector2>(lineCount);
            List<int> triangles = new List<int>(rings * segments * 6);

            vertices.Add(new Vector3(0f, SampleHeight(0f, 0f), 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int ring = 1; ring <= rings; ring++)
            {
                float t = (float)ring / rings;
                for (int segment = 0; segment < segments; segment++)
                {
                    float angle = (float)segment / segments * Mathf.PI * 2f;
                    float edge = EdgeRadius(angle);
                    float x = Mathf.Cos(angle) * edge * t;
                    float z = Mathf.Sin(angle) * edge * t;
                    vertices.Add(new Vector3(x, SampleHeight(x, z), z));
                    uvs.Add(new Vector2(x / 12f, z / 12f));
                }
            }

            for (int segment = 0; segment < segments; segment++)
            {
                int a = 0;
                int b = 1 + segment;
                int c = 1 + (segment + 1) % segments;
                triangles.Add(a);
                triangles.Add(c);
                triangles.Add(b);
            }

            for (int ring = 1; ring < rings; ring++)
            {
                int currentStart = 1 + (ring - 1) * segments;
                int nextStart = 1 + ring * segments;
                for (int segment = 0; segment < segments; segment++)
                {
                    int next = (segment + 1) % segments;
                    int a = currentStart + segment;
                    int b = nextStart + segment;
                    int c = nextStart + next;
                    int d = currentStart + next;

                    // Same winding as the center fan (a, c, b). The previous
                    // order faced downwards, so the mesh collider treated the
                    // island top as a backface and the player fell through it.
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(b);
                    triangles.Add(a);
                    triangles.Add(d);
                    triangles.Add(c);
                }
            }

            Mesh mesh = new Mesh { name = "Procedural Island" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            Vector3[] normals = mesh.normals;
            Color[] colors = new Color[vertices.Count];
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 vertex = vertices[i];
                Vector3 normal = normals[i];
                float slope = 1f - Mathf.Clamp01(normal.y);
                float height = vertex.y;
                float variation = Mathf.PerlinNoise(
                    vertex.x * 0.32f + noiseOffsetX,
                    vertex.z * 0.32f + noiseOffsetZ);

                // A wide, bright sand apron reads as a beach from the raft;
                // the old 1.35 m cutoff painted almost the whole shore green.
                // The taller procedural hills are noticeably sloped, so the
                // old 0.2-0.52 rock ramp painted almost the whole island grey.
                // Restrict rock to genuinely steep faces and let sand + grass
                // carry the tropical silhouette.
                float sand = 1f - SmoothStep(0.3f + variation * 0.22f, 2.3f, height);
                float grass = SmoothStep(0.6f, 2.0f, height) * (1f - slope * 0.25f);
                float rock = SmoothStep(0.55f, 0.95f, slope) * 0.5f + SmoothStep(4.0f, 6.5f, height) * 0.12f;
                sand = Mathf.Max(0.03f, sand);
                grass *= 0.9f + variation * 0.3f;
                float sum = sand + grass + rock + 0.0001f;
                colors[i] = new Color(sand / sum, grass / sum, rock / sum, 1f);
            }
            mesh.colors = colors;

            meshFilter.sharedMesh = mesh;
            // Force Unity to rebuild the cooked collision mesh.
            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = mesh;
            meshCollider.enabled = true;
            meshCollider.isTrigger = false;
            meshCollider.convex = false;
            if (terrainMaterial != null)
            {
                meshRenderer.sharedMaterial = terrainMaterial;
            }
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            meshRenderer.receiveShadows = true;
        }

        private static float SmoothStep(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / Mathf.Max(0.0001f, to - from));
            return t * t * (3f - 2f * t);
        }

        private float EdgeRadius(float angle)
        {
            float n = Mathf.PerlinNoise(
                Mathf.Cos(angle) * 1.9f + noiseOffsetX * 0.1f,
                Mathf.Sin(angle) * 1.9f + noiseOffsetZ * 0.1f);
            return radius * (0.82f + 0.2f * n);
        }

        private float SampleHeight(float x, float z)
        {
            float angle = Mathf.Atan2(z, x);
            float edge = EdgeRadius(angle);
            float distance = new Vector2(x, z).magnitude;
            float t = Mathf.Clamp01(distance / Mathf.Max(0.1f, edge));

            float noise = Mathf.PerlinNoise(
                (x + noiseOffsetX) * noiseScale,
                (z + noiseOffsetZ) * noiseScale);
            float fine = Mathf.PerlinNoise(
                (x + noiseOffsetX) * noiseScale * 3.2f,
                (z + noiseOffsetZ) * noiseScale * 3.2f);

            float dome = Mathf.Pow(Mathf.Clamp01(1f - t), 1.25f);
            float hills = heightScale * dome * (0.55f + 0.45f * noise);
            float ridge = (fine - 0.5f) * 0.5f * Mathf.Clamp01(1f - t);
            float baseHeight = 0.28f + noise * 0.22f;
            float shoreDrop = SmoothStep(0.7f, 0.96f, t) * 1.15f;
            float underwater = SmoothStep(0.9f, 1f, t) * 9f;

            return baseHeight + hills + ridge - shoreDrop - underwater;
        }

        private void ScatterPalms(System.Random random)
        {
            if (palmPrefabs.Count == 0)
            {
                return;
            }
            resourcesRoot = new GameObject("Palms").transform;
            resourcesRoot.SetParent(transform, false);

            List<Vector2> used = new List<Vector2>();
            int attempts = palmCount * 20;
            int spawned = 0;
            while (spawned < palmCount && attempts-- > 0)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float t = Mathf.Lerp(0.18f, 0.62f, (float)random.NextDouble());
                float edge = EdgeRadius(angle);
                float x = Mathf.Cos(angle) * edge * t;
                float z = Mathf.Sin(angle) * edge * t;
                float y = SampleHeight(x, z);
                if (y < 0.5f || IsTooClose(used, x, z, 2.6f))
                {
                    continue;
                }
                used.Add(new Vector2(x, z));
                GameObject prefab = palmPrefabs[(int)(random.NextDouble() * palmPrefabs.Count) % palmPrefabs.Count];
                GameObject instance = Instantiate(
                    prefab,
                    transform.TransformPoint(new Vector3(x, y - 0.08f, z)),
                    Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f),
                    resourcesRoot);
                float scale = Mathf.Lerp(0.82f, 1.15f, (float)random.NextDouble());
                instance.transform.localScale = new Vector3(scale, scale, scale);
                spawned++;
            }
        }

        private void ScatterRocks(System.Random random)
        {
            if (rockPrefabs.Count == 0)
            {
                return;
            }
            Transform root = new GameObject("Rocks").transform;
            root.SetParent(transform, false);
            List<Vector2> used = new List<Vector2>();
            for (int i = 0; i < rockCount; i++)
            {
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    float t = Mathf.Lerp(0.25f, 0.9f, (float)random.NextDouble());
                    float edge = EdgeRadius(angle);
                    float x = Mathf.Cos(angle) * edge * t;
                    float z = Mathf.Sin(angle) * edge * t;
                    float y = SampleHeight(x, z);
                    if (y < 0.05f || IsTooClose(used, x, z, 1.6f))
                    {
                        continue;
                    }
                    used.Add(new Vector2(x, z));
                    GameObject prefab = rockPrefabs[(int)(random.NextDouble() * rockPrefabs.Count) % rockPrefabs.Count];
                    GameObject instance = Instantiate(
                        prefab,
                        transform.TransformPoint(new Vector3(x, y - 0.1f, z)),
                        Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f),
                        root);
                    float scale = Mathf.Lerp(0.5f, 0.95f, (float)random.NextDouble());
                    instance.transform.localScale = new Vector3(scale, scale, scale);
                    break;
                }
            }
        }

        private void ScatterDecor(System.Random random)
        {
            decorRoot = new GameObject("Set Dressing").transform;
            decorRoot.SetParent(transform, false);
            if (decorPrefabs.Count == 0)
            {
                return;
            }
            List<Vector2> used = new List<Vector2>();
            for (int i = 0; i < decorCount; i++)
            {
                for (int attempt = 0; attempt < 14; attempt++)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    float t = Mathf.Lerp(0.62f, 0.9f, (float)random.NextDouble());
                    float edge = EdgeRadius(angle);
                    float x = Mathf.Cos(angle) * edge * t;
                    float z = Mathf.Sin(angle) * edge * t;
                    float y = SampleHeight(x, z);
                    if (y < 0.12f || IsTooClose(used, x, z, 1.3f))
                    {
                        continue;
                    }
                    used.Add(new Vector2(x, z));
                    GameObject prefab = decorPrefabs[(int)(random.NextDouble() * decorPrefabs.Count) % decorPrefabs.Count];
                    GameObject instance = Instantiate(
                        prefab,
                        transform.TransformPoint(new Vector3(x, y, z)),
                        Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f),
                        decorRoot);
                    float scale = Mathf.Lerp(0.75f, 1.15f, (float)random.NextDouble());
                    instance.transform.localScale = new Vector3(scale, scale, scale);
                    break;
                }
            }
        }

        private void ScatterCliffs(System.Random random)
        {
            if (cliffPrefabs.Count == 0)
            {
                return;
            }
            Transform root = new GameObject("Cliffs").transform;
            root.SetParent(transform, false);
            List<Vector2> used = new List<Vector2>();
            for (int i = 0; i < cliffCount; i++)
            {
                for (int attempt = 0; attempt < 16; attempt++)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    float edge = EdgeRadius(angle);
                    float t = Mathf.Lerp(0.84f, 1.04f, (float)random.NextDouble());
                    float x = Mathf.Cos(angle) * edge * t;
                    float z = Mathf.Sin(angle) * edge * t;
                    if (IsTooClose(used, x, z, 3.6f))
                    {
                        continue;
                    }
                    used.Add(new Vector2(x, z));
                    float y = SampleHeight(x, z) - 1.4f;
                    GameObject prefab = cliffPrefabs[(int)(random.NextDouble() * cliffPrefabs.Count) % cliffPrefabs.Count];
                    GameObject instance = Instantiate(
                        prefab,
                        transform.TransformPoint(new Vector3(x, y, z)),
                        Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f),
                        root);
                    float scale = Mathf.Lerp(0.4f, 0.7f, (float)random.NextDouble());
                    instance.transform.localScale = new Vector3(scale, scale * Mathf.Lerp(0.9f, 1.15f, (float)random.NextDouble()), scale);
                    break;
                }
            }
        }

        private void PlaceDock(System.Random random)
        {
            if (dockPrefab == null)
            {
                return;
            }
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float edge = EdgeRadius(angle);
            float x = Mathf.Cos(angle) * edge * 0.99f;
            float z = Mathf.Sin(angle) * edge * 0.99f;
            float y = SampleHeight(x, z) + 0.25f;
            GameObject dock = Instantiate(
                dockPrefab,
                transform.TransformPoint(new Vector3(x, y, z)),
                Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f, 0f),
                decorRoot);
            dock.transform.localScale = Vector3.one * 0.82f;
        }

        private void PlaceWreck(System.Random random)
        {
            if (wreckPrefab == null)
            {
                return;
            }
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float edge = EdgeRadius(angle);
            float x = Mathf.Cos(angle) * edge * 0.76f;
            float z = Mathf.Sin(angle) * edge * 0.76f;
            Vector3 position = transform.TransformPoint(new Vector3(x, SampleHeight(x, z) - 0.3f, z));
            GameObject wreck = Instantiate(
                wreckPrefab,
                position,
                Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f, -8f),
                decorRoot);
            wreck.transform.localScale = Vector3.one * 0.6f;
        }

        private void PlaceCrate(System.Random random)
        {
            if (cratePrefab == null)
            {
                return;
            }
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float edge = EdgeRadius(angle);
            float x = Mathf.Cos(angle) * edge * 0.72f;
            float z = Mathf.Sin(angle) * edge * 0.72f;
            Vector3 position = transform.TransformPoint(new Vector3(x, SampleHeight(x, z) + 0.1f, z));
            Instantiate(cratePrefab, position, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f), decorRoot);
        }

        private static bool IsTooClose(List<Vector2> used, float x, float z, float minDistance)
        {
            float minSqr = minDistance * minDistance;
            for (int i = 0; i < used.Count; i++)
            {
                if ((used[i] - new Vector2(x, z)).sqrMagnitude < minSqr)
                {
                    return true;
                }
            }
            return false;
        }

        public Vector3 GetBoardingPoint(Vector3 from)
        {
            Vector3 localFrom = transform.InverseTransformPoint(from);
            Vector2 direction = new Vector2(localFrom.x, localFrom.z);
            if (direction.sqrMagnitude < 0.01f)
            {
                direction = Vector2.up;
            }
            direction.Normalize();
            float angle = Mathf.Atan2(direction.y, direction.x);
            float edge = EdgeRadius(angle);
            float x = direction.x * edge * 0.78f;
            float z = direction.y * edge * 0.78f;
            return transform.TransformPoint(new Vector3(x, SampleHeight(x, z) + 0.4f, z));
        }

        public void SetExplored(bool explored)
        {
            Explored = explored;
        }
    }
}
