using UnityEngine;

namespace Castaway.World
{
    /// <summary>
    /// Lightweight ambient seagull flock. Birds circle the raft at different
    /// heights with flapping wings; all geometry and materials are generated
    /// at runtime, so there are no extra assets to import.
    /// </summary>
    public class SeagullFlock : MonoBehaviour
    {
        [SerializeField] private int count = 8;
        [SerializeField] private float radius = 34f;
        [SerializeField] private float height = 18f;
        [SerializeField] private float speed = 3.2f;
        [SerializeField] private float scale = 0.5f;

        private Transform[] birds;
        private Transform[] leftWings;
        private Transform[] rightWings;
        private float[] phases;
        private float[] radii;
        private float[] heights;
        private Material birdMaterial;

        private void Start()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            birdMaterial = new Material(shader);
            birdMaterial.name = "Seagull";
            birdMaterial.color = new Color(0.86f, 0.88f, 0.88f);

            birds = new Transform[count];
            leftWings = new Transform[count];
            rightWings = new Transform[count];
            phases = new float[count];
            radii = new float[count];
            heights = new float[count];

            for (int i = 0; i < count; i++)
            {
                GameObject bird = new GameObject("Seagull " + i);
                bird.transform.SetParent(transform, false);
                birds[i] = bird.transform;
                phases[i] = Random.Range(0f, Mathf.PI * 2f);
                radii[i] = radius * Random.Range(0.65f, 1.25f);
                heights[i] = height + Random.Range(-4f, 5f);

                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body";
                body.transform.SetParent(bird.transform, false);
                body.transform.localScale = new Vector3(0.18f, 0.12f, 0.55f) * scale;
                Object.Destroy(body.GetComponent<Collider>());
                MeshRenderer bodyRenderer = body.GetComponent<MeshRenderer>();
                bodyRenderer.sharedMaterial = birdMaterial;
                bodyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                leftWings[i] = CreateWing(bird.transform, -1f);
                rightWings[i] = CreateWing(bird.transform, 1f);
            }
        }

        private Transform CreateWing(Transform parent, float side)
        {
            GameObject wing = new GameObject(side < 0f ? "Left Wing" : "Right Wing");
            wing.transform.SetParent(parent, false);
            MeshFilter filter = wing.AddComponent<MeshFilter>();
            filter.sharedMesh = CreateWingMesh();
            MeshRenderer renderer = wing.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = birdMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            wing.transform.localScale = Vector3.one * scale;
            return wing.transform;
        }

        private static Mesh CreateWingMesh()
        {
            Mesh mesh = new Mesh { name = "Gull Wing" };
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, 0.22f),
                new Vector3(0f, 0f, -0.18f),
                new Vector3(1.1f, 0.04f, 0.05f)
            };
            mesh.triangles = new[] { 0, 1, 2 };
            mesh.RecalculateNormals();
            return mesh;
        }

        private void Update()
        {
            if (birds == null)
            {
                return;
            }
            float time = Time.time;
            for (int i = 0; i < birds.Length; i++)
            {
                float angle = time * speed * (1f / Mathf.Max(1f, radii[i] * 0.1f)) + phases[i];
                float sin = Mathf.Sin(angle);
                float cos = Mathf.Cos(angle);
                Vector3 position = transform.position + new Vector3(cos * radii[i], heights[i], sin * radii[i]);
                birds[i].position = position;
                Vector3 tangent = new Vector3(-sin, 0f, cos);
                birds[i].rotation = Quaternion.LookRotation(tangent, Vector3.up);

                float flap = Mathf.Sin(time * 7.5f + phases[i]) * 38f;
                leftWings[i].localRotation = Quaternion.Euler(0f, 0f, flap - 8f);
                rightWings[i].localRotation = Quaternion.Euler(0f, 0f, -flap + 8f);
            }
        }

        private void OnDestroy()
        {
            if (birdMaterial != null)
            {
                Destroy(birdMaterial);
            }
        }
    }
}
