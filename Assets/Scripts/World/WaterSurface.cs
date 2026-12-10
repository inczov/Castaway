using UnityEngine;

namespace Castaway.World
{
    /// <summary>
    /// Builds a radial ocean disc with exponentially increasing ring spacing:
    /// dense triangles near the raft for crisp swell silhouettes, sparse rings
    /// out at the fog line. The same Gerstner field is evaluated on the CPU so
    /// camera bob, debris and wake stay in sync with the GPU shader.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WaterSurface : MonoBehaviour
    {
        public const float WaveScale = 0.85f;

        public static WaterSurface Instance { get; private set; }

        [SerializeField] private float radius = 1200f;
        [SerializeField] private int rings = 220;
        [SerializeField] private int segments = 256;
        [SerializeField] private float innerRadius = 0.6f;
        [SerializeField] private float distribution = 4.2f;

        private Mesh mesh;

        public float Radius
        {
            get { return radius; }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildMesh();
        }

        private void BuildMesh()
        {
            MeshFilter filter = GetComponent<MeshFilter>();
            mesh = new Mesh { name = "Ocean Surface" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            int ringVertexCount = rings * segments;
            Vector3[] vertices = new Vector3[ringVertexCount + 1];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[(segments + (rings - 1) * segments) * 6];

            vertices[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);

            float denominator = Mathf.Exp(distribution) - 1f;
            for (int ring = 1; ring <= rings; ring++)
            {
                float t = (float)ring / rings;
                float r = innerRadius + (radius - innerRadius) * ((Mathf.Exp(distribution * t) - 1f) / denominator);
                for (int segment = 0; segment < segments; segment++)
                {
                    float angle = (float)segment / segments * Mathf.PI * 2f;
                    int index = 1 + (ring - 1) * segments + segment;
                    float x = Mathf.Cos(angle) * r;
                    float z = Mathf.Sin(angle) * r;
                    vertices[index] = new Vector3(x, 0f, z);
                    uvs[index] = new Vector2(x / radius * 0.5f + 0.5f, z / radius * 0.5f + 0.5f);
                }
            }

            int triangle = 0;
            for (int segment = 0; segment < segments; segment++)
            {
                int current = 1 + segment;
                int next = 1 + (segment + 1) % segments;
                triangles[triangle++] = 0;
                triangles[triangle++] = next;
                triangles[triangle++] = current;
            }

            for (int ring = 2; ring <= rings; ring++)
            {
                int innerStart = 1 + (ring - 2) * segments;
                int outerStart = 1 + (ring - 1) * segments;
                for (int segment = 0; segment < segments; segment++)
                {
                    int next = (segment + 1) % segments;
                    int a = innerStart + segment;
                    int b = innerStart + next;
                    int c = outerStart + segment;
                    int d = outerStart + next;
                    triangles[triangle++] = a;
                    triangles[triangle++] = d;
                    triangles[triangle++] = c;
                    triangles[triangle++] = a;
                    triangles[triangle++] = b;
                    triangles[triangle++] = d;
                }
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
        }

        /// <summary>World-space height of the ocean surface at a point.</summary>
        public float SampleHeight(Vector3 worldPosition)
        {
            return transform.position.y + EvaluateWaveOffset(worldPosition, Time.time).y;
        }

        public Vector3 SampleOffset(Vector3 worldPosition)
        {
            return EvaluateWaveOffset(worldPosition, Time.time);
        }

        public static Vector3 EvaluateWaveOffset(Vector3 worldPosition, float time)
        {
            Vector2 point = new Vector2(worldPosition.x, worldPosition.z);
            Vector3 offset = Vector3.zero;
            offset += Gerstner(point, new Vector2(1f, 0.35f), 0.3f, 43f, 0.72f, time);
            offset += Gerstner(point, new Vector2(-0.5f, 1f), 0.2f, 27f, 0.97f, time);
            offset += Gerstner(point, new Vector2(0.8f, -0.45f), 0.12f, 16f, 1.25f, time);
            offset += Gerstner(point, new Vector2(-0.35f, -1f), 0.07f, 9f, 1.6f, time);
            offset += Gerstner(point, new Vector2(0.95f, -0.8f), 0.05f, 6f, 1.85f, time);
            offset += Gerstner(point, new Vector2(-0.8f, 0.6f), 0.035f, 4.2f, 2.1f, time);
            return offset * WaveScale;
        }

        private static Vector3 Gerstner(Vector2 point, Vector2 direction, float amplitude, float wavelength, float speed, float time)
        {
            Vector2 dir = direction.normalized;
            float k = 2f * Mathf.PI / wavelength;
            float c = Mathf.Sqrt(9.81f / k);
            float phase = k * (Vector2.Dot(dir, point) - c * speed * time);
            float a = amplitude;
            float cos = Mathf.Cos(phase);
            float sin = Mathf.Sin(phase);
            return new Vector3(dir.x * a * cos, a * sin, dir.y * a * cos);
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                Destroy(mesh);
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
