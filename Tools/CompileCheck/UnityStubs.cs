// Minimal UnityEngine API stubs used only to compile-check the Castaway
// scripts on a machine without a Unity installation. They are not shipped to
// Unity (this folder lives outside Assets/).
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SerializeField : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class HeaderAttribute : Attribute
    {
        public HeaderAttribute(string header) { }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TextAreaAttribute : Attribute
    {
        public TextAreaAttribute() { }
        public TextAreaAttribute(int minLines, int maxLines) { }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class RangeAttribute : Attribute
    {
        public RangeAttribute(float min, float max) { }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CreateAssetMenuAttribute : Attribute
    {
        public string fileName;
        public string menuName;
        public int order;
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class RequireComponent : Attribute
    {
        public RequireComponent(Type requiredComponent) { }
        public RequireComponent(Type requiredComponent, Type requiredComponent2) { }
        public RequireComponent(Type requiredComponent, Type requiredComponent2, Type requiredComponent3) { }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute() { }
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) { }
    }

    public enum RuntimeInitializeLoadType
    {
        AfterSceneLoad,
        BeforeSceneLoad,
        AfterAssembliesLoaded,
        BeforeSplashScreen,
        SubsystemRegistration
    }

    public class Object
    {
        public string name { get; set; }

        public static T Instantiate<T>(T original) where T : Object
        {
            return Activator.CreateInstance<T>();
        }

        public static GameObject Instantiate(GameObject original)
        {
            return new GameObject(original != null ? original.name : "Instance");
        }

        public static GameObject Instantiate(GameObject original, Transform parent)
        {
            GameObject go = Instantiate(original);
            go.transform.SetParent(parent, false);
            return go;
        }

        public static GameObject Instantiate(GameObject original, Vector3 position, Quaternion rotation)
        {
            GameObject go = Instantiate(original);
            go.transform.position = position;
            go.transform.rotation = rotation;
            return go;
        }

        public static GameObject Instantiate(GameObject original, Vector3 position, Quaternion rotation, Transform parent)
        {
            GameObject go = Instantiate(original, position, rotation);
            go.transform.SetParent(parent, true);
            return go;
        }

        public static void Destroy(Object obj) { }
        public static void Destroy(Object obj, float t) { }
        public static void DestroyImmediate(Object obj) { }
        public static void DontDestroyOnLoad(Object target) { }

        public static T FindFirstObjectByType<T>() where T : Object
        {
            return default(T);
        }

        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) where T : Object
        {
            return Array.Empty<T>();
        }

        public static bool operator ==(Object a, Object b)
        {
            return ReferenceEquals(a, b);
        }

        public static bool operator !=(Object a, Object b)
        {
            return !ReferenceEquals(a, b);
        }

        public override bool Equals(object other)
        {
            return ReferenceEquals(this, other);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public static implicit operator bool(Object exists)
        {
            return !ReferenceEquals(exists, null);
        }
    }

    public enum FindObjectsSortMode
    {
        None,
        InstanceID
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject
        {
            return Activator.CreateInstance<T>();
        }

        public static ScriptableObject CreateInstance(Type type)
        {
            return (ScriptableObject)Activator.CreateInstance(type);
        }
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform { get { return gameObject != null ? gameObject.transform : null; } }

        public T GetComponent<T>() { return default(T); }
        public T GetComponentInParent<T>() { return default(T); }
        public T GetComponentInChildren<T>() { return default(T); }
        public T GetComponentInChildren<T>(bool includeInactive) { return default(T); }
        public T[] GetComponentsInChildren<T>() { return Array.Empty<T>(); }
        public T[] GetComponentsInChildren<T>(bool includeInactive) { return Array.Empty<T>(); }
        public T[] GetComponents<T>() { return Array.Empty<T>(); }
        public T AddComponent<T>() where T : Component
        {
            T component = Activator.CreateInstance<T>();
            component.gameObject = gameObject;
            return component;
        }
    }

    public class Behaviour : Component
    {
        public bool enabled { get; set; } = true;
        public bool isActiveAndEnabled { get { return enabled; } }
    }

    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator routine) { return new Coroutine(); }
        public void StopCoroutine(Coroutine routine) { }
        public void StopAllCoroutines() { }
        public bool IsInvoking() { return false; }
        public void CancelInvoke() { }
    }

    public class Coroutine { }
    public class YieldInstruction { }
    public class WaitForSeconds : YieldInstruction { public WaitForSeconds(float seconds) { } }
    public class WaitForSecondsRealtime : YieldInstruction { public WaitForSecondsRealtime(float seconds) { } }
    public class WaitForEndOfFrame : YieldInstruction { }

    public class GameObject : Object
    {
        public Transform transform { get; private set; }
        public int layer { get; set; }
        public bool activeSelf { get; private set; }
        public string tag { get; set; }

        public GameObject()
        {
            transform = new Transform();
            transform.gameObject = this;
            activeSelf = true;
        }

        public GameObject(string name) : this()
        {
            this.name = name;
        }

        public GameObject(string name, params Type[] components) : this(name)
        {
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] == typeof(RectTransform))
                {
                    transform = new RectTransform();
                }
            }
        }

        public void SetActive(bool value) { activeSelf = value; }

        public T AddComponent<T>() where T : Component
        {
            T component = Activator.CreateInstance<T>();
            component.gameObject = this;
            return component;
        }

        public Component AddComponent(Type type)
        {
            Component component = (Component)Activator.CreateInstance(type);
            component.gameObject = this;
            return component;
        }

        public T GetComponent<T>() { return default(T); }
        public T GetComponentInParent<T>() { return default(T); }
        public T GetComponentInChildren<T>() { return default(T); }
        public T[] GetComponentsInChildren<T>() { return Array.Empty<T>(); }
        public T[] GetComponentsInChildren<T>(bool includeInactive) { return Array.Empty<T>(); }
    }

    public class Transform : Component
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion rotation { get; set; } = Quaternion.identity;
        public Quaternion localRotation { get; set; } = Quaternion.identity;
        public Vector3 localScale { get; set; } = Vector3.one;
        public Transform parent { get; set; }
        public int childCount { get { return 0; } }
        public Vector3 forward { get { return Vector3.forward; } }
        public Vector3 right { get { return Vector3.right; } }
        public Vector3 up { get { return Vector3.up; } }

        public Transform GetChild(int index) { return null; }
        public void SetParent(Transform newParent) { parent = newParent; }
        public void SetParent(Transform newParent, bool worldPositionStays) { parent = newParent; }
        public Vector3 TransformPoint(Vector3 position) { return position; }
        public Vector3 InverseTransformPoint(Vector3 position) { return position; }
        public void Rotate(float x, float y, float z, Space relativeTo) { }
        public void Rotate(Vector3 axis, float angle, Space relativeTo) { }
        public void LookAt(Transform target) { }
        public void LookAt(Vector3 worldPosition) { }
        public void Translate(Vector3 translation) { }
        public bool IsChildOf(Transform parent) { return false; }
    }

    public class RectTransform : Transform
    {
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 pivot { get; set; }
        public Vector2 offsetMin { get; set; }
        public Vector2 offsetMax { get; set; }
    }

    public struct Vector2
    {
        public float x;
        public float y;

        public Vector2(float x, float y) { this.x = x; this.y = y; }

        public static Vector2 zero { get { return new Vector2(0f, 0f); } }
        public static Vector2 one { get { return new Vector2(1f, 1f); } }
        public static Vector2 up { get { return new Vector2(0f, 1f); } }
        public static Vector2 right { get { return new Vector2(1f, 0f); } }
        public float magnitude { get { return Mathf.Sqrt(x * x + y * y); } }
        public float sqrMagnitude { get { return x * x + y * y; } }
        public Vector2 normalized { get { float m = magnitude; return m > 0f ? new Vector2(x / m, y / m) : zero; } }

        public void Normalize() { this = normalized; }

        public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); }
        public static Vector2 operator *(Vector2 a, float d) { return new Vector2(a.x * d, a.y * d); }
        public static Vector2 operator /(Vector2 a, float d) { return new Vector2(a.x / d, a.y / d); }
        public static implicit operator Vector3(Vector2 v) { return new Vector3(v.x, v.y, 0f); }
    }

    public struct Vector3
    {        public float x;
        public float y;
        public float z;

        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }

        public static Vector3 zero { get { return new Vector3(0f, 0f, 0f); } }
        public static Vector3 one { get { return new Vector3(1f, 1f, 1f); } }
        public static Vector3 up { get { return new Vector3(0f, 1f, 0f); } }
        public static Vector3 down { get { return new Vector3(0f, -1f, 0f); } }
        public static Vector3 forward { get { return new Vector3(0f, 0f, 1f); } }
        public static Vector3 back { get { return new Vector3(0f, 0f, -1f); } }
        public static Vector3 right { get { return new Vector3(1f, 0f, 0f); } }
        public static Vector3 left { get { return new Vector3(-1f, 0f, 0f); } }

        public float magnitude { get { return Mathf.Sqrt(x * x + y * y + z * z); } }
        public float sqrMagnitude { get { return x * x + y * y + z * z; } }
        public Vector3 normalized { get { float m = magnitude; return m > 0f ? new Vector3(x / m, y / m, z / m) : zero; } }

        public void Normalize() { this = normalized; }

        public static float Distance(Vector3 a, Vector3 b) { return (a - b).magnitude; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector3 ProjectOnPlane(Vector3 vector, Vector3 planeNormal)
        {
            float sqr = planeNormal.sqrMagnitude;
            if (sqr < 1e-8f) return vector;
            return vector - planeNormal * (Vector3.Dot(vector, planeNormal) / sqr);
        }
        public static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        public static Vector3 Cross(Vector3 a, Vector3 b) { return new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
        public static Vector3 ClampMagnitude(Vector3 vector, float maxLength)
        {
            float sqr = vector.sqrMagnitude;
            if (sqr > maxLength * maxLength) return vector.normalized * maxLength;
            return vector;
        }
        public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 currentVelocity, float smoothTime, float maxSpeed, float deltaTime)
        {
            return target;
        }

        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3 operator -(Vector3 a) { return new Vector3(-a.x, -a.y, -a.z); }
        public static Vector3 operator *(Vector3 a, float d) { return new Vector3(a.x * d, a.y * d, a.z * d); }
        public static Vector3 operator *(float d, Vector3 a) { return a * d; }
        public static Vector3 operator /(Vector3 a, float d) { return new Vector3(a.x / d, a.y / d, a.z / d); }
        public static bool operator ==(Vector3 a, Vector3 b) { return (a - b).sqrMagnitude < 1e-10f; }
        public static bool operator !=(Vector3 a, Vector3 b) { return !(a == b); }
        public override bool Equals(object other) { return other is Vector3 && this == (Vector3)other; }
        public override int GetHashCode() { return x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2); }
        public string ToString(string format)
        {
            return "(" + x.ToString(format) + ", " + y.ToString(format) + ", " + z.ToString(format) + ")";
        }
        public override string ToString()
        {
            return ToString("F2");
        }
    }

    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x;
        public int y;

        public Vector2Int(int x, int y) { this.x = x; this.y = y; }

        public static Vector2Int zero { get { return new Vector2Int(0, 0); } }
        public static Vector2Int up { get { return new Vector2Int(0, 1); } }
        public static Vector2Int down { get { return new Vector2Int(0, -1); } }
        public static Vector2Int left { get { return new Vector2Int(-1, 0); } }
        public static Vector2Int right { get { return new Vector2Int(1, 0); } }

        public static Vector2Int operator +(Vector2Int a, Vector2Int b) { return new Vector2Int(a.x + b.x, a.y + b.y); }
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) { return new Vector2Int(a.x - b.x, a.y - b.y); }
        public static bool operator ==(Vector2Int a, Vector2Int b) { return a.x == b.x && a.y == b.y; }
        public static bool operator !=(Vector2Int a, Vector2Int b) { return !(a == b); }
        public bool Equals(Vector2Int other) { return this == other; }
        public override bool Equals(object obj) { return obj is Vector2Int && Equals((Vector2Int)obj); }
        public override int GetHashCode() { return x * 397 ^ y; }
        public override string ToString() { return "(" + x + ", " + y + ")"; }
    }

    public struct Quaternion
    {
        public float x, y, z, w;

        public static Quaternion identity { get { return new Quaternion { w = 1f }; } }

        public static Quaternion Euler(float x, float y, float z) { return identity; }
        public static Quaternion Euler(Vector3 euler) { return identity; }
        public static Quaternion LookRotation(Vector3 forward) { return identity; }
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards) { return identity; }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return identity; }
        public static Quaternion Lerp(Quaternion a, Quaternion b, float t) { return identity; }

        public static Quaternion operator *(Quaternion a, Quaternion b) { return identity; }
        public static Vector3 operator *(Quaternion rotation, Vector3 point) { return point; }
    }

    public struct Color
    {        public float r, g, b, a;

        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1f; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }

        public static Color white { get { return new Color(1f, 1f, 1f, 1f); } }
        public static Color black { get { return new Color(0f, 0f, 0f, 1f); } }
        public static Color clear { get { return new Color(0f, 0f, 0f, 0f); } }
        public static Color red { get { return new Color(1f, 0f, 0f, 1f); } }
        public static Color green { get { return new Color(0f, 1f, 0f, 1f); } }

        public static Color Lerp(Color a, Color b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        }
    }

    public static class Mathf
    {
        public const float PI = 3.14159265f;
        public const float Infinity = float.PositiveInfinity;
        public const float Epsilon = 1e-5f;
        public const float Deg2Rad = PI / 180f;
        public const float Rad2Deg = 180f / PI;

        public static float Clamp01(float value) { return value < 0f ? 0f : value > 1f ? 1f : value; }
        public static float Clamp(float value, float min, float max) { return value < min ? min : value > max ? max : value; }
        public static int Clamp(int value, int min, int max) { return value < min ? min : value > max ? max : value; }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static float Max(params float[] values)
        {
            float result = float.MinValue;
            for (int i = 0; i < values.Length; i++) if (values[i] > result) result = values[i];
            return result;
        }
        public static int Max(int a, int b) { return a > b ? a : b; }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static int Min(int a, int b) { return a < b ? a : b; }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }
        public static float Abs(float value) { return Math.Abs(value); }
        public static int Abs(int value) { return Math.Abs(value); }
        public static float Sin(float f) { return (float)Math.Sin(f); }
        public static float Cos(float f) { return (float)Math.Cos(f); }
        public static float Sqrt(float f) { return (float)Math.Sqrt(f); }
        public static float Pow(float f, float p) { return (float)Math.Pow(f, p); }
        public static int RoundToInt(float f) { return (int)Math.Round(f); }
        public static int FloorToInt(float f) { return (int)Math.Floor(f); }
        public static int CeilToInt(float f) { return (int)Math.Ceiling(f); }
        public static float Repeat(float t, float length) { return t - (float)Math.Floor(t / length) * length; }
        public static float PerlinNoise(float x, float y) { return (float)((Math.Sin(x * 12.9898 + y * 78.233) * 43758.5453) % 1.0); }
        public static float Sign(float f) { return f >= 0f ? 1f : -1f; }
        public static bool Approximately(float a, float b) { return Math.Abs(b - a) < 1e-6f; }
    }

    public static class Random
    {
        private static System.Random rng = new System.Random();
        public static float value { get { return (float)rng.NextDouble(); } }
        public static int Range(int min, int max) { return rng.Next(min, max); }
        public static float Range(float min, float max) { return min + (float)rng.NextDouble() * (max - min); }
    }

    public static class Debug
    {
        public static void Log(object message) { }
        public static void LogWarning(object message) { }
        public static void LogError(object message) { }
    }

    public static class Time
    {
        public static float deltaTime { get; set; }
        public static float unscaledDeltaTime { get; set; }
        public static float time { get; set; }
        public static float timeScale { get; set; } = 1f;
    }

    public enum KeyCode
    {
        None, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,
        Escape, Tab, E, B, C, F, R, F5, F9, LeftShift, Space
    }

    public static class Input
    {
        public static Vector3 mousePosition { get; set; }
        public static Vector2 mouseScrollDelta { get; set; }
        public static float GetAxisRaw(string axisName) { return 0f; }
        public static bool GetKey(KeyCode key) { return false; }
        public static bool GetKeyDown(KeyCode key) { return false; }
        public static bool GetMouseButtonDown(int button) { return false; }
        public static bool GetMouseButton(int button) { return false; }
    }

    public static class Application
    {
        public static string persistentDataPath { get { return System.IO.Path.GetTempPath(); } }
        public static string dataPath { get { return "Assets"; } }
        public static bool isBatchMode { get { return false; } }
        public static int targetFrameRate { get; set; }
        public static event Action<string, string, LogType> logMessageReceived;
        public static void Quit() { }
        public static void Quit(int exitCode) { }
    }

    public enum LogType
    {
        Error,
        Assert,
        Warning,
        Log,
        Exception
    }

    public static class JsonUtility
    {
        public static string ToJson(object obj) { return "{}"; }
        public static string ToJson(object obj, bool prettyPrint) { return "{}"; }
        public static T FromJson<T>(string json) { return default(T); }
    }

    public class Material : Object
    {
        public Material() { }
        public Material(Shader shader) { this.shader = shader; }
        public Material(Material source) { }
        public Color color { get; set; }
        public Shader shader { get; set; }
        public int renderQueue { get; set; }
        public void SetFloat(string name, float value) { }
        public void SetColor(string name, Color value) { }
        public void SetTexture(string name, Texture texture) { }
        public void SetTextureScale(string name, Vector2 scale) { }
        public void SetOverrideTag(string tag, string value) { }
        public bool HasProperty(string name) { return true; }
        public void EnableKeyword(string keyword) { }
        public void DisableKeyword(string keyword) { }
        public float GetFloat(string name) { return 0f; }
    }

    public class Shader : Object
    {
        public static Shader Find(string name) { return new Shader(); }
    }

    public class Texture : Object { }

    public enum TextureFormat
    {
        Alpha8,
        RGB24,
        RGBA32,
        ARGB32
    }

    public class Texture2D : Texture
    {
        public int width { get; private set; }
        public int height { get; private set; }

        public Texture2D(int width, int height) { this.width = width; this.height = height; }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain)
        {
            this.width = width;
            this.height = height;
        }

        public void SetPixel(int x, int y, Color color) { }
        public void SetPixels(Color[] colors) { }
        public void Apply() { }
        public void ReadPixels(Rect source, int destX, int destY) { }
        public byte[] EncodeToPNG() { return Array.Empty<byte>(); }
    }

    public class Sprite : Object
    {
        public Vector4 border { get; set; }
    }

    public class Renderer : Component
    {
        public Material material { get; set; }
        public Material[] materials { get; set; }
        public Material sharedMaterial { get; set; }
        public Material[] sharedMaterials { get; set; }
        public bool enabled { get; set; } = true;
    }

    public class MeshRenderer : Renderer { }

    public class Mesh : Object
    {
        public Rendering.IndexFormat indexFormat { get; set; }
        public int subMeshCount { get; set; }
        public Vector3[] vertices { get; set; }
        public int[] triangles { get; set; }
        public Vector2[] uv { get; set; }

        public void MarkDynamic() { }
        public void SetVertices(List<Vector3> values) { }
        public void SetUVs(int channel, List<Vector2> uvs) { }
        public void SetTriangles(List<int> triangles, int submesh) { }
        public void RecalculateNormals() { }
        public void RecalculateBounds() { }
    }

    public class MeshFilter : Component
    {
        public Mesh mesh { get; set; }
        public Mesh sharedMesh { get; set; }
    }

    public class Collider : Component
    {
        public bool enabled { get; set; } = true;
        public bool isTrigger { get; set; }
    }

    public class BoxCollider : Collider
    {
        public Vector3 center { get; set; }
        public Vector3 size { get; set; }
    }

    public class SphereCollider : Collider
    {
        public Vector3 center { get; set; }
        public float radius { get; set; }
    }

    public class CapsuleCollider : Collider
    {
        public Vector3 center { get; set; }
        public float radius { get; set; }
        public float height { get; set; }
        public int direction { get; set; }
    }

    public class MeshCollider : Collider
    {
        public Mesh sharedMesh { get; set; }
        public bool convex { get; set; }
    }

    public class CharacterController : Collider
    {
        public bool isGrounded { get; set; }
        public Vector3 center { get; set; }
        public float radius { get; set; }
        public float height { get; set; }
        public void Move(Vector3 motion) { }
    }

    public struct Ray
    {
        public Vector3 origin;
        public Vector3 direction;
        public Ray(Vector3 origin, Vector3 direction) { this.origin = origin; this.direction = direction; }
        public Vector3 GetPoint(float distance) { return origin + direction * distance; }
    }

    public struct RaycastHit
    {
        public Vector3 point;
        public Collider collider;
        public Transform transform;
        public float distance;
    }

    public enum QueryTriggerInteraction
    {
        UseGlobal,
        Ignore,
        Collide
    }

    public static class Physics
    {
        public static bool Raycast(Ray ray, out RaycastHit hitInfo, float maxDistance, int layerMask, QueryTriggerInteraction queryTriggerInteraction)
        {
            hitInfo = default(RaycastHit);
            return false;
        }
        public static bool Raycast(Ray ray, out RaycastHit hitInfo, float maxDistance)
        {
            return Raycast(ray, out hitInfo, maxDistance, -1, QueryTriggerInteraction.UseGlobal);
        }
        public static Collider[] OverlapSphere(Vector3 position, float radius)
        {
            return Array.Empty<Collider>();
        }
        public static int RaycastNonAlloc(Ray ray, RaycastHit[] results, float maxDistance, int layerMask, QueryTriggerInteraction queryTriggerInteraction)
        {
            return 0;
        }
    }

    public struct Plane
    {
        public Vector3 normal;
        public float distance;
        public Plane(Vector3 normal, Vector3 point) { this.normal = normal; distance = -Vector3.Dot(normal, point); }
        public bool Raycast(Ray ray, out float enter)
        {
            enter = 0f;
            float denominator = Vector3.Dot(normal, ray.direction);
            if (Math.Abs(denominator) < 1e-6f) return false;
            enter = -(Vector3.Dot(normal, ray.origin) + distance) / denominator;
            return enter > 0f;
        }
    }

    public class Camera : Behaviour
    {
        public static Camera main { get { return null; } }
        public RenderTexture targetTexture { get; set; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public float fieldOfView { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public bool allowHDR { get; set; }
        public Ray ScreenPointToRay(Vector3 position) { return new Ray(position, Vector3.forward); }
        public void Render() { }
    }

    public class RenderTexture : Texture
    {
        public static RenderTexture active { get; set; }
        public RenderTexture(int width, int height, int depth) { }
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
    }

    public enum CameraClearFlags
    {
        Skybox,
        SolidColor,
        Depth,
        Nothing
    }

    public class AudioListener : Behaviour { }

    public class Light : Behaviour
    {
        public float intensity { get; set; }
        public float range { get; set; }
        public Color color { get; set; }
        public LightType type { get; set; }
        public LightShadows shadows { get; set; }
        public float shadowStrength { get; set; }
    }

    public enum LightType { Spot, Directional, Point, Rectangle }
    public enum LightShadows { None, Hard, Soft }

    public class ParticleSystem : Component
    {
        public bool isPlaying { get; private set; }
        public void Play() { isPlaying = true; }
        public void Stop() { isPlaying = false; }
        public void Stop(bool withChildren, ParticleSystemStopBehavior stopBehavior) { isPlaying = false; }
    }

    public enum ParticleSystemStopBehavior
    {
        StopEmittingAndClear,
        StopEmitting
    }

    public enum FogMode { Linear, Exponential, ExponentialSquared }

    public static class RenderSettings
    {
        public static bool fog { get; set; }
        public static FogMode fogMode { get; set; }
        public static Color fogColor { get; set; }
        public static float fogDensity { get; set; }
        public static Color ambientLight { get; set; }
        public static Rendering.AmbientMode ambientMode { get; set; }
        public static Material skybox { get; set; }
        public static Light sun { get; set; }
    }

    public enum FilterMode
    {
        Point,
        Bilinear,
        Trilinear
    }

    public enum CursorLockMode { None, Locked, Confined }

    public static class Cursor
    {
        public static CursorLockMode lockState { get; set; }
        public static bool visible { get; set; }
    }

    public enum Space { World, Self }

    public static class Resources
    {
        public static T GetBuiltinResource<T>(string path) where T : Object { return default(T); }
        public static T Load<T>(string path) where T : Object { return default(T); }
    }

    public class CanvasGroup : Behaviour
    {
        public float alpha { get; set; } = 1f;
        public bool interactable { get; set; } = true;
        public bool blocksRaycasts { get; set; } = true;
    }

    public class Canvas : Behaviour
    {
        public RenderMode renderMode { get; set; }
        public int sortingOrder { get; set; }
    }

    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }

    public class Font : Object
    {
        public static Font CreateDynamicFontFromOSFont(string fontname, int size) { return new Font(); }
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Vector4 zero { get { return new Vector4(0f, 0f, 0f, 0f); } }
    }

    public enum ColorSpace
    {
        Gamma,
        Linear
    }

    public static class QualitySettings
    {
        public static Rendering.RenderPipelineAsset renderPipeline { get; set; }
        public static int vSyncCount { get; set; }
    }

    public static class Screen
    {
        public static int width { get { return 1920; } }
        public static int height { get { return 1080; } }
    }
}

