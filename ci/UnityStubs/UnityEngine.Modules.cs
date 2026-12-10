// CI-only compile stubs: UnityEngine.Video, UnityEngine.SceneManagement, UnityEngine.Networking.
#pragma warning disable 0660, 0661, 0067, 0649, 0169, 0414, 0108, 0114, 1591
using System;
using System.Collections.Generic;

namespace UnityEngine.Video
{
    public enum VideoSource { VideoClip = 0, Url = 1 }
    public enum VideoRenderMode { CameraFarPlane = 0, CameraNearPlane = 1, RenderTexture = 2, MaterialOverride = 3, APIOnly = 4 }
    public enum VideoAspectRatio { NoScaling = 0, FitVertically = 1, FitHorizontally = 2, FitInside = 3, FitOutside = 4, Stretch = 5 }
    public enum VideoAudioOutputMode { None = 0, AudioSource = 1, Direct = 2, APIOnly = 3 }
    public enum VideoTimeSource { AudioDSPTimeSource = 0, GameTimeSource = 1 }
    public enum VideoTimeReference { Freerun = 0, InternalTime = 1, ExternalTime = 2 }
    public enum Video3DLayout { No3D = 0, SideBySide3D = 1, OverUnder3D = 2 }

    public sealed class VideoClip : Object
    {
        public string originalPath => throw null;
        public ulong frameCount => throw null;
        public double frameRate => throw null;
        public double length => throw null;
        public uint width => throw null;
        public uint height => throw null;
    }

    public sealed class VideoPlayer : Behaviour
    {
        public delegate void EventHandler(VideoPlayer source);
        public delegate void ErrorEventHandler(VideoPlayer source, string message);
        public delegate void FrameReadyEventHandler(VideoPlayer source, long frameIdx);
        public delegate void TimeEventHandler(VideoPlayer source, double seconds);
        public VideoSource source { get => throw null; set { } }
        public string url { get => throw null; set { } }
        public VideoClip clip { get => throw null; set { } }
        public VideoRenderMode renderMode { get => throw null; set { } }
        public Camera targetCamera { get => throw null; set { } }
        public RenderTexture targetTexture { get => throw null; set { } }
        public Renderer targetMaterialRenderer { get => throw null; set { } }
        public string targetMaterialProperty { get => throw null; set { } }
        public VideoAspectRatio aspectRatio { get => throw null; set { } }
        public float targetCameraAlpha { get => throw null; set { } }
        public Video3DLayout targetCamera3DLayout { get => throw null; set { } }
        public Texture texture => throw null;
        public bool isPrepared => throw null;
        public bool waitForFirstFrame { get => throw null; set { } }
        public bool playOnAwake { get => throw null; set { } }
        public bool isPlaying => throw null;
        public bool isPaused => throw null;
        public bool canSetTime => throw null;
        public double time { get => throw null; set { } }
        public long frame { get => throw null; set { } }
        public double clockTime => throw null;
        public bool canStep => throw null;
        public bool canSetPlaybackSpeed => throw null;
        public float playbackSpeed { get => throw null; set { } }
        public bool isLooping { get => throw null; set { } }
        public bool canSetTimeSource => throw null;
        public VideoTimeSource timeSource { get => throw null; set { } }
        public VideoTimeReference timeReference { get => throw null; set { } }
        public double externalReferenceTime { get => throw null; set { } }
        public bool canSetSkipOnDrop => throw null;
        public bool skipOnDrop { get => throw null; set { } }
        public ulong frameCount => throw null;
        public float frameRate => throw null;
        public double length => throw null;
        public uint width => throw null;
        public uint height => throw null;
        public uint pixelAspectRatioNumerator => throw null;
        public uint pixelAspectRatioDenominator => throw null;
        public ushort audioTrackCount => throw null;
        public static ushort controlledAudioTrackMaxCount => throw null;
        public ushort controlledAudioTrackCount { get => throw null; set { } }
        public VideoAudioOutputMode audioOutputMode { get => throw null; set { } }
        public bool canSetDirectAudioVolume => throw null;
        public bool sendFrameReadyEvents { get => throw null; set { } }
        public void Prepare() { }
        public void Play() { }
        public void Pause() { }
        public void Stop() { }
        public void StepForward() { }
        public string GetAudioLanguageCode(ushort trackIndex) => throw null;
        public ushort GetAudioChannelCount(ushort trackIndex) => throw null;
        public void EnableAudioTrack(ushort trackIndex, bool enabled) { }
        public bool IsAudioTrackEnabled(ushort trackIndex) => throw null;
        public float GetDirectAudioVolume(ushort trackIndex) => throw null;
        public void SetDirectAudioVolume(ushort trackIndex, float volume) { }
        public bool GetDirectAudioMute(ushort trackIndex) => throw null;
        public void SetDirectAudioMute(ushort trackIndex, bool mute) { }
        public AudioSource GetTargetAudioSource(ushort trackIndex) => throw null;
        public void SetTargetAudioSource(ushort trackIndex, AudioSource source) { }
        public event EventHandler prepareCompleted { add { } remove { } }
        public event EventHandler loopPointReached { add { } remove { } }
        public event EventHandler started { add { } remove { } }
        public event EventHandler frameDropped { add { } remove { } }
        public event ErrorEventHandler errorReceived { add { } remove { } }
        public event EventHandler seekCompleted { add { } remove { } }
        public event TimeEventHandler clockResyncOccurred { add { } remove { } }
        public event FrameReadyEventHandler frameReady { add { } remove { } }
    }
}

