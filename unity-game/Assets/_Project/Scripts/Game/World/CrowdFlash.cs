// LR / Istanbul Sokak Yarislari - Seyircilerin telefon flaslari: rastgele noktada kisa beyaz parlama.
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class CrowdFlash : MonoBehaviour
    {
        const int Count = 5;
        readonly MeshRenderer[] _mr = new MeshRenderer[Count];
        readonly float[] _next = new float[Count];
        static Material _mat;   // butun seyirci gruplari paylasir

        void Awake()
        {
            if (_mat == null) _mat = LRMaterials.Additive(LRMaterials.Radial, new Color(1.6f, 1.7f, 2f, 1f));
            // grup kopyalandiysa eski parlamalari at (bitisteki ikinci grup)
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (transform.GetChild(i).name == "ExtrasFlas") Destroy(transform.GetChild(i).gameObject);
            for (int i = 0; i < Count; i++)
            {
                var g = new GameObject("ExtrasFlas");
                g.transform.SetParent(transform, false);
                g.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                g.AddComponent<MeshFilter>().sharedMesh = WorldManager.SharedQuad;
                var mr = g.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                g.SetActive(false);
                _mr[i] = mr;
                _next[i] = Random.Range(0.2f, 3f);
            }
        }

        void Update()
        {
            for (int i = 0; i < Count; i++)
            {
                _next[i] -= Time.deltaTime;
                if (_next[i] > 0f) continue;
                var g = _mr[i].gameObject;
                if (g.activeSelf) { g.SetActive(false); _next[i] = Random.Range(0.8f, 4f); continue; }
                float s = Random.Range(0.5f, 1.1f);
                g.transform.localPosition = new Vector3(-7.1f, Random.Range(1.35f, 1.8f), Random.Range(-12f, 10f));
                g.transform.localScale = new Vector3(s, s, 1f);
                g.SetActive(true);
                _next[i] = 0.07f;
            }
        }
    }
}
