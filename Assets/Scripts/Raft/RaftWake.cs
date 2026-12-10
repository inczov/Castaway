using Castaway.World;
using UnityEngine;

namespace Castaway.Raft
{
    /// <summary>
    /// Procedural foam ring and V-shaped wake that sits just above the ocean
    /// around the raft. The mesh is static because the raft holds the origin;
    /// the world (and the ocean) streams past it.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class RaftWake : MonoBehaviour
    {
        [SerializeField] private Material foamMaterial;
        [SerializeField] private float innerRadius = 3.05f;
        [SerializeField] private float outerRadius = 4.4f;
        [SerializeField] private int ringSegments = 96;
        [SerializeField] private float trailLength = 20f;
        [SerializeField] private float trailWidth = 2.4f;

        private Mesh mesh;
        private Vector3[] baseVertices;

        private void Awake()
        {
            BuildMesh();
            MeshRenderer renderer = GetComponent<MeshRenderer>();
            if (foamMaterial != null)
            {
                renderer.sharedMaterial = foamMaterial;
            }
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildMesh()
        {
            MeshFilter filter = GetComponent<MeshFilter>();
            mesh = new Mesh { name = "Raft Wake" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            int ringVertexCount = (ringSegments + 1) * 2;
            int trailVertexCount = 4 * 2 * 4;
            Vector3[] vertices = new Vector3[ringVertexCount + trailVertexCount];
            Vector2[] uvs = new Vector2[vertices.Length];
            Color[] colors = new Color[vertices.Length];
            int[] triangles = new int[ringSegments * 6 + 2 * 3 * 6];

            int vertex = 0;
            for (int i = 0; i <= ringSegments; i++)
            {
                float angle = (float)i / ringSegments * Mathf.PI * 2f;
                float sin = Mathf.Sin(angle);
                float cos = Mathf.Cos(angle);
                vertices[vertex] = new Vector3(cos * innerRadius, 0f, sin * innerRadius);
                uvs[vertex] = new Vector2((float)i / ringSegments * 6f, 0f);
                colors[vertex] = new Color(1f, 1f, 1f, 0.3f);
                vertex++;
                vertices[vertex] = new Vector3(cos * outerRadius, 0f, sin * outerRadius);
                uvs[vertex] = new Vector2((float)i / ringSegments * 6f, 1f);
                colors[vertex] = new Color(1f, 1f, 1f, 0f);
                vertex++;
            }

            int triangle = 0;
            for (int i = 0; i < ringSegments; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                triangles[triangle++] = a;
                triangles[triangle++] = b;
                triangles[triangle++] = c;
                triangles[triangle++] = b;
                triangles[triangle++] = d;
                triangles[triangle++] = c;
            }

            // Two long ribbons trailing behind the raft (+Z is travel, wake is -Z).
            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? -1f : 1f;
                int start = vertex;
                for (int step = 0; step < 4; step++)
                {
                    float t = (float)step / 3f;
                    float z = Mathf.Lerp(-3.2f, -trailLength, t);
                    float width = Mathf.Lerp(1.4f, trailWidth, t);
                    float alpha = Mathf.Lerp(0.24f, 0f, t);
                    vertices[vertex] = new Vector3(sign * width * 0.45f, 0f, z);
                    uvs[vertex] = new Vector2(0f, t * 5f);
                    colors[vertex] = new Color(1f, 1f, 1f, alpha);
                    vertex++;
                    vertices[vertex] = new Vector3(sign * width, 0f, z);
                    uvs[vertex] = new Vector2(1f, t * 5f);
                    colors[vertex] = new Color(1f, 1f, 1f, 0f);
                    vertex++;
                }
                for (int step = 0; step < 3; step++)
                {
                    int a = start + step * 2;
                    int b = a + 1;
                    int c = a + 2;
                    int d = a + 3;
                    if (side == 0)
                    {
                        triangles[triangle++] = a;
                        triangles[triangle++] = b;
                        triangles[triangle++] = c;
                        triangles[triangle++] = b;
                        triangles[triangle++] = d;
                        triangles[triangle++] = c;
                    }
                    else
                    {
                        triangles[triangle++] = a;
                        triangles[triangle++] = c;
                        triangles[triangle++] = b;
                        triangles[triangle++] = b;
                        triangles[triangle++] = c;
                        triangles[triangle++] = d;
                    }
                }
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
            baseVertices = vertices;
        }

        private void LateUpdate()
        {
            if (mesh == null || baseVertices == null || WaterSurface.Instance == null)
            {
                return;
            }

            // Follow the swell: the wake is a thin sheet, so a flat plane at
            // y = 0 would be swallowed by every passing wave.
            Vector3[] vertices = mesh.vertices;
            Vector3 origin = transform.position;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 world = transform.TransformPoint(baseVertices[i]);
                float waterY = WaterSurface.Instance.SampleHeight(world);
                vertices[i] = new Vector3(baseVertices[i].x, waterY - origin.y + 0.035f, baseVertices[i].z);
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                Destroy(mesh);
            }
        }
    }
}