namespace UnityEngine.SceneManagement
{
    using UnityEngine.Events;

    public enum LoadSceneMode { Single = 0, Additive = 1 }
    public enum UnloadSceneOptions { None = 0, UnloadAllEmbeddedSceneObjects = 1 }

    public struct Scene : IEquatable<Scene>
    {
        public int handle => throw null;
        public string path => throw null;
        public string name { get => throw null; set { } }
        public bool isLoaded => throw null;
        public int buildIndex => throw null;
        public bool isDirty => throw null;
        public int rootCount => throw null;
        public bool isSubScene { get => throw null; set { } }
        public bool IsValid() => throw null;
        public GameObject[] GetRootGameObjects() => throw null;
        public void GetRootGameObjects(List<GameObject> rootGameObjects) { }
        public static bool operator ==(Scene lhs, Scene rhs) => throw null;
        public static bool operator !=(Scene lhs, Scene rhs) => throw null;
        public override bool Equals(object other) => throw null;
        public bool Equals(Scene other) => throw null;
        public override int GetHashCode() => throw null;
    }

    public class SceneManager
    {
        public static int sceneCount => throw null;
        public static int sceneCountInBuildSettings => throw null;
        public static Scene GetActiveScene() => throw null;
        public static bool SetActiveScene(Scene scene) => throw null;
        public static Scene GetSceneAt(int index) => throw null;
        public static Scene GetSceneByName(string name) => throw null;
        public static Scene GetSceneByPath(string scenePath) => throw null;
        public static Scene GetSceneByBuildIndex(int buildIndex) => throw null;
        public static Scene CreateScene(string sceneName) => throw null;
        public static void LoadScene(string sceneName) { }
        public static void LoadScene(int sceneBuildIndex) { }
        public static void LoadScene(string sceneName, LoadSceneMode mode) { }
        public static void LoadScene(int sceneBuildIndex, LoadSceneMode mode) { }
        public static AsyncOperation LoadSceneAsync(string sceneName) => throw null;
        public static AsyncOperation LoadSceneAsync(int sceneBuildIndex) => throw null;
        public static AsyncOperation LoadSceneAsync(string sceneName, LoadSceneMode mode) => throw null;
        public static AsyncOperation UnloadSceneAsync(string sceneName) => throw null;
        public static AsyncOperation UnloadSceneAsync(Scene scene) => throw null;
        public static void MoveGameObjectToScene(GameObject go, Scene scene) { }
        public static event UnityAction<Scene, LoadSceneMode> sceneLoaded { add { } remove { } }
        public static event UnityAction<Scene> sceneUnloaded { add { } remove { } }
        public static event UnityAction<Scene, Scene> activeSceneChanged { add { } remove { } }
    }
}

namespace UnityEngine.Networking
{
    public class DownloadHandler : IDisposable
    {
        public string text => throw null;
        public byte[] data => throw null;
        public bool isDone => throw null;
        public string error => throw null;
        public void Dispose() { }
    }
    public sealed class DownloadHandlerBuffer : DownloadHandler { public DownloadHandlerBuffer() { } }
    public sealed class DownloadHandlerTexture : DownloadHandler
    {
        public DownloadHandlerTexture() { }
        public DownloadHandlerTexture(bool readable) { }
        public Texture2D texture => throw null;
        public static Texture2D GetContent(UnityWebRequest www) => throw null;
    }
    public class UploadHandler : IDisposable { public void Dispose() { } }
    public sealed class UploadHandlerRaw : UploadHandler { public UploadHandlerRaw(byte[] data) { } public string contentType { get => throw null; set { } } }
    public class UnityWebRequestAsyncOperation : AsyncOperation { public UnityWebRequest webRequest => throw null; }

    public class UnityWebRequest : IDisposable
    {
        public enum Result { InProgress = 0, Success = 1, ConnectionError = 2, ProtocolError = 3, DataProcessingError = 4 }
        public const string kHttpVerbGET = "GET";
        public const string kHttpVerbPOST = "POST";
        public UnityWebRequest() { }
        public UnityWebRequest(string url) { }
        public UnityWebRequest(string url, string method) { }
        public UnityWebRequest(string url, string method, DownloadHandler downloadHandler, UploadHandler uploadHandler) { }
        public string url { get => throw null; set { } }
        public string method { get => throw null; set { } }
        public int timeout { get => throw null; set { } }
        public string error => throw null;
        public Result result => throw null;
        public bool isDone => throw null;
        public long responseCode => throw null;
        public float downloadProgress => throw null;
        public float uploadProgress => throw null;
        public DownloadHandler downloadHandler { get => throw null; set { } }
        public UploadHandler uploadHandler { get => throw null; set { } }
        public UnityWebRequestAsyncOperation SendWebRequest() => throw null;
        public void Abort() { }
        public void Dispose() { }
        public void SetRequestHeader(string name, string value) { }
        public string GetResponseHeader(string name) => throw null;
        public Dictionary<string, string> GetResponseHeaders() => throw null;
        public static UnityWebRequest Get(string uri) => throw null;
        public static UnityWebRequest Post(string uri, string postData, string contentType) => throw null;
        public static UnityWebRequest Head(string uri) => throw null;
        public static string EscapeURL(string s) => throw null;
    }
}
