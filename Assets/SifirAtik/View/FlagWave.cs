using System.Collections.Generic;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Avludaki sabit Türk bayrağının yerine rüzgârda dalgalananını asar. Okulun mesh dosyası değişmez, yalnızca bellekteki kopyası düzenlenir.</summary>
    public class FlagWave : MonoBehaviour
    {
        const float H = 1.42f, W = H * 1.5f; static readonly Vector3 Pole = new(8.06f, 8.5f, 1.5f); Transform cloth; Mesh copy, grid; static readonly int Power = Shader.PropertyToID("_Guc"), Phase = Shader.PropertyToID("_Faz"); Material mat; float phase, power = .3f;
        void Start()
        {
            var sh = Resources.Load<Shader>("Bayrak"); var env = Game.I.map.transform.Find("Cevre"); var yard = env ? env.Find("Avlu") : null; var mf = yard ? yard.GetComponent<MeshFilter>() : null; if (!sh || !mf || !mf.sharedMesh || !mf.sharedMesh.isReadable || !Cut(mf)) { enabled = false; return; }
            var g = new GameObject("Türk bayrağı"); g.transform.SetParent(yard, false); g.transform.position = Pole; cloth = g.transform; g.AddComponent<MeshFilter>().sharedMesh = grid = Cloth(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat = new Material(sh); mat.SetFloat("_Boy", H);
        }
        /// <summary>Sabit bayrağın üçgenlerini çıkarır. Yandaki direğin 8,5 metredeki kapağı bayrakla aynı hizada durduğu için korunur.</summary>
        bool Cut(MeshFilter mf)
        {
            var src = mf.sharedMesh; var p = src.vertices; bool In(int i) { var a = p[i]; return a.x > 8.05f && a.x < 10.75f && a.y > 7.95f && a.y < 9.75f && Mathf.Abs(a.z - 1.5f) < .12f && !(Mathf.Abs(a.x - 9.8f) < .08f && Mathf.Abs(a.y - 8.5f) < .005f); }
            copy = Instantiate(src); int cut = 0; var keep = new List<int>();
            for (int s = 0; s < src.subMeshCount; s++) { var t = src.GetTriangles(s); keep.Clear(); for (int i = 0; i < t.Length; i += 3) { if (In(t[i]) && In(t[i + 1]) && In(t[i + 2])) { cut++; continue; } keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); } copy.SetTriangles(keep, s); }
            if (cut == 0) { Destroy(copy); return false; } mf.sharedMesh = copy; return true;
        }
        static Mesh Cloth()
        {
            const int nx = 36, ny = 20; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); for (int y = 0; y <= ny; y++) for (int x = 0; x <= nx; x++) { float a = x / (float)nx, b = y / (float)ny; v.Add(new Vector3(a * W, b * H, 0)); uv.Add(new Vector2(a, b)); if (x < nx && y < ny) { int i = y * (nx + 1) + x, j = i + nx + 1; t.Add(i); t.Add(j); t.Add(j + 1); t.Add(i); t.Add(j + 1); t.Add(i + 1); } }
            var m = new Mesh { name = "Bayrak" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.bounds = new Bounds(Vector3.zero, Vector3.one * 7); return m;
        }
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f), w = Weather.Wind.magnitude; if (Game.I.Speed <= 0) dt *= .4f; // oyun dururken bayrak donup kalmaz
            power = Mathf.Lerp(power, Mathf.Clamp01(.12f + w / 13), 1 - Mathf.Exp(-dt * 1.5f)); phase = (phase + dt * Mathf.Lerp(1.6f, 9, power)) % 628.3185f; mat.SetFloat(Power, power); mat.SetFloat(Phase, phase);
            if (w > .2f) { float yaw = -Mathf.Atan2(Weather.Wind.z, Weather.Wind.x) * Mathf.Rad2Deg; cloth.rotation = Quaternion.Slerp(cloth.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-dt * 1.2f)); }
        }
        void OnDestroy() { if (copy) Destroy(copy); if (grid) Destroy(grid); if (mat) Destroy(mat); }
    }
}
