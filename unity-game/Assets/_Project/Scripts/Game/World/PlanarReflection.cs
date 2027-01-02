// LR / Istanbul Sokak Yarislari - Islak asfalt icin duzlemsel yansima (y = 0 duzlemi).
// Ayna kamera, ana kameranin yansimasini yarim cozunurlukte bir RenderTexture'a cizer;
// LR/WetRoad shader'i bunu ekran koordinatiyla okur (_LRReflTex).
using UnityEngine;

namespace LR.Game
{
    [RequireComponent(typeof(Camera))]
    public sealed class PlanarReflection : MonoBehaviour
    {
        public float PlaneY = 0f;
        public float ResolutionScale = 0.5f;
        public bool HalfRate;      // en hafif kademe: yansima iki karede bir cizilir
        public LayerMask Mask = ~0;
        public float FarClip = 320f;

        Camera _cam, _refl;
        RenderTexture _rt;
        static bool _rendering;

        void OnEnable()
        {
            _cam = GetComponent<Camera>();
            Shader.SetGlobalFloat("_LRReflOn", 1f);
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat("_LRReflOn", 0f);
            Shader.SetGlobalTexture("_LRReflTex", Texture2D.blackTexture);   // yok edilen RT'ye isaret kalmasin
            if (_rt != null) { _rt.Release(); Destroy(_rt); _rt = null; }
            if (_refl != null) Destroy(_refl.gameObject);
        }

        void EnsureTargets()
        {
            int w = Mathf.Max(64, (int)(Screen.width * ResolutionScale));
            int h = Mathf.Max(64, (int)(Screen.height * ResolutionScale));
            if (_rt == null || _rt.width != w || _rt.height != h)
            {
                if (_rt != null) { _rt.Release(); Destroy(_rt); }
                var fmt = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR) ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
                _rt = new RenderTexture(w, h, 16, fmt);
                _rt.name = "LR_PlanarReflection";
                _rt.useMipMap = false;
                _rt.Create();
                Shader.SetGlobalTexture("_LRReflTex", _rt);
            }
            if (_refl == null)
            {
                var go = new GameObject("ReflectionCamera");
                go.hideFlags = HideFlags.DontSave;
                _refl = go.AddComponent<Camera>();
                _refl.enabled = false;
            }
        }

        void OnPreCull()
        {
            if (_rendering || _cam == null || !_cam.isActiveAndEnabled) return;
            if (HalfRate && _rt != null && (Time.frameCount & 1) == 1) return;
            EnsureTargets();
            _rendering = true;

            _refl.CopyFrom(_cam);
            _refl.cullingMask = Mask;
            _refl.farClipPlane = Mathf.Min(_cam.farClipPlane, FarClip);
            _refl.targetTexture = _rt;
            _refl.allowMSAA = false;
            _refl.useOcclusionCulling = false;
            _refl.renderingPath = RenderingPath.Forward;

            Vector3 pos = new Vector3(0, PlaneY, 0);
            Vector3 normal = Vector3.up;
            float d = -Vector3.Dot(normal, pos);
            Vector4 plane = new Vector4(normal.x, normal.y, normal.z, d);
            Matrix4x4 R = Reflection(plane);
            _refl.worldToCameraMatrix = _cam.worldToCameraMatrix * R;
            Vector4 clip = CameraSpacePlane(_refl, pos, normal, 0.05f);
            _refl.projectionMatrix = _cam.CalculateObliqueMatrix(clip);

            bool oldInvert = GL.invertCulling;
            GL.invertCulling = !oldInvert;
            // yansima golgesiz ve tek piksel isikla cizilir: bulanik yolda fark gorunmez, maliyet yariya iner
            int lights = QualitySettings.pixelLightCount;
            float shadow = QualitySettings.shadowDistance;
            QualitySettings.pixelLightCount = Mathf.Min(1, lights);
            QualitySettings.shadowDistance = 0f;
            _refl.Render();
            QualitySettings.pixelLightCount = lights;
            QualitySettings.shadowDistance = shadow;
            GL.invertCulling = oldInvert;
            _rendering = false;
        }

        static Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float offset)
        {
            Vector3 p = pos + normal * offset;
            Matrix4x4 m = cam.worldToCameraMatrix;
            Vector3 cp = m.MultiplyPoint(p);
            Vector3 cn = m.MultiplyVector(normal).normalized;
            return new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(cp, cn));
        }

        static Matrix4x4 Reflection(Vector4 p)
        {
            var m = Matrix4x4.identity;
            m.m00 = 1F - 2F * p[0] * p[0]; m.m01 = -2F * p[0] * p[1]; m.m02 = -2F * p[0] * p[2]; m.m03 = -2F * p[3] * p[0];
            m.m10 = -2F * p[1] * p[0]; m.m11 = 1F - 2F * p[1] * p[1]; m.m12 = -2F * p[1] * p[2]; m.m13 = -2F * p[3] * p[1];
            m.m20 = -2F * p[2] * p[0]; m.m21 = -2F * p[2] * p[1]; m.m22 = 1F - 2F * p[2] * p[2]; m.m23 = -2F * p[3] * p[2];
            m.m30 = 0F; m.m31 = 0F; m.m32 = 0F; m.m33 = 1F;
            return m;
        }
    }
}