namespace UnityEngine.Rendering
{
    public enum IndexFormat
    {
        UInt16,
        UInt32
    }

    public enum BlendMode
    {
        Zero, One, DstColor, SrcColor, OneMinusDstColor, SrcAlpha,
        OneMinusSrcColor, DstAlpha, OneMinusDstAlpha, SrcAlphaSaturate, OneMinusSrcAlpha
    }

    public enum RenderQueue
    {
        Background = 1000,
        Geometry = 2000,
        AlphaTest = 2450,
        GeometryLast = 2500,
        Transparent = 3000,
        Overlay = 4000
    }

    public enum AmbientMode
    {
        Skybox,
        Trilight,
        Flat,
        Custom
    }

    public abstract class RenderPipelineAsset : ScriptableObject { }

    public static class GraphicsSettings
    {
        public static RenderPipelineAsset defaultRenderPipeline { get; set; }
    }
}

namespace UnityEngine.UI
{
    public class Graphic : Behaviour
    {
        public Color color { get; set; } = Color.white;
        public bool raycastTarget { get; set; } = true;
    }

    public class Image : Graphic
    {
        public Sprite sprite { get; set; }
        public float fillAmount { get; set; }
        public Image.Type type { get; set; }
        public Image.FillMethod fillMethod { get; set; }
        public bool preserveAspect { get; set; }

