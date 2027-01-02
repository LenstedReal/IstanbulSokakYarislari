// CI-only compile stubs: UnityEngine object model, components, rendering, audio, input, application services.
#pragma warning disable 0660, 0661, 0067, 0649, 0169, 0414, 0108, 0114, 0626, 1591
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public class Object
    {
        public string name { get => throw null; set { } }
        public HideFlags hideFlags { get => throw null; set { } }
        public int GetInstanceID() => throw null;
        public EntityId GetEntityId() => throw null;
        public override string ToString() => throw null;
        public override bool Equals(object other) => throw null;
        public override int GetHashCode() => throw null;
        public static implicit operator bool(Object exists) => throw null;
        public static bool operator ==(Object x, Object y) => throw null;
        public static bool operator !=(Object x, Object y) => throw null;
        public static void Destroy(Object obj) { }
        public static void Destroy(Object obj, float t) { }
        public static void DestroyImmediate(Object obj) { }
        public static void DestroyImmediate(Object obj, bool allowDestroyingAssets) { }
        public static void DontDestroyOnLoad(Object target) { }
        public static Object Instantiate(Object original) => throw null;
        public static Object Instantiate(Object original, Transform parent) => throw null;
        public static Object Instantiate(Object original, Transform parent, bool instantiateInWorldSpace) => throw null;
        public static Object Instantiate(Object original, Vector3 position, Quaternion rotation) => throw null;
        public static Object Instantiate(Object original, Vector3 position, Quaternion rotation, Transform parent) => throw null;
        public static T Instantiate<T>(T original) where T : Object => throw null;
        public static T Instantiate<T>(T original, Transform parent) where T : Object => throw null;
        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object => throw null;
        public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation) where T : Object => throw null;
        public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation, Transform parent) where T : Object => throw null;
        public static T FindObjectOfType<T>() where T : Object => throw null;
        public static T FindObjectOfType<T>(bool includeInactive) where T : Object => throw null;
        public static T[] FindObjectsOfType<T>() where T : Object => throw null;
        public static T[] FindObjectsOfType<T>(bool includeInactive) where T : Object => throw null;
        public static Object FindObjectOfType(Type type) => throw null;
        public static T FindAnyObjectByType<T>() where T : Object => throw null;
        public static T FindAnyObjectByType<T>(FindObjectsInactive findObjectsInactive) where T : Object => throw null;
        public static Object FindAnyObjectByType(Type type) => throw null;
        public static T FindFirstObjectByType<T>() where T : Object => throw null;
        public static T FindFirstObjectByType<T>(FindObjectsInactive findObjectsInactive) where T : Object => throw null;
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) where T : Object => throw null;
        public static T[] FindObjectsByType<T>(FindObjectsInactive findObjectsInactive, FindObjectsSortMode sortMode) where T : Object => throw null;
    }

    public struct EntityId { }

    public class Component : Object
    {
        public Transform transform => throw null;
        public GameObject gameObject => throw null;
        public string tag { get => throw null; set { } }
        public bool CompareTag(string tag) => throw null;
        public Component GetComponent(Type type) => throw null;
        public Component GetComponent(string type) => throw null;
        public T GetComponent<T>() => throw null;
        public bool TryGetComponent<T>(out T component) => throw null;
        public bool TryGetComponent(Type type, out Component component) => throw null;
        public Component GetComponentInChildren(Type t) => throw null;
        public Component GetComponentInChildren(Type t, bool includeInactive) => throw null;
        public T GetComponentInChildren<T>() => throw null;
        public T GetComponentInChildren<T>(bool includeInactive) => throw null;
        public Component GetComponentInParent(Type t) => throw null;
        public T GetComponentInParent<T>() => throw null;
        public T GetComponentInParent<T>(bool includeInactive) => throw null;
        public Component[] GetComponents(Type type) => throw null;
        public T[] GetComponents<T>() => throw null;
        public void GetComponents<T>(List<T> results) { }
        public Component[] GetComponentsInChildren(Type t) => throw null;
        public Component[] GetComponentsInChildren(Type t, bool includeInactive) => throw null;
        public T[] GetComponentsInChildren<T>() => throw null;
        public T[] GetComponentsInChildren<T>(bool includeInactive) => throw null;
        public void GetComponentsInChildren<T>(List<T> results) { }
        public void GetComponentsInChildren<T>(bool includeInactive, List<T> result) { }
        public T[] GetComponentsInParent<T>() => throw null;
        public T[] GetComponentsInParent<T>(bool includeInactive) => throw null;
        public void SendMessage(string methodName) { }
        public void SendMessage(string methodName, object value) { }
        public void BroadcastMessage(string methodName) { }
    }

    public class Behaviour : Component
    {
        public bool enabled { get => throw null; set { } }
        public bool isActiveAndEnabled => throw null;
    }

    public class YieldInstruction { }
    public sealed class Coroutine : YieldInstruction { }
    public sealed class WaitForSeconds : YieldInstruction { public WaitForSeconds(float seconds) { } }
    public sealed class WaitForEndOfFrame : YieldInstruction { }
    public sealed class WaitForFixedUpdate : YieldInstruction { }
    public abstract class CustomYieldInstruction : IEnumerator
    {
        public abstract bool keepWaiting { get; }
        public object Current => throw null;
        public bool MoveNext() => throw null;
        public virtual void Reset() { }
    }
    public class WaitForSecondsRealtime : CustomYieldInstruction
    {
        public WaitForSecondsRealtime(float time) { }
        public float waitTime { get => throw null; set { } }
        public override bool keepWaiting => throw null;
        public override void Reset() { }
    }
    public sealed class WaitUntil : CustomYieldInstruction { public WaitUntil(Func<bool> predicate) { } public override bool keepWaiting => throw null; }
    public sealed class WaitWhile : CustomYieldInstruction { public WaitWhile(Func<bool> predicate) { } public override bool keepWaiting => throw null; }
    public class AsyncOperation : YieldInstruction
    {
        public bool isDone => throw null;
        public float progress => throw null;
        public int priority { get => throw null; set { } }
        public bool allowSceneActivation { get => throw null; set { } }
        public event Action<AsyncOperation> completed { add { } remove { } }
    }
    public class ResourceRequest : AsyncOperation { public Object asset => throw null; }

    public class MonoBehaviour : Behaviour
    {
        public bool useGUILayout { get => throw null; set { } }
        public bool runInEditMode { get => throw null; set { } }
        public System.Threading.CancellationToken destroyCancellationToken => throw null;
        public Coroutine StartCoroutine(IEnumerator routine) => throw null;
        public Coroutine StartCoroutine(string methodName) => throw null;
        public Coroutine StartCoroutine(string methodName, object value) => throw null;
        public void StopCoroutine(IEnumerator routine) { }
        public void StopCoroutine(Coroutine routine) { }
        public void StopCoroutine(string methodName) { }
        public void StopAllCoroutines() { }
        public void Invoke(string methodName, float time) { }
        public void InvokeRepeating(string methodName, float time, float repeatRate) { }
        public void CancelInvoke() { }
        public void CancelInvoke(string methodName) { }
        public bool IsInvoking() => throw null;
        public bool IsInvoking(string methodName) => throw null;
        public static void print(object message) { }
    }

    public sealed class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public GameObject(string name, params Type[] components) { }
        public Transform transform => throw null;
        public int layer { get => throw null; set { } }
        public string tag { get => throw null; set { } }
        public bool activeSelf => throw null;
        public bool activeInHierarchy => throw null;
        public bool isStatic { get => throw null; set { } }
        public SceneManagement.Scene scene => throw null;
        public GameObject gameObject => throw null;
        public void SetActive(bool value) { }
        public bool CompareTag(string tag) => throw null;
        public T AddComponent<T>() where T : Component => throw null;
        public Component AddComponent(Type componentType) => throw null;
        public Component GetComponent(Type type) => throw null;
        public Component GetComponent(string type) => throw null;
        public T GetComponent<T>() => throw null;
        public bool TryGetComponent<T>(out T component) => throw null;
        public Component GetComponentInChildren(Type type) => throw null;
        public Component GetComponentInChildren(Type type, bool includeInactive) => throw null;
        public T GetComponentInChildren<T>() => throw null;
        public T GetComponentInChildren<T>(bool includeInactive) => throw null;
        public Component GetComponentInParent(Type type) => throw null;
        public T GetComponentInParent<T>() => throw null;
        public T GetComponentInParent<T>(bool includeInactive) => throw null;
        public Component[] GetComponents(Type type) => throw null;
        public T[] GetComponents<T>() => throw null;
        public void GetComponents<T>(List<T> results) { }
        public T[] GetComponentsInChildren<T>() => throw null;
        public T[] GetComponentsInChildren<T>(bool includeInactive) => throw null;
        public void GetComponentsInChildren<T>(List<T> results) { }
        public void GetComponentsInChildren<T>(bool includeInactive, List<T> results) { }
        public T[] GetComponentsInParent<T>() => throw null;
        public T[] GetComponentsInParent<T>(bool includeInactive) => throw null;
        public void SendMessage(string methodName) { }
        public void SendMessage(string methodName, object value) { }
        public void BroadcastMessage(string methodName) { }
        public static GameObject CreatePrimitive(PrimitiveType type) => throw null;
        public static GameObject Find(string name) => throw null;
        public static GameObject FindWithTag(string tag) => throw null;
        public static GameObject FindGameObjectWithTag(string tag) => throw null;
        public static GameObject[] FindGameObjectsWithTag(string tag) => throw null;
    }

    public class Transform : Component, IEnumerable
    {
        protected Transform() { }
        public Vector3 position { get => throw null; set { } }
        public Vector3 localPosition { get => throw null; set { } }
        public Vector3 eulerAngles { get => throw null; set { } }
        public Vector3 localEulerAngles { get => throw null; set { } }
        public Quaternion rotation { get => throw null; set { } }
        public Quaternion localRotation { get => throw null; set { } }
        public Vector3 localScale { get => throw null; set { } }
        public Vector3 lossyScale => throw null;
        public Vector3 right { get => throw null; set { } }
        public Vector3 up { get => throw null; set { } }
        public Vector3 forward { get => throw null; set { } }
        public Transform parent { get => throw null; set { } }
        public Transform root => throw null;
        public int childCount => throw null;
        public int hierarchyCount => throw null;
        public bool hasChanged { get => throw null; set { } }
        public Matrix4x4 worldToLocalMatrix => throw null;
        public Matrix4x4 localToWorldMatrix => throw null;
        public void SetParent(Transform p) { }
        public void SetParent(Transform parent, bool worldPositionStays) { }
        public void SetPositionAndRotation(Vector3 position, Quaternion rotation) { }
        public void SetLocalPositionAndRotation(Vector3 localPosition, Quaternion localRotation) { }
        public void GetPositionAndRotation(out Vector3 position, out Quaternion rotation) => throw null;
        public void GetLocalPositionAndRotation(out Vector3 localPosition, out Quaternion localRotation) => throw null;
        public void Translate(Vector3 translation) { }
        public void Translate(Vector3 translation, Space relativeTo) { }
        public void Translate(Vector3 translation, Transform relativeTo) { }
        public void Translate(float x, float y, float z) { }
        public void Translate(float x, float y, float z, Space relativeTo) { }
        public void Rotate(Vector3 eulers) { }
        public void Rotate(Vector3 eulers, Space relativeTo) { }
        public void Rotate(float xAngle, float yAngle, float zAngle) { }
        public void Rotate(float xAngle, float yAngle, float zAngle, Space relativeTo) { }
        public void Rotate(Vector3 axis, float angle) { }
        public void Rotate(Vector3 axis, float angle, Space relativeTo) { }
        public void RotateAround(Vector3 point, Vector3 axis, float angle) { }
        public void LookAt(Transform target) { }
        public void LookAt(Transform target, Vector3 worldUp) { }
        public void LookAt(Vector3 worldPosition) { }
        public void LookAt(Vector3 worldPosition, Vector3 worldUp) { }
        public Vector3 TransformPoint(Vector3 position) => throw null;
        public Vector3 TransformPoint(float x, float y, float z) => throw null;
        public Vector3 InverseTransformPoint(Vector3 position) => throw null;
        public Vector3 InverseTransformPoint(float x, float y, float z) => throw null;
        public Vector3 TransformDirection(Vector3 direction) => throw null;
        public Vector3 TransformDirection(float x, float y, float z) => throw null;
        public Vector3 InverseTransformDirection(Vector3 direction) => throw null;
        public Vector3 TransformVector(Vector3 vector) => throw null;
        public Vector3 InverseTransformVector(Vector3 vector) => throw null;
        public Transform Find(string n) => throw null;
        public Transform GetChild(int index) => throw null;
        public void DetachChildren() { }
        public void SetAsFirstSibling() { }
        public void SetAsLastSibling() { }
        public void SetSiblingIndex(int index) { }
        public int GetSiblingIndex() => throw null;
        public bool IsChildOf(Transform parent) => throw null;
        public IEnumerator GetEnumerator() => throw null;
    }

    public sealed class RectTransform : Transform
    {
        public enum Edge { Left = 0, Right = 1, Top = 2, Bottom = 3 }
        public enum Axis { Horizontal = 0, Vertical = 1 }
        public Rect rect => throw null;
        public Vector2 anchorMin { get => throw null; set { } }
        public Vector2 anchorMax { get => throw null; set { } }
        public Vector2 anchoredPosition { get => throw null; set { } }
        public Vector3 anchoredPosition3D { get => throw null; set { } }
        public Vector2 sizeDelta { get => throw null; set { } }
        public Vector2 pivot { get => throw null; set { } }
        public Vector2 offsetMin { get => throw null; set { } }
        public Vector2 offsetMax { get => throw null; set { } }
        public void ForceUpdateRectTransforms() { }
        public void GetLocalCorners(Vector3[] fourCornersArray) { }
        public void GetWorldCorners(Vector3[] fourCornersArray) { }
        public void SetInsetAndSizeFromParentEdge(Edge edge, float inset, float size) { }
        public void SetSizeWithCurrentAnchors(Axis axis, float size) { }
    }

    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screenPoint, Camera cam, out Vector2 localPoint) => throw null;
        public static bool ScreenPointToWorldPointInRectangle(RectTransform rect, Vector2 screenPoint, Camera cam, out Vector3 worldPoint) => throw null;
        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint) => throw null;
        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint, Camera cam) => throw null;
        public static Vector2 WorldToScreenPoint(Camera cam, Vector3 worldPoint) => throw null;
    }

    // ---- assets ----
    public class Shader : Object
    {
        public static Shader Find(string name) => throw null;
        public static int PropertyToID(string name) => throw null;
        public bool isSupported => throw null;
        public int maximumLOD { get => throw null; set { } }
        public static int globalMaximumLOD { get => throw null; set { } }
        public int renderQueue => throw null;
        public int passCount => throw null;
        public static void EnableKeyword(string keyword) { }
        public static void DisableKeyword(string keyword) { }
        public static bool IsKeywordEnabled(string keyword) => throw null;
        public static void WarmupAllShaders() { }
        public static void SetGlobalFloat(string name, float value) { }
        public static void SetGlobalFloat(int nameID, float value) { }
        public static void SetGlobalInt(string name, int value) { }
        public static void SetGlobalInt(int nameID, int value) { }
        public static void SetGlobalInteger(string name, int value) { }
        public static void SetGlobalVector(string name, Vector4 value) { }
        public static void SetGlobalVector(int nameID, Vector4 value) { }
        public static void SetGlobalColor(string name, Color value) { }
        public static void SetGlobalColor(int nameID, Color value) { }
        public static void SetGlobalTexture(string name, Texture value) { }
        public static void SetGlobalTexture(int nameID, Texture value) { }
        public static void SetGlobalMatrix(string name, Matrix4x4 value) { }
        public static void SetGlobalMatrix(int nameID, Matrix4x4 value) { }
        public static void SetGlobalFloatArray(string name, float[] values) { }
        public static void SetGlobalVectorArray(string name, Vector4[] values) { }
        public static float GetGlobalFloat(string name) => throw null;
        public static Vector4 GetGlobalVector(string name) => throw null;
        public static Color GetGlobalColor(string name) => throw null;
        public static Texture GetGlobalTexture(string name) => throw null;
    }

    public class Material : Object
    {
        public Material(Shader shader) { }
        public Material(Material source) { }
        public Shader shader { get => throw null; set { } }
        public Color color { get => throw null; set { } }
        public Texture mainTexture { get => throw null; set { } }
        public Vector2 mainTextureOffset { get => throw null; set { } }
        public Vector2 mainTextureScale { get => throw null; set { } }
        public int renderQueue { get => throw null; set { } }
        public int passCount => throw null;
        public bool enableInstancing { get => throw null; set { } }
        public bool doubleSidedGI { get => throw null; set { } }
        public string[] shaderKeywords { get => throw null; set { } }
        public MaterialGlobalIlluminationFlags globalIlluminationFlags { get => throw null; set { } }
        public bool HasProperty(string name) => throw null;
        public bool HasProperty(int nameID) => throw null;
        public bool HasFloat(string name) => throw null;
        public bool HasColor(string name) => throw null;
        public bool HasTexture(string name) => throw null;
        public void EnableKeyword(string keyword) { }
        public void DisableKeyword(string keyword) { }
        public bool IsKeywordEnabled(string keyword) => throw null;
        public void SetOverrideTag(string tag, string val) { }
        public string GetTag(string tag, bool searchFallbacks) => throw null;
        public bool SetPass(int pass) => throw null;
        public void CopyPropertiesFromMaterial(Material mat) { }
        public void SetFloat(string name, float value) { }
        public void SetFloat(int nameID, float value) { }
        public float GetFloat(string name) => throw null;
        public float GetFloat(int nameID) => throw null;
        public void SetInt(string name, int value) { }
        public void SetInt(int nameID, int value) { }
        public int GetInt(string name) => throw null;
        public void SetInteger(string name, int value) { }
        public int GetInteger(string name) => throw null;
        public void SetColor(string name, Color value) { }
        public void SetColor(int nameID, Color value) { }
        public Color GetColor(string name) => throw null;
        public Color GetColor(int nameID) => throw null;
        public void SetVector(string name, Vector4 value) { }
        public void SetVector(int nameID, Vector4 value) { }
        public Vector4 GetVector(string name) => throw null;
        public Vector4 GetVector(int nameID) => throw null;
        public void SetMatrix(string name, Matrix4x4 value) { }
        public void SetMatrix(int nameID, Matrix4x4 value) { }
        public void SetTexture(string name, Texture value) { }
        public void SetTexture(int nameID, Texture value) { }
        public Texture GetTexture(string name) => throw null;
        public Texture GetTexture(int nameID) => throw null;
        public void SetTextureOffset(string name, Vector2 value) { }
        public void SetTextureOffset(int nameID, Vector2 value) { }
        public void SetTextureScale(string name, Vector2 value) { }
        public void SetTextureScale(int nameID, Vector2 value) { }
        public Vector2 GetTextureOffset(string name) => throw null;
        public Vector2 GetTextureScale(string name) => throw null;
        public void SetFloatArray(string name, float[] values) { }
        public void SetFloatArray(string name, List<float> values) { }
        public void SetVectorArray(string name, Vector4[] values) { }
        public void SetVectorArray(string name, List<Vector4> values) { }
        public void SetColorArray(string name, Color[] values) { }
    }

    [Flags] public enum MaterialGlobalIlluminationFlags { None = 0, RealtimeEmissive = 1, BakedEmissive = 2, AnyEmissive = 3, EmissiveIsBlack = 4 }

    public sealed class MaterialPropertyBlock
    {
        public MaterialPropertyBlock() { }
        public bool isEmpty => throw null;
        public void Clear() { }
        public void SetFloat(string name, float value) { }
        public void SetFloat(int nameID, float value) { }
        public void SetInt(string name, int value) { }
        public void SetInt(int nameID, int value) { }
        public void SetInteger(string name, int value) { }
        public void SetVector(string name, Vector4 value) { }
        public void SetVector(int nameID, Vector4 value) { }
        public void SetColor(string name, Color value) { }
        public void SetColor(int nameID, Color value) { }
        public void SetMatrix(string name, Matrix4x4 value) { }
        public void SetTexture(string name, Texture value) { }
        public void SetTexture(int nameID, Texture value) { }
        public void SetFloatArray(string name, float[] values) { }
        public void SetVectorArray(string name, Vector4[] values) { }
        public float GetFloat(string name) => throw null;
        public float GetFloat(int nameID) => throw null;
        public int GetInt(string name) => throw null;
        public Vector4 GetVector(string name) => throw null;
        public Color GetColor(string name) => throw null;
        public Color GetColor(int nameID) => throw null;
        public Texture GetTexture(string name) => throw null;
        public bool HasProperty(string name) => throw null;
        public bool HasFloat(string name) => throw null;
        public bool HasColor(string name) => throw null;
    }

    public class Texture : Object
    {
        protected Texture() { }
        public virtual int width { get => throw null; set { } }
        public virtual int height { get => throw null; set { } }
        public FilterMode filterMode { get => throw null; set { } }
        public TextureWrapMode wrapMode { get => throw null; set { } }
        public TextureWrapMode wrapModeU { get => throw null; set { } }
        public TextureWrapMode wrapModeV { get => throw null; set { } }
        public TextureWrapMode wrapModeW { get => throw null; set { } }
        public int anisoLevel { get => throw null; set { } }
        public float mipMapBias { get => throw null; set { } }
        public int mipmapCount => throw null;
        public virtual bool isReadable => throw null;
        public Vector2 texelSize => throw null;
        public uint updateCount => throw null;
        public IntPtr GetNativeTexturePtr() => throw null;
        public void IncrementUpdateCount() { }
        public static int masterTextureLimit { get => throw null; set { } }
    }

    public sealed class Texture2D : Texture
    {
        public Texture2D(int width, int height) { }
        public Texture2D(int width, int height, TextureFormat textureFormat, bool mipChain) { }
        public Texture2D(int width, int height, TextureFormat textureFormat, bool mipChain, bool linear) { }
        public Texture2D(int width, int height, TextureFormat textureFormat, bool mipChain, bool linear, bool createUninitialized) { }
        public Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear) { }
        public TextureFormat format => throw null;
        public bool alphaIsTransparency { get => throw null; set { } }
        public static Texture2D whiteTexture => throw null;
        public static Texture2D blackTexture => throw null;
        public static Texture2D redTexture => throw null;
        public static Texture2D grayTexture => throw null;
        public static Texture2D linearGrayTexture => throw null;
        public static Texture2D normalTexture => throw null;
        public void SetPixel(int x, int y, Color color) { }
        public void SetPixel(int x, int y, Color color, int mipLevel) { }
        public Color GetPixel(int x, int y) => throw null;
        public Color GetPixel(int x, int y, int mipLevel) => throw null;
        public Color GetPixelBilinear(float u, float v) => throw null;
        public void SetPixels(Color[] colors) { }
        public void SetPixels(Color[] colors, int miplevel) { }
        public void SetPixels(int x, int y, int blockWidth, int blockHeight, Color[] colors) { }
        public void SetPixels(int x, int y, int blockWidth, int blockHeight, Color[] colors, int miplevel) { }
        public Color[] GetPixels() => throw null;
        public Color[] GetPixels(int miplevel) => throw null;
        public Color[] GetPixels(int x, int y, int blockWidth, int blockHeight) => throw null;
        public void SetPixels32(Color32[] colors) { }
        public void SetPixels32(Color32[] colors, int miplevel) { }
        public Color32[] GetPixels32() => throw null;
        public void SetPixelData<T>(T[] data, int mipLevel, int sourceDataStartIndex = 0) { }
        public void LoadRawTextureData(byte[] data) { }
        public byte[] GetRawTextureData() => throw null;
        public void Apply() { }
        public void Apply(bool updateMipmaps) { }
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
        public void Compress(bool highQuality) { }
        public bool Reinitialize(int width, int height) => throw null;
        public bool Reinitialize(int width, int height, TextureFormat format, bool hasMipMap) => throw null;
        public void ReadPixels(Rect source, int destX, int destY) { }
        public void ReadPixels(Rect source, int destX, int destY, bool recalculateMipMaps) { }
    }

    public static class ImageConversion
    {
        public static bool LoadImage(this Texture2D tex, byte[] data) => throw null;
        public static bool LoadImage(this Texture2D tex, byte[] data, bool markNonReadable) => throw null;
        public static byte[] EncodeToPNG(this Texture2D tex) => throw null;
        public static byte[] EncodeToJPG(this Texture2D tex) => throw null;
        public static byte[] EncodeToJPG(this Texture2D tex, int quality) => throw null;
    }

    public struct RenderTextureDescriptor
    {
        public RenderTextureDescriptor(int width, int height) { }
        public RenderTextureDescriptor(int width, int height, RenderTextureFormat colorFormat) { }
        public RenderTextureDescriptor(int width, int height, RenderTextureFormat colorFormat, int depthBufferBits) { }
        public int width { get => throw null; set { } }
        public int height { get => throw null; set { } }
        public int msaaSamples { get => throw null; set { } }
        public int depthBufferBits { get => throw null; set { } }
        public RenderTextureFormat colorFormat { get => throw null; set { } }
        public bool useMipMap { get => throw null; set { } }
        public bool sRGB { get => throw null; set { } }
    }

    public class RenderTexture : Texture
    {
        public RenderTexture(int width, int height, int depth) { }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format) { }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format, RenderTextureReadWrite readWrite) { }
        public RenderTexture(RenderTextureDescriptor desc) { }
        public RenderTexture(RenderTexture textureToCopy) { }
        public static RenderTexture active { get => throw null; set { } }
        public RenderTextureFormat format { get => throw null; set { } }
        public int depth { get => throw null; set { } }
        public int antiAliasing { get => throw null; set { } }
        public bool useMipMap { get => throw null; set { } }
        public bool autoGenerateMips { get => throw null; set { } }
        public bool sRGB => throw null;
        public bool enableRandomWrite { get => throw null; set { } }
        public RenderTextureMemoryless memorylessMode { get => throw null; set { } }
        public RenderTextureDescriptor descriptor { get => throw null; set { } }
        public bool Create() => throw null;
        public void Release() { }
        public bool IsCreated() => throw null;
        public void DiscardContents() { }
        public void MarkRestoreExpected() { }
        public void GenerateMips() { }
        public static RenderTexture GetTemporary(int width, int height) => throw null;
        public static RenderTexture GetTemporary(int width, int height, int depthBuffer) => throw null;
        public static RenderTexture GetTemporary(int width, int height, int depthBuffer, RenderTextureFormat format) => throw null;
        public static RenderTexture GetTemporary(int width, int height, int depthBuffer, RenderTextureFormat format, RenderTextureReadWrite readWrite) => throw null;
        public static RenderTexture GetTemporary(int width, int height, int depthBuffer, RenderTextureFormat format, RenderTextureReadWrite readWrite, int antiAliasing) => throw null;
        public static RenderTexture GetTemporary(RenderTextureDescriptor desc) => throw null;
        public static void ReleaseTemporary(RenderTexture temp) { }
    }

    public sealed class Cubemap : Texture { }

    public sealed class Sprite : Object
    {
        public Bounds bounds => throw null;
        public Rect rect => throw null;
        public Rect textureRect => throw null;
        public Vector4 border => throw null;
        public Texture2D texture => throw null;
        public float pixelsPerUnit => throw null;
        public Vector2 pivot => throw null;
        public bool packed => throw null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot) => throw null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit) => throw null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude) => throw null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType meshType) => throw null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType meshType, Vector4 border) => throw null;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType meshType, Vector4 border, bool generateFallbackPhysicsShape) => throw null;
    }

    public sealed class Mesh : Object
    {
        public Mesh() { }
        public IndexFormat indexFormat { get => throw null; set { } }
        public int vertexCount => throw null;
        public int subMeshCount { get => throw null; set { } }
        public Bounds bounds { get => throw null; set { } }
        public bool isReadable => throw null;
        public Vector3[] vertices { get => throw null; set { } }
        public Vector3[] normals { get => throw null; set { } }
        public Vector4[] tangents { get => throw null; set { } }
        public Vector2[] uv { get => throw null; set { } }
        public Vector2[] uv2 { get => throw null; set { } }
        public Vector2[] uv3 { get => throw null; set { } }
        public Vector2[] uv4 { get => throw null; set { } }
        public Color[] colors { get => throw null; set { } }
        public Color32[] colors32 { get => throw null; set { } }
        public int[] triangles { get => throw null; set { } }
        public void Clear() { }
        public void Clear(bool keepVertexLayout) { }
        public void MarkDynamic() { }
        public void RecalculateNormals() { }
        public void RecalculateTangents() { }
        public void RecalculateBounds() { }
        public void Optimize() { }
        public void UploadMeshData(bool markNoLongerReadable) { }
        public void SetVertices(List<Vector3> inVertices) { }
        public void SetVertices(Vector3[] inVertices) { }
        public void SetVertices(List<Vector3> inVertices, int start, int length) { }
        public void SetVertices(Vector3[] inVertices, int start, int length) { }
        public void GetVertices(List<Vector3> vertices) { }
        public void SetNormals(List<Vector3> inNormals) { }
        public void SetNormals(Vector3[] inNormals) { }
        public void GetNormals(List<Vector3> normals) { }
        public void SetTangents(List<Vector4> inTangents) { }
        public void SetTangents(Vector4[] inTangents) { }
        public void SetColors(List<Color> inColors) { }
        public void SetColors(Color[] inColors) { }
        public void SetColors(List<Color32> inColors) { }
        public void SetColors(Color32[] inColors) { }
        public void SetUVs(int channel, List<Vector2> uvs) { }
        public void SetUVs(int channel, List<Vector3> uvs) { }
        public void SetUVs(int channel, List<Vector4> uvs) { }
        public void SetUVs(int channel, Vector2[] uvs) { }
        public void SetUVs(int channel, Vector3[] uvs) { }
        public void SetUVs(int channel, Vector4[] uvs) { }
        public void GetUVs(int channel, List<Vector2> uvs) { }
        public void SetTriangles(int[] triangles, int submesh) { }
        public void SetTriangles(int[] triangles, int submesh, bool calculateBounds) { }
        public void SetTriangles(int[] triangles, int submesh, bool calculateBounds, int baseVertex) { }
        public void SetTriangles(List<int> triangles, int submesh) { }
        public void SetTriangles(List<int> triangles, int submesh, bool calculateBounds) { }
        public void SetTriangles(List<int> triangles, int submesh, bool calculateBounds, int baseVertex) { }
        public int[] GetTriangles(int submesh) => throw null;
        public void GetTriangles(List<int> triangles, int submesh) { }
        public void SetIndices(int[] indices, MeshTopology topology, int submesh) { }
        public void SetIndices(int[] indices, MeshTopology topology, int submesh, bool calculateBounds) { }
        public void SetIndices(List<int> indices, MeshTopology topology, int submesh) { }
        public void SetIndices(List<int> indices, MeshTopology topology, int submesh, bool calculateBounds) { }
        public int[] GetIndices(int submesh) => throw null;
        public uint GetIndexCount(int submesh) => throw null;
        public void CombineMeshes(CombineInstance[] combine) { }
        public void CombineMeshes(CombineInstance[] combine, bool mergeSubMeshes) { }
        public void CombineMeshes(CombineInstance[] combine, bool mergeSubMeshes, bool useMatrices) { }
    }

    public struct CombineInstance
    {
        public Mesh mesh { get => throw null; set { } }
        public int subMeshIndex { get => throw null; set { } }
        public Matrix4x4 transform { get => throw null; set { } }
    }

    public class TextAsset : Object
    {
        public TextAsset() { }
        public TextAsset(string text) { }
        public string text => throw null;
        public byte[] bytes => throw null;
        public long dataSize => throw null;
    }

    public sealed class Font : Object
    {
        public Font() { }
        public Font(string name) { }
        public Material material { get => throw null; set { } }
        public string[] fontNames { get => throw null; set { } }
        public bool dynamic => throw null;
        public int ascent => throw null;
        public int fontSize => throw null;
        public int lineHeight => throw null;
        public bool HasCharacter(char c) => throw null;
        public void RequestCharactersInTexture(string characters) { }
        public void RequestCharactersInTexture(string characters, int size) { }
        public void RequestCharactersInTexture(string characters, int size, FontStyle style) { }
        public static Font CreateDynamicFontFromOSFont(string fontname, int size) => throw null;
        public static Font CreateDynamicFontFromOSFont(string[] fontnames, int size) => throw null;
        public static string[] GetOSInstalledFontNames() => throw null;
    }

    // ---- rendering components ----
    public class Renderer : Component
    {
        public bool enabled { get => throw null; set { } }
        public bool isVisible => throw null;
        public Bounds bounds { get => throw null; set { } }
        public Bounds localBounds { get => throw null; set { } }
        public ShadowCastingMode shadowCastingMode { get => throw null; set { } }
        public bool receiveShadows { get => throw null; set { } }
        public bool forceRenderingOff { get => throw null; set { } }
        public MotionVectorGenerationMode motionVectorGenerationMode { get => throw null; set { } }
        public LightProbeUsage lightProbeUsage { get => throw null; set { } }
        public ReflectionProbeUsage reflectionProbeUsage { get => throw null; set { } }
        public uint renderingLayerMask { get => throw null; set { } }
        public int rendererPriority { get => throw null; set { } }
        public string sortingLayerName { get => throw null; set { } }
        public int sortingLayerID { get => throw null; set { } }
        public int sortingOrder { get => throw null; set { } }
        public bool allowOcclusionWhenDynamic { get => throw null; set { } }
        public Transform probeAnchor { get => throw null; set { } }
        public Material material { get => throw null; set { } }
        public Material sharedMaterial { get => throw null; set { } }
        public Material[] materials { get => throw null; set { } }
        public Material[] sharedMaterials { get => throw null; set { } }
        public int lightmapIndex { get => throw null; set { } }
        public bool HasPropertyBlock() => throw null;
        public void SetPropertyBlock(MaterialPropertyBlock properties) { }
        public void SetPropertyBlock(MaterialPropertyBlock properties, int materialIndex) { }
        public void GetPropertyBlock(MaterialPropertyBlock properties) { }
        public void GetPropertyBlock(MaterialPropertyBlock properties, int materialIndex) { }
        public void GetMaterials(List<Material> m) { }
        public void GetSharedMaterials(List<Material> m) { }
    }

    public sealed class MeshRenderer : Renderer
    {
        public Mesh additionalVertexStreams { get => throw null; set { } }
        public int subMeshStartIndex => throw null;
    }

    public class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh { get => throw null; set { } }
        public bool updateWhenOffscreen { get => throw null; set { } }
        public Transform[] bones { get => throw null; set { } }
        public Transform rootBone { get => throw null; set { } }
    }

    public sealed class MeshFilter : Component
    {
        public Mesh sharedMesh { get => throw null; set { } }
        public Mesh mesh { get => throw null; set { } }
    }

    public sealed class LODGroup : Component
    {
        public void SetLODs(LOD[] lods) { }
        public LOD[] GetLODs() => throw null;
        public void RecalculateBounds() { }
        public float size { get => throw null; set { } }
        public bool enabled { get => throw null; set { } }
        public void ForceLOD(int index) { }
    }

    public struct LOD
    {
        public float screenRelativeTransitionHeight;
        public float fadeTransitionWidth;
        public Renderer[] renderers;
        public LOD(float screenRelativeTransitionHeight, Renderer[] renderers) { this.screenRelativeTransitionHeight = screenRelativeTransitionHeight; this.fadeTransitionWidth = 0f; this.renderers = renderers; }
    }

    public sealed class Camera : Behaviour
    {
        public static Camera main => throw null;
        public static Camera current => throw null;
        public static int allCamerasCount => throw null;
        public float fieldOfView { get => throw null; set { } }
        public float nearClipPlane { get => throw null; set { } }
        public float farClipPlane { get => throw null; set { } }
        public float depth { get => throw null; set { } }
        public float aspect { get => throw null; set { } }
        public bool orthographic { get => throw null; set { } }
        public float orthographicSize { get => throw null; set { } }
        public CameraClearFlags clearFlags { get => throw null; set { } }
        public Color backgroundColor { get => throw null; set { } }
        public int cullingMask { get => throw null; set { } }
        public int eventMask { get => throw null; set { } }
        public bool allowHDR { get => throw null; set { } }
        public bool allowMSAA { get => throw null; set { } }
        public bool allowDynamicResolution { get => throw null; set { } }
        public bool useOcclusionCulling { get => throw null; set { } }
        public bool forceIntoRenderTexture { get => throw null; set { } }
        public RenderingPath renderingPath { get => throw null; set { } }
        public RenderingPath actualRenderingPath => throw null;
        public DepthTextureMode depthTextureMode { get => throw null; set { } }
        public OpaqueSortMode opaqueSortMode { get => throw null; set { } }
        public RenderTexture targetTexture { get => throw null; set { } }
        public int targetDisplay { get => throw null; set { } }
        public Rect rect { get => throw null; set { } }
        public Rect pixelRect { get => throw null; set { } }
        public int pixelWidth => throw null;
        public int pixelHeight => throw null;
        public int scaledPixelWidth => throw null;
        public int scaledPixelHeight => throw null;
        public float[] layerCullDistances { get => throw null; set { } }
        public bool layerCullSpherical { get => throw null; set { } }
        public Matrix4x4 projectionMatrix { get => throw null; set { } }
        public Matrix4x4 nonJitteredProjectionMatrix { get => throw null; set { } }
        public Matrix4x4 worldToCameraMatrix { get => throw null; set { } }
        public Matrix4x4 cameraToWorldMatrix => throw null;
        public Matrix4x4 previousViewProjectionMatrix => throw null;
        public Vector3 velocity => throw null;
        public void ResetProjectionMatrix() { }
        public void ResetWorldToCameraMatrix() { }
        public void ResetAspect() { }
        public void ResetCullingMatrix() { }
        public Matrix4x4 CalculateObliqueMatrix(Vector4 clipPlane) => throw null;
        public void Render() { }
        public void CopyFrom(Camera other) { }
        public Vector3 WorldToScreenPoint(Vector3 position) => throw null;
        public Vector3 WorldToViewportPoint(Vector3 position) => throw null;
        public Vector3 ViewportToWorldPoint(Vector3 position) => throw null;
        public Vector3 ScreenToWorldPoint(Vector3 position) => throw null;
        public Vector3 ScreenToViewportPoint(Vector3 position) => throw null;
        public Vector3 ViewportToScreenPoint(Vector3 position) => throw null;
        public Ray ScreenPointToRay(Vector3 pos) => throw null;
        public Ray ViewportPointToRay(Vector3 pos) => throw null;
    }

    public sealed class Light : Behaviour
    {
        public LightType type { get => throw null; set { } }
        public Color color { get => throw null; set { } }
        public float colorTemperature { get => throw null; set { } }
        public bool useColorTemperature { get => throw null; set { } }
        public float intensity { get => throw null; set { } }
        public float bounceIntensity { get => throw null; set { } }
        public float range { get => throw null; set { } }
        public float spotAngle { get => throw null; set { } }
        public float innerSpotAngle { get => throw null; set { } }
        public LightShadows shadows { get => throw null; set { } }
        public float shadowStrength { get => throw null; set { } }
        public LightShadowResolution shadowResolution { get => throw null; set { } }
        public float shadowBias { get => throw null; set { } }
        public float shadowNormalBias { get => throw null; set { } }
        public float shadowNearPlane { get => throw null; set { } }
        public LightRenderMode renderMode { get => throw null; set { } }
        public int cullingMask { get => throw null; set { } }
        public LightmapBakeType lightmapBakeType { get => throw null; set { } }
        public Texture cookie { get => throw null; set { } }
        public float cookieSize { get => throw null; set { } }
        public Flare flare { get => throw null; set { } }
    }

    public sealed class Flare : Object { }

    public sealed class ReflectionProbe : Behaviour
    {
        public ReflectionProbeMode mode { get => throw null; set { } }
        public ReflectionProbeRefreshMode refreshMode { get => throw null; set { } }
        public ReflectionProbeTimeSlicingMode timeSlicingMode { get => throw null; set { } }
        public ReflectionProbeClearFlags clearFlags { get => throw null; set { } }
        public Color backgroundColor { get => throw null; set { } }
        public Vector3 size { get => throw null; set { } }
        public Vector3 center { get => throw null; set { } }
        public float nearClipPlane { get => throw null; set { } }
        public float farClipPlane { get => throw null; set { } }
        public float intensity { get => throw null; set { } }
        public float blendDistance { get => throw null; set { } }
        public float shadowDistance { get => throw null; set { } }
        public bool hdr { get => throw null; set { } }
        public bool boxProjection { get => throw null; set { } }
        public int resolution { get => throw null; set { } }
        public int importance { get => throw null; set { } }
        public int cullingMask { get => throw null; set { } }
        public Bounds bounds => throw null;
        public Texture texture => throw null;
        public Texture bakedTexture { get => throw null; set { } }
        public Texture customBakedTexture { get => throw null; set { } }
        public RenderTexture realtimeTexture { get => throw null; set { } }
        public int RenderProbe() => throw null;
        public int RenderProbe(RenderTexture targetTexture) => throw null;
        public bool IsFinishedRendering(int renderId) => throw null;
        public void Reset() { }
    }

    public sealed class RenderSettings : Object
    {
        public static bool fog { get => throw null; set { } }
        public static FogMode fogMode { get => throw null; set { } }
        public static Color fogColor { get => throw null; set { } }
        public static float fogDensity { get => throw null; set { } }
        public static float fogStartDistance { get => throw null; set { } }
        public static float fogEndDistance { get => throw null; set { } }
        public static AmbientMode ambientMode { get => throw null; set { } }
        public static Color ambientSkyColor { get => throw null; set { } }
        public static Color ambientEquatorColor { get => throw null; set { } }
        public static Color ambientGroundColor { get => throw null; set { } }
        public static Color ambientLight { get => throw null; set { } }
        public static float ambientIntensity { get => throw null; set { } }
        public static Color subtractiveShadowColor { get => throw null; set { } }
        public static Material skybox { get => throw null; set { } }
        public static Light sun { get => throw null; set { } }
        public static float reflectionIntensity { get => throw null; set { } }
        public static int reflectionBounces { get => throw null; set { } }
        public static DefaultReflectionMode defaultReflectionMode { get => throw null; set { } }
        public static int defaultReflectionResolution { get => throw null; set { } }
        public static Texture customReflectionTexture { get => throw null; set { } }
        public static float haloStrength { get => throw null; set { } }
        public static float flareStrength { get => throw null; set { } }
        public static float flareFadeSpeed { get => throw null; set { } }
    }

    public sealed class QualitySettings : Object
    {
        public static string[] names => throw null;
        public static int GetQualityLevel() => throw null;
        public static void SetQualityLevel(int index) { }
        public static void SetQualityLevel(int index, bool applyExpensiveChanges) { }
        public static int pixelLightCount { get => throw null; set { } }
        public static ShadowQuality shadows { get => throw null; set { } }
        public static ShadowProjection shadowProjection { get => throw null; set { } }
        public static int shadowCascades { get => throw null; set { } }
        public static float shadowDistance { get => throw null; set { } }
        public static ShadowResolution shadowResolution { get => throw null; set { } }
        public static float shadowNearPlaneOffset { get => throw null; set { } }
        public static float shadowCascade2Split { get => throw null; set { } }
        public static int globalTextureMipmapLimit { get => throw null; set { } }
        public static int masterTextureLimit { get => throw null; set { } }
        public static AnisotropicFiltering anisotropicFiltering { get => throw null; set { } }
        public static float lodBias { get => throw null; set { } }
        public static int maximumLODLevel { get => throw null; set { } }
        public static int particleRaycastBudget { get => throw null; set { } }
        public static bool softParticles { get => throw null; set { } }
        public static bool softVegetation { get => throw null; set { } }
        public static int vSyncCount { get => throw null; set { } }
        public static int antiAliasing { get => throw null; set { } }
        public static bool realtimeReflectionProbes { get => throw null; set { } }
        public static bool billboardsFaceCameraPosition { get => throw null; set { } }
        public static SkinWeights skinWeights { get => throw null; set { } }
        public static bool streamingMipmapsActive { get => throw null; set { } }
        public static float resolutionScalingFixedDPIFactor { get => throw null; set { } }
        public static ColorSpace activeColorSpace => throw null;
        public static ColorSpace desiredColorSpace => throw null;
    }

    public sealed class Graphics
    {
        public static void Blit(Texture source, RenderTexture dest) { }
        public static void Blit(Texture source, RenderTexture dest, Material mat) { }
        public static void Blit(Texture source, RenderTexture dest, Material mat, int pass) { }
        public static void Blit(Texture source, Material mat) { }
        public static void Blit(Texture source, Material mat, int pass) { }
        public static void Blit(Texture source, RenderTexture dest, Vector2 scale, Vector2 offset) { }
        public static void CopyTexture(Texture src, Texture dst) { }
        public static void SetRenderTarget(RenderTexture rt) { }
        public static void DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Material material, int layer) { }
        public static void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int layer) { }
        public static void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int layer, Camera camera) { }
        public static void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int layer, Camera camera, int submeshIndex, MaterialPropertyBlock properties) { }
        public static void DrawMeshInstanced(Mesh mesh, int submeshIndex, Material material, Matrix4x4[] matrices) { }
        public static void DrawMeshInstanced(Mesh mesh, int submeshIndex, Material material, Matrix4x4[] matrices, int count) { }
        public static void DrawMeshNow(Mesh mesh, Matrix4x4 matrix) { }
    }

    public sealed class GL
    {
        public const int TRIANGLES = 4;
        public const int TRIANGLE_STRIP = 5;
        public const int QUADS = 7;
        public const int LINES = 1;
        public const int LINE_STRIP = 2;
        public static bool invertCulling { get => throw null; set { } }
        public static bool sRGBWrite { get => throw null; set { } }
        public static bool wireframe { get => throw null; set { } }
        public static void PushMatrix() { }
        public static void PopMatrix() { }
        public static void LoadOrtho() { }
        public static void LoadIdentity() { }
        public static void LoadProjectionMatrix(Matrix4x4 mat) { }
        public static void MultMatrix(Matrix4x4 m) { }
        public static void Begin(int mode) { }
        public static void End() { }
        public static void Vertex3(float x, float y, float z) { }
        public static void Vertex(Vector3 v) { }
        public static void TexCoord2(float x, float y) { }
        public static void Color(Color c) { }
        public static void Clear(bool clearDepth, bool clearColor, Color backgroundColor) { }
        public static void Clear(bool clearDepth, bool clearColor, Color backgroundColor, float depth) { }
        public static void Flush() { }
        public static Matrix4x4 GetGPUProjectionMatrix(Matrix4x4 proj, bool renderIntoTexture) => throw null;
    }

    public class Collider : Component
    {
        public bool enabled { get => throw null; set { } }
        public bool isTrigger { get => throw null; set { } }
        public Bounds bounds => throw null;
        public float contactOffset { get => throw null; set { } }
        public Rigidbody attachedRigidbody => throw null;
        public Vector3 ClosestPoint(Vector3 position) => throw null;
        public Vector3 ClosestPointOnBounds(Vector3 position) => throw null;
    }
    public class BoxCollider : Collider { public Vector3 center { get => throw null; set { } } public Vector3 size { get => throw null; set { } } }
    public class SphereCollider : Collider { public Vector3 center { get => throw null; set { } } public float radius { get => throw null; set { } } }
    public class CapsuleCollider : Collider { public Vector3 center { get => throw null; set { } } public float radius { get => throw null; set { } } public float height { get => throw null; set { } } }
    public class MeshCollider : Collider { public Mesh sharedMesh { get => throw null; set { } } public bool convex { get => throw null; set { } } }
    public class Rigidbody : Component
    {
        public Vector3 velocity { get => throw null; set { } }
        public Vector3 linearVelocity { get => throw null; set { } }
        public Vector3 angularVelocity { get => throw null; set { } }
        public float mass { get => throw null; set { } }
        public bool isKinematic { get => throw null; set { } }
        public bool useGravity { get => throw null; set { } }
        public Vector3 position { get => throw null; set { } }
        public Quaternion rotation { get => throw null; set { } }
        public void MovePosition(Vector3 position) { }
        public void MoveRotation(Quaternion rot) { }
        public void AddForce(Vector3 force) { }
        public void AddForce(Vector3 force, ForceMode mode) { }
    }
    public enum ForceMode { Force = 0, Acceleration = 5, Impulse = 1, VelocityChange = 2 }

    public sealed class Canvas : Behaviour
    {
        public RenderMode renderMode { get => throw null; set { } }
        public bool isRootCanvas => throw null;
        public Rect pixelRect => throw null;
        public float scaleFactor { get => throw null; set { } }
        public float referencePixelsPerUnit { get => throw null; set { } }
        public bool overridePixelPerfect { get => throw null; set { } }
        public bool vertexColorAlwaysGammaSpace { get => throw null; set { } }
        public bool pixelPerfect { get => throw null; set { } }
        public float planeDistance { get => throw null; set { } }
        public int renderOrder => throw null;
        public bool overrideSorting { get => throw null; set { } }
        public int sortingOrder { get => throw null; set { } }
        public int targetDisplay { get => throw null; set { } }
        public int sortingLayerID { get => throw null; set { } }
        public string sortingLayerName { get => throw null; set { } }
        public Canvas rootCanvas => throw null;
        public Camera worldCamera { get => throw null; set { } }
        public float normalizedSortingGridSize { get => throw null; set { } }
        public AdditionalCanvasShaderChannels additionalShaderChannels { get => throw null; set { } }
        public static void ForceUpdateCanvases() { }
    }

    public sealed class CanvasGroup : Behaviour
    {
        public float alpha { get => throw null; set { } }
        public bool interactable { get => throw null; set { } }
        public bool blocksRaycasts { get => throw null; set { } }
        public bool ignoreParentGroups { get => throw null; set { } }
    }

    public sealed class CanvasRenderer : Component
    {
        public bool hasPopInstruction { get => throw null; set { } }
        public int materialCount { get => throw null; set { } }
        public int popMaterialCount { get => throw null; set { } }
        public int absoluteDepth => throw null;
        public bool hasMoved => throw null;
        public bool cullTransparentMesh { get => throw null; set { } }
        public bool hasRectClipping => throw null;
        public bool cull { get => throw null; set { } }
        public void SetColor(Color color) { }
        public Color GetColor() => throw null;
        public void SetAlpha(float alpha) { }
        public float GetAlpha() => throw null;
        public float GetInheritedAlpha() => throw null;
        public void SetMaterial(Material material, int index) { }
        public void SetMaterial(Material material, Texture texture) { }
        public Material GetMaterial() => throw null;
        public Material GetMaterial(int index) => throw null;
        public void SetTexture(Texture texture) { }
        public void SetMesh(Mesh mesh) { }
        public void Clear() { }
        public void EnableRectClipping(Rect rect) { }
        public void DisableRectClipping() { }
    }

    // ---- audio ----
    public sealed class AudioClip : Object
    {
        public delegate void PCMReaderCallback(float[] data);
        public delegate void PCMSetPositionCallback(int position);
        public float length => throw null;
        public int samples => throw null;
        public int channels => throw null;
        public int frequency => throw null;
        public bool isReadyToPlay => throw null;
        public AudioClipLoadType loadType => throw null;
        public bool preloadAudioData => throw null;
        public bool ambisonic => throw null;
        public bool loadInBackground => throw null;
        public AudioDataLoadState loadState => throw null;
        public bool LoadAudioData() => throw null;
        public bool UnloadAudioData() => throw null;
        public bool GetData(float[] data, int offsetSamples) => throw null;
        public bool SetData(float[] data, int offsetSamples) => throw null;
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) => throw null;
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream, PCMReaderCallback pcmreadercallback) => throw null;
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream, PCMReaderCallback pcmreadercallback, PCMSetPositionCallback pcmsetpositioncallback) => throw null;
    }

    public class AudioBehaviour : Behaviour { }

    public sealed class AudioSource : AudioBehaviour
    {
        public AudioClip clip { get => throw null; set { } }
        public float volume { get => throw null; set { } }
        public float pitch { get => throw null; set { } }
        public float time { get => throw null; set { } }
        public int timeSamples { get => throw null; set { } }
        public bool isPlaying => throw null;
        public bool isVirtual => throw null;
        public bool loop { get => throw null; set { } }
        public bool mute { get => throw null; set { } }
        public bool playOnAwake { get => throw null; set { } }
        public bool ignoreListenerVolume { get => throw null; set { } }
        public bool ignoreListenerPause { get => throw null; set { } }
        public bool bypassEffects { get => throw null; set { } }
        public bool bypassListenerEffects { get => throw null; set { } }
        public bool bypassReverbZones { get => throw null; set { } }
        public bool spatialize { get => throw null; set { } }
        public int priority { get => throw null; set { } }
        public float panStereo { get => throw null; set { } }
        public float spatialBlend { get => throw null; set { } }
        public float reverbZoneMix { get => throw null; set { } }
        public float dopplerLevel { get => throw null; set { } }
        public float spread { get => throw null; set { } }
        public float minDistance { get => throw null; set { } }
        public float maxDistance { get => throw null; set { } }
        public AudioRolloffMode rolloffMode { get => throw null; set { } }
        public void Play() { }
        public void Play(ulong delay) { }
        public void PlayDelayed(float delay) { }
        public void PlayScheduled(double time) { }
        public void SetScheduledStartTime(double time) { }
        public void SetScheduledEndTime(double time) { }
        public void Stop() { }
        public void Pause() { }
        public void UnPause() { }
        public void PlayOneShot(AudioClip clip) { }
        public void PlayOneShot(AudioClip clip, float volumeScale) { }
        public void GetOutputData(float[] samples, int channel) { }
        public void GetSpectrumData(float[] samples, int channel, FFTWindow window) { }
        public static void PlayClipAtPoint(AudioClip clip, Vector3 position) { }
        public static void PlayClipAtPoint(AudioClip clip, Vector3 position, float volume) { }
    }

    public sealed class AudioListener : AudioBehaviour
    {
        public static float volume { get => throw null; set { } }
        public static bool pause { get => throw null; set { } }
        public static void GetOutputData(float[] samples, int channel) { }
        public static void GetSpectrumData(float[] samples, int channel, FFTWindow window) { }
    }

    public struct AudioConfiguration
    {
        public AudioSpeakerMode speakerMode;
        public int dspBufferSize;
        public int sampleRate;
        public int numRealVoices;
        public int numVirtualVoices;
    }

    public sealed class AudioSettings
    {
        public delegate void AudioConfigurationChangeHandler(bool deviceWasChanged);
        public static int outputSampleRate => throw null;
        public static double dspTime => throw null;
        public static AudioSpeakerMode speakerMode { get => throw null; set { } }
        public static AudioSpeakerMode driverCapabilities => throw null;
        public static event AudioConfigurationChangeHandler OnAudioConfigurationChanged { add { } remove { } }
        public static void GetDSPBufferSize(out int bufferLength, out int numBuffers) => throw null;
        public static AudioConfiguration GetConfiguration() => throw null;
        public static bool Reset(AudioConfiguration config) => throw null;
    }

    // ---- particles ----
    public sealed class ParticleSystem : Component
    {
        public struct MinMaxCurve
        {
            public MinMaxCurve(float constant) { }
            public MinMaxCurve(float min, float max) { }
            public MinMaxCurve(float multiplier, AnimationCurve curve) { }
            public MinMaxCurve(float multiplier, AnimationCurve min, AnimationCurve max) { }
            public ParticleSystemCurveMode mode { get => throw null; set { } }
            public float constant { get => throw null; set { } }
            public float constantMin { get => throw null; set { } }
            public float constantMax { get => throw null; set { } }
            public float curveMultiplier { get => throw null; set { } }
            public AnimationCurve curve { get => throw null; set { } }
            public float Evaluate(float time) => throw null;
            public static implicit operator MinMaxCurve(float constant) => throw null;
        }
        public struct MinMaxGradient
        {
            public MinMaxGradient(Color color) { }
            public MinMaxGradient(Color min, Color max) { }
            public MinMaxGradient(Gradient gradient) { }
            public MinMaxGradient(Gradient min, Gradient max) { }
            public ParticleSystemGradientMode mode { get => throw null; set { } }
            public Color color { get => throw null; set { } }
            public Color colorMin { get => throw null; set { } }
            public Color colorMax { get => throw null; set { } }
            public Gradient gradient { get => throw null; set { } }
            public Color Evaluate(float time) => throw null;
            public static implicit operator MinMaxGradient(Color color) => throw null;
            public static implicit operator MinMaxGradient(Gradient gradient) => throw null;
        }
        public struct Burst
        {
            public Burst(float time, short count) { }
            public Burst(float time, short minCount, short maxCount) { }
            public Burst(float time, MinMaxCurve count) { }
        }
        public struct MainModule
        {
            public float duration { get => throw null; set { } }
            public bool loop { get => throw null; set { } }
            public bool prewarm { get => throw null; set { } }
            public MinMaxCurve startDelay { get => throw null; set { } }
            public MinMaxCurve startLifetime { get => throw null; set { } }
            public float startLifetimeMultiplier { get => throw null; set { } }
            public MinMaxCurve startSpeed { get => throw null; set { } }
            public float startSpeedMultiplier { get => throw null; set { } }
            public bool startSize3D { get => throw null; set { } }
            public MinMaxCurve startSize { get => throw null; set { } }
            public float startSizeMultiplier { get => throw null; set { } }
            public MinMaxCurve startSizeX { get => throw null; set { } }
            public MinMaxCurve startSizeY { get => throw null; set { } }
            public MinMaxCurve startSizeZ { get => throw null; set { } }
            public bool startRotation3D { get => throw null; set { } }
            public MinMaxCurve startRotation { get => throw null; set { } }
            public MinMaxGradient startColor { get => throw null; set { } }
            public MinMaxCurve gravityModifier { get => throw null; set { } }
            public float gravityModifierMultiplier { get => throw null; set { } }
            public ParticleSystemSimulationSpace simulationSpace { get => throw null; set { } }
            public Transform customSimulationSpace { get => throw null; set { } }
            public float simulationSpeed { get => throw null; set { } }
            public ParticleSystemScalingMode scalingMode { get => throw null; set { } }
            public bool playOnAwake { get => throw null; set { } }
            public int maxParticles { get => throw null; set { } }
            public ParticleSystemStopAction stopAction { get => throw null; set { } }
            public ParticleSystemCullingMode cullingMode { get => throw null; set { } }
        }
        public struct EmissionModule
        {
            public bool enabled { get => throw null; set { } }
            public MinMaxCurve rateOverTime { get => throw null; set { } }
            public float rateOverTimeMultiplier { get => throw null; set { } }
            public MinMaxCurve rateOverDistance { get => throw null; set { } }
            public float rateOverDistanceMultiplier { get => throw null; set { } }
            public int burstCount { get => throw null; set { } }
            public void SetBursts(Burst[] bursts) { }
            public void SetBurst(int index, Burst burst) { }
        }
        public struct ShapeModule
        {
            public bool enabled { get => throw null; set { } }
            public ParticleSystemShapeType shapeType { get => throw null; set { } }
            public float radius { get => throw null; set { } }
            public float radiusThickness { get => throw null; set { } }
            public float angle { get => throw null; set { } }
            public float length { get => throw null; set { } }
            public float arc { get => throw null; set { } }
            public Vector3 position { get => throw null; set { } }
            public Vector3 rotation { get => throw null; set { } }
            public Vector3 scale { get => throw null; set { } }
            public Mesh mesh { get => throw null; set { } }
            public bool alignToDirection { get => throw null; set { } }
            public float randomDirectionAmount { get => throw null; set { } }
        }
        public struct ColorOverLifetimeModule
        {
            public bool enabled { get => throw null; set { } }
            public MinMaxGradient color { get => throw null; set { } }
        }
        public struct SizeOverLifetimeModule
        {
            public bool enabled { get => throw null; set { } }
            public MinMaxCurve size { get => throw null; set { } }
            public float sizeMultiplier { get => throw null; set { } }
            public bool separateAxes { get => throw null; set { } }
            public MinMaxCurve x { get => throw null; set { } }
            public MinMaxCurve y { get => throw null; set { } }
            public MinMaxCurve z { get => throw null; set { } }
        }
        public struct VelocityOverLifetimeModule
        {
            public bool enabled { get => throw null; set { } }
            public MinMaxCurve x { get => throw null; set { } }
            public MinMaxCurve y { get => throw null; set { } }
            public MinMaxCurve z { get => throw null; set { } }
            public float xMultiplier { get => throw null; set { } }
            public float yMultiplier { get => throw null; set { } }
            public float zMultiplier { get => throw null; set { } }
            public ParticleSystemSimulationSpace space { get => throw null; set { } }
            public MinMaxCurve speedModifier { get => throw null; set { } }
        }
        public struct ColorBySpeedModule { public bool enabled { get => throw null; set { } } public MinMaxGradient color { get => throw null; set { } } }
        public struct RotationOverLifetimeModule { public bool enabled { get => throw null; set { } } public MinMaxCurve z { get => throw null; set { } } }
        public struct NoiseModule
        {
            public bool enabled { get => throw null; set { } }
            public MinMaxCurve strength { get => throw null; set { } }
            public float frequency { get => throw null; set { } }
            public MinMaxCurve scrollSpeed { get => throw null; set { } }
        }
        public struct LimitVelocityOverLifetimeModule { public bool enabled { get => throw null; set { } } public MinMaxCurve limit { get => throw null; set { } } public float dampen { get => throw null; set { } } }
        public struct TextureSheetAnimationModule { public bool enabled { get => throw null; set { } } public int numTilesX { get => throw null; set { } } public int numTilesY { get => throw null; set { } } }
        public struct Particle
        {
            public Vector3 position { get => throw null; set { } }
            public Vector3 velocity { get => throw null; set { } }
            public float remainingLifetime { get => throw null; set { } }
            public float startLifetime { get => throw null; set { } }
            public float startSize { get => throw null; set { } }
            public Color32 startColor { get => throw null; set { } }
        }
        public struct EmitParams
        {
            public Vector3 position { get => throw null; set { } }
            public Vector3 velocity { get => throw null; set { } }
            public float startLifetime { get => throw null; set { } }
            public float startSize { get => throw null; set { } }
            public float rotation { get => throw null; set { } }
            public Color32 startColor { get => throw null; set { } }
        }
        public MainModule main => throw null;
        public EmissionModule emission => throw null;
        public ShapeModule shape => throw null;
        public ColorOverLifetimeModule colorOverLifetime => throw null;
        public SizeOverLifetimeModule sizeOverLifetime => throw null;
        public VelocityOverLifetimeModule velocityOverLifetime => throw null;
        public LimitVelocityOverLifetimeModule limitVelocityOverLifetime => throw null;
        public ColorBySpeedModule colorBySpeed => throw null;
        public RotationOverLifetimeModule rotationOverLifetime => throw null;
        public NoiseModule noise => throw null;
        public TextureSheetAnimationModule textureSheetAnimation => throw null;
        public bool isPlaying => throw null;
        public bool isEmitting => throw null;
        public bool isStopped => throw null;
        public bool isPaused => throw null;
        public int particleCount => throw null;
        public float time { get => throw null; set { } }
        public bool useAutoRandomSeed { get => throw null; set { } }
        public uint randomSeed { get => throw null; set { } }
        public void Play() { }
        public void Play(bool withChildren) { }
        public void Pause() { }
        public void Pause(bool withChildren) { }
        public void Stop() { }
        public void Stop(bool withChildren) { }
        public void Stop(bool withChildren, ParticleSystemStopBehavior stopBehavior) { }
        public void Clear() { }
        public void Clear(bool withChildren) { }
        public bool IsAlive() => throw null;
        public bool IsAlive(bool withChildren) => throw null;
        public void Emit(int count) { }
        public void Emit(EmitParams emitParams, int count) { }
        public void Simulate(float t) { }
        public void Simulate(float t, bool withChildren) { }
        public void Simulate(float t, bool withChildren, bool restart) { }
        public int GetParticles(Particle[] particles) => throw null;
        public void SetParticles(Particle[] particles, int size) { }
    }

    public sealed class ParticleSystemRenderer : Renderer
    {
        public ParticleSystemRenderMode renderMode { get => throw null; set { } }
        public ParticleSystemRenderSpace alignment { get => throw null; set { } }
        public ParticleSystemSortMode sortMode { get => throw null; set { } }
        public float lengthScale { get => throw null; set { } }
        public float velocityScale { get => throw null; set { } }
        public float cameraVelocityScale { get => throw null; set { } }
        public float normalDirection { get => throw null; set { } }
        public float sortingFudge { get => throw null; set { } }
        public float minParticleSize { get => throw null; set { } }
        public float maxParticleSize { get => throw null; set { } }
        public Vector3 pivot { get => throw null; set { } }
        public Mesh mesh { get => throw null; set { } }
        public Material trailMaterial { get => throw null; set { } }
    }

    public sealed class LineRenderer : Renderer
    {
        public int positionCount { get => throw null; set { } }
        public float startWidth { get => throw null; set { } }
        public float endWidth { get => throw null; set { } }
        public Color startColor { get => throw null; set { } }
        public Color endColor { get => throw null; set { } }
        public bool useWorldSpace { get => throw null; set { } }
        public void SetPosition(int index, Vector3 position) { }
        public void SetPositions(Vector3[] positions) { }
    }

    public sealed class TrailRenderer : Renderer
    {
        public float time { get => throw null; set { } }
        public float startWidth { get => throw null; set { } }
        public float endWidth { get => throw null; set { } }
        public bool emitting { get => throw null; set { } }
        public void Clear() { }
    }

    // ---- services ----
    public sealed class Application
    {
        public delegate void LogCallback(string condition, string stackTrace, LogType type);
        public delegate void LowMemoryCallback();
        public static string persistentDataPath => throw null;
        public static string dataPath => throw null;
        public static string streamingAssetsPath => throw null;
        public static string temporaryCachePath => throw null;
        public static string consoleLogPath => throw null;
        public static string absoluteURL => throw null;
        public static string version => throw null;
        public static string unityVersion => throw null;
        public static string identifier => throw null;
        public static string productName => throw null;
        public static string companyName => throw null;
        public static string installerName => throw null;
        public static string buildGUID => throw null;
        public static bool genuine => throw null;
        public static bool genuineCheckAvailable => throw null;
        public static RuntimePlatform platform => throw null;
        public static bool isMobilePlatform => throw null;
        public static bool isConsolePlatform => throw null;
        public static bool isEditor => throw null;
        public static bool isPlaying => throw null;
        public static bool isFocused => throw null;
        public static bool isBatchMode => throw null;
        public static SystemLanguage systemLanguage => throw null;
        public static NetworkReachability internetReachability => throw null;
        public static int targetFrameRate { get => throw null; set { } }
        public static bool runInBackground { get => throw null; set { } }
        public static ThreadPriority backgroundLoadingPriority { get => throw null; set { } }
        public static void Quit() { }
        public static void Quit(int exitCode) { }
        public static void OpenURL(string url) { }
        public static void Unload() { }
        public static bool HasUserAuthorization(UserAuthorization mode) => throw null;
        public static event LogCallback logMessageReceived { add { } remove { } }
        public static event LogCallback logMessageReceivedThreaded { add { } remove { } }
        public static event LowMemoryCallback lowMemory { add { } remove { } }
        public static event Action<bool> focusChanged { add { } remove { } }
        public static event Action<string> deepLinkActivated { add { } remove { } }
        public static event Func<bool> wantsToQuit { add { } remove { } }
        public static event Action quitting { add { } remove { } }
        public static event Action unloading { add { } remove { } }
    }
    public enum ThreadPriority { Low = 0, BelowNormal = 1, Normal = 2, High = 4 }
    public enum UserAuthorization { WebCam = 1, Microphone = 2 }

    public static class Debug
    {
        public static bool isDebugBuild => throw null;
        public static bool developerConsoleVisible { get => throw null; set { } }
        public static void Log(object message) { }
        public static void Log(object message, Object context) { }
        public static void LogFormat(string format, params object[] args) { }
        public static void LogFormat(Object context, string format, params object[] args) { }
        public static void LogWarning(object message) { }
        public static void LogWarning(object message, Object context) { }
        public static void LogWarningFormat(string format, params object[] args) { }
        public static void LogError(object message) { }
        public static void LogError(object message, Object context) { }
        public static void LogErrorFormat(string format, params object[] args) { }
        public static void LogException(Exception exception) { }
        public static void LogException(Exception exception, Object context) { }
        public static void LogAssertion(object message) { }
        public static void Assert(bool condition) { }
        public static void Assert(bool condition, object message) { }
        public static void Assert(bool condition, string message) { }
        public static void Assert(bool condition, Object context) { }
        public static void Break() { }
        public static void DrawLine(Vector3 start, Vector3 end) { }
        public static void DrawLine(Vector3 start, Vector3 end, Color color) { }
        public static void DrawLine(Vector3 start, Vector3 end, Color color, float duration) { }
        public static void DrawRay(Vector3 start, Vector3 dir) { }
        public static void DrawRay(Vector3 start, Vector3 dir, Color color) { }
        public static void DrawRay(Vector3 start, Vector3 dir, Color color, float duration) { }
    }

    public sealed class Time
    {
        public static float time => throw null;
        public static double timeAsDouble => throw null;
        public static float timeSinceLevelLoad => throw null;
        public static float deltaTime => throw null;
        public static float fixedTime => throw null;
        public static float unscaledTime => throw null;
        public static double unscaledTimeAsDouble => throw null;
        public static float fixedUnscaledTime => throw null;
        public static float unscaledDeltaTime => throw null;
        public static float fixedUnscaledDeltaTime => throw null;
        public static float fixedDeltaTime { get => throw null; set { } }
        public static float maximumDeltaTime { get => throw null; set { } }
        public static float smoothDeltaTime => throw null;
        public static float maximumParticleDeltaTime { get => throw null; set { } }
        public static float timeScale { get => throw null; set { } }
        public static int frameCount => throw null;
        public static int renderedFrameCount => throw null;
        public static float realtimeSinceStartup => throw null;
        public static double realtimeSinceStartupAsDouble => throw null;
        public static int captureFramerate { get => throw null; set { } }
        public static bool inFixedTimeStep => throw null;
    }

    public sealed class DynamicGI
    {
        public static void UpdateEnvironment() { }
    }

    public struct RefreshRate
    {
        public uint numerator;
        public uint denominator;
        public double value => throw null;
    }

    public struct Resolution
    {
        public int width { get => throw null; set { } }
        public int height { get => throw null; set { } }
        public int refreshRate { get => throw null; set { } }
        public RefreshRate refreshRateRatio { get => throw null; set { } }
    }

    public sealed class Screen
    {
        public static int width => throw null;
        public static int height => throw null;
        public static float dpi => throw null;
        public static Resolution currentResolution => throw null;
        public static Resolution[] resolutions => throw null;
        public static Rect safeArea => throw null;
        public static Rect[] cutouts => throw null;
        public static ScreenOrientation orientation { get => throw null; set { } }
        public static bool autorotateToPortrait { get => throw null; set { } }
        public static bool autorotateToPortraitUpsideDown { get => throw null; set { } }
        public static bool autorotateToLandscapeLeft { get => throw null; set { } }
        public static bool autorotateToLandscapeRight { get => throw null; set { } }
        public static int sleepTimeout { get => throw null; set { } }
        public static bool fullScreen { get => throw null; set { } }
        public static FullScreenMode fullScreenMode { get => throw null; set { } }
        public static float brightness { get => throw null; set { } }
        public static void SetResolution(int width, int height, bool fullscreen) { }
        public static void SetResolution(int width, int height, FullScreenMode fullscreenMode) { }
        public static void SetResolution(int width, int height, FullScreenMode fullscreenMode, RefreshRate preferredRefreshRate) { }
    }

    public struct Touch
    {
        public int fingerId { get => throw null; set { } }
        public Vector2 position { get => throw null; set { } }
        public Vector2 rawPosition { get => throw null; set { } }
        public Vector2 deltaPosition { get => throw null; set { } }
        public float deltaTime { get => throw null; set { } }
        public int tapCount { get => throw null; set { } }
        public TouchPhase phase { get => throw null; set { } }
        public float pressure { get => throw null; set { } }
        public float maximumPossiblePressure { get => throw null; set { } }
        public TouchType type { get => throw null; set { } }
        public float radius { get => throw null; set { } }
    }

    public sealed class Input
    {
        public static bool multiTouchEnabled { get => throw null; set { } }
        public static bool simulateMouseWithTouches { get => throw null; set { } }
        public static bool backButtonLeavesApp { get => throw null; set { } }
        public static bool touchSupported => throw null;
        public static int touchCount => throw null;
        public static Touch[] touches => throw null;
        public static Touch GetTouch(int index) => throw null;
        public static Vector3 mousePosition => throw null;
        public static Vector2 mouseScrollDelta => throw null;
        public static bool mousePresent => throw null;
        public static bool anyKey => throw null;
        public static bool anyKeyDown => throw null;
        public static string inputString => throw null;
        public static Vector3 acceleration => throw null;
        public static bool GetMouseButton(int button) => throw null;
        public static bool GetMouseButtonDown(int button) => throw null;
        public static bool GetMouseButtonUp(int button) => throw null;
        public static bool GetKey(KeyCode key) => throw null;
        public static bool GetKey(string name) => throw null;
        public static bool GetKeyDown(KeyCode key) => throw null;
        public static bool GetKeyDown(string name) => throw null;
        public static bool GetKeyUp(KeyCode key) => throw null;
        public static bool GetKeyUp(string name) => throw null;
        public static float GetAxis(string axisName) => throw null;
        public static float GetAxisRaw(string axisName) => throw null;
        public static bool GetButton(string buttonName) => throw null;
        public static bool GetButtonDown(string buttonName) => throw null;
        public static bool GetButtonUp(string buttonName) => throw null;
        public static void ResetInputAxes() { }
    }

    public static class PlayerPrefs
    {
        public static void SetInt(string key, int value) { }
        public static int GetInt(string key) => throw null;
        public static int GetInt(string key, int defaultValue) => throw null;
        public static void SetFloat(string key, float value) { }
        public static float GetFloat(string key) => throw null;
        public static float GetFloat(string key, float defaultValue) => throw null;
        public static void SetString(string key, string value) { }
        public static string GetString(string key) => throw null;
        public static string GetString(string key, string defaultValue) => throw null;
        public static bool HasKey(string key) => throw null;
        public static void DeleteKey(string key) { }
        public static void DeleteAll() { }
        public static void Save() { }
    }

    public sealed class Resources
    {
        public static Object Load(string path) => throw null;
        public static T Load<T>(string path) where T : Object => throw null;
        public static Object Load(string path, Type systemTypeInstance) => throw null;
        public static Object[] LoadAll(string path) => throw null;
        public static Object[] LoadAll(string path, Type systemTypeInstance) => throw null;
        public static T[] LoadAll<T>(string path) where T : Object => throw null;
        public static ResourceRequest LoadAsync(string path) => throw null;
        public static ResourceRequest LoadAsync<T>(string path) where T : Object => throw null;
        public static ResourceRequest LoadAsync(string path, Type type) => throw null;
        public static T GetBuiltinResource<T>(string path) where T : Object => throw null;
        public static Object GetBuiltinResource(Type type, string path) => throw null;
        public static T[] FindObjectsOfTypeAll<T>() where T : Object => throw null;
        public static void UnloadAsset(Object assetToUnload) { }
        public static AsyncOperation UnloadUnusedAssets() => throw null;
    }

    public sealed class SystemInfo
    {
        public const string unsupportedIdentifier = "n/a";
        public static string deviceModel => throw null;
        public static string deviceName => throw null;
        public static DeviceType deviceType => throw null;
        public static string deviceUniqueIdentifier => throw null;
        public static string operatingSystem => throw null;
        public static OperatingSystemFamily operatingSystemFamily => throw null;
        public static string processorType => throw null;
        public static int processorCount => throw null;
        public static int processorFrequency => throw null;
        public static int systemMemorySize => throw null;
        public static int graphicsMemorySize => throw null;
        public static string graphicsDeviceName => throw null;
        public static string graphicsDeviceVendor => throw null;
        public static string graphicsDeviceVersion => throw null;
        public static GraphicsDeviceType graphicsDeviceType => throw null;
        public static int graphicsShaderLevel => throw null;
        public static bool graphicsMultiThreaded => throw null;
        public static bool supportsShadows => throw null;
        public static bool supportsInstancing => throw null;
        public static bool supportsComputeShaders => throw null;
        public static bool supportsAudio => throw null;
        public static bool supportsVibration => throw null;
        public static bool supportsGyroscope => throw null;
        public static bool supportsAccelerometer => throw null;
        public static bool supports2DArrayTextures => throw null;
        public static int maxTextureSize => throw null;
        public static int supportedRenderTargetCount => throw null;
        public static float batteryLevel => throw null;
        public static BatteryStatus batteryStatus => throw null;
        public static bool SupportsRenderTextureFormat(RenderTextureFormat format) => throw null;
        public static bool SupportsTextureFormat(TextureFormat format) => throw null;
    }

    public static class JsonUtility
    {
        public static string ToJson(object obj) => throw null;
        public static string ToJson(object obj, bool prettyPrint) => throw null;
        public static T FromJson<T>(string json) => throw null;
        public static object FromJson(string json, Type type) => throw null;
        public static void FromJsonOverwrite(string json, object objectToOverwrite) { }
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string htmlString, out Color color) => throw null;
        public static string ToHtmlStringRGB(Color color) => throw null;
        public static string ToHtmlStringRGBA(Color color) => throw null;
    }

    public struct LayerMask
    {
        public int value { get => throw null; set { } }
        public static implicit operator int(LayerMask mask) => throw null;
        public static implicit operator LayerMask(int intVal) => throw null;
        public static string LayerToName(int layer) => throw null;
        public static int NameToLayer(string layerName) => throw null;
        public static int GetMask(params string[] layerNames) => throw null;
    }

    public class GUIUtility
    {
        public static string systemCopyBuffer { get => throw null; set { } }
        public static int hotControl { get => throw null; set { } }
        public static int keyboardControl { get => throw null; set { } }
        public static void ExitGUI() { }
    }

    public sealed class Handheld
    {
        public static void Vibrate() { }
    }

    public class AndroidJavaObject : IDisposable
    {
        public AndroidJavaObject(string className, params object[] args) { }
        protected AndroidJavaObject() { }
        public void Dispose() { }
        public void Call(string methodName, params object[] args) { }
        public ReturnType Call<ReturnType>(string methodName, params object[] args) => throw null;
        public void CallStatic(string methodName, params object[] args) { }
        public ReturnType CallStatic<ReturnType>(string methodName, params object[] args) => throw null;
        public FieldType Get<FieldType>(string fieldName) => throw null;
        public void Set<FieldType>(string fieldName, FieldType val) { }
        public FieldType GetStatic<FieldType>(string fieldName) => throw null;
        public void SetStatic<FieldType>(string fieldName, FieldType val) { }
        public IntPtr GetRawObject() => throw null;
        public IntPtr GetRawClass() => throw null;
    }

    public class AndroidJavaClass : AndroidJavaObject
    {
        public AndroidJavaClass(string className) { }
    }

    public class AndroidJavaProxy
    {
        public readonly AndroidJavaClass javaInterface;
        public AndroidJavaProxy(string javaInterface) { }
    }

    public abstract class ScriptableObject : Object
    {
        public static ScriptableObject CreateInstance(Type type) => throw null;
        public static T CreateInstance<T>() where T : ScriptableObject => throw null;
    }

    public sealed class Animator : Behaviour
    {
        public float speed { get => throw null; set { } }
        public void Play(string stateName) { }
        public void SetTrigger(string name) { }
        public void SetBool(string name, bool value) { }
        public void SetFloat(string name, float value) { }
        public void SetInteger(string name, int value) { }
    }

    public static class Physics
    {
        public static Vector3 gravity { get => throw null; set { } }
        public static bool autoSyncTransforms { get => throw null; set { } }
        public static bool Raycast(Vector3 origin, Vector3 direction) => throw null;
        public static bool Raycast(Vector3 origin, Vector3 direction, float maxDistance) => throw null;
        public static bool Raycast(Ray ray, out RaycastHit hitInfo) => throw null;
        public static bool Raycast(Ray ray, out RaycastHit hitInfo, float maxDistance) => throw null;
        public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hitInfo, float maxDistance) => throw null;
    }

    public struct RaycastHit
    {
        public Vector3 point { get => throw null; set { } }
        public Vector3 normal { get => throw null; set { } }
        public float distance { get => throw null; set { } }
        public Collider collider => throw null;
        public Transform transform => throw null;
    }
}