        public enum Type { Simple, Sliced, Tiled, Filled }
        public enum FillMethod { Horizontal, Vertical, Radial90, Radial180, Radial360 }
    }

    public class Text : Graphic
    {
        public string text { get; set; }
        public Font font { get; set; }
        public int fontSize { get; set; }
        public TextAnchor alignment { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
    }

    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }

    public enum TextAnchor
    {
        UpperLeft, UpperCenter, UpperRight,
        MiddleLeft, MiddleCenter, MiddleRight,
        LowerLeft, LowerCenter, LowerRight
    }

    public class Button : Behaviour
    {
        public class ButtonClickedEvent : UnityEngine.Events.UnityEvent { }
        public ButtonClickedEvent onClick { get; } = new ButtonClickedEvent();
        public bool interactable { get; set; } = true;
        public Graphic targetGraphic { get; set; }
    }

    public class CanvasScaler : Behaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public ScaleMode uiScaleMode { get; set; }
        public Vector2 referenceResolution { get; set; }
        public float matchWidthOrHeight { get; set; }
    }

    public class GraphicRaycaster : Behaviour { }

    public class LayoutElement : Behaviour
    {
        public float preferredWidth { get; set; }
        public float preferredHeight { get; set; }
        public float minHeight { get; set; }
    }

    public class VerticalLayoutGroup : Behaviour
    {
        public float spacing { get; set; }
        public RectOffset padding { get; set; }
        public bool childForceExpandHeight { get; set; }
        public bool childControlHeight { get; set; }
    }

    public class HorizontalLayoutGroup : Behaviour
    {
        public float spacing { get; set; }
        public RectOffset padding { get; set; }
    }

    public class GridLayoutGroup : Behaviour
    {
        public Vector2 cellSize { get; set; }
        public Vector2 spacing { get; set; }
        public int constraintCount { get; set; }
        public Constraint constraint { get; set; }
        public enum Constraint { Flexible, FixedColumnCount, FixedRowCount }
    }

    public class ContentSizeFitter : Behaviour
    {
        public enum FitMode { Unconstrained, MinSize, PreferredSize }
        public FitMode verticalFit { get; set; }
        public FitMode horizontalFit { get; set; }
    }

    public class RectOffset
    {
        public RectOffset() { }
        public RectOffset(int left, int right, int top, int bottom) { }
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        public string name { get; set; }
        public string path { get; set; }
    }
}

namespace UnityEngine.Events
{
    public class UnityEvent
    {
        public void AddListener(UnityAction call) { }
        public void RemoveListener(UnityAction call) { }
        public void RemoveAllListeners() { }
        public void Invoke() { }
    }

    public delegate void UnityAction();
}

namespace UnityEngine.EventSystems
{
    public class EventSystem : MonoBehaviour
    {
        public static EventSystem current { get; set; }
        public bool IsPointerOverGameObject() { return false; }
    }

    public class StandaloneInputModule : MonoBehaviour { }
}
