using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace SifirAtik
{
    /// <summary>Havanın görünen yüzü: bulut, sis, yağış, rüzgâr, şimşek. Hava değişince bütün değerler yumuşakça yeni yerine kayar.</summary>
    public class Weather : MonoBehaviour
    {
        struct Look { public float cover, dim, fog, wind, grey, rain, snow, sat; }
        static readonly Look[] Looks =
        {
            new() { cover = .20f, dim = 1, fog = .02f, wind = 2, grey = 0, sat = 6 }, new() { cover = .60f, dim = .74f, fog = .08f, wind = 4, grey = .4f, sat = -4 }, new() { cover = .55f, dim = .6f, fog = .72f, wind = .7f, grey = .6f, sat = -16 },
            new() { cover = .92f, dim = .42f, fog = .26f, wind = 6, grey = .82f, rain = .6f, sat = -12 }, new() { cover = 1, dim = .27f, fog = .36f, wind = 17, grey = 1, rain = 1, sat = -20 },
            new() { cover = .86f, dim = .62f, fog = .28f, wind = 2.5f, grey = .75f, snow = .65f, sat = -8 }, new() { cover = 1, dim = .42f, fog = .62f, wind = 13, grey = .95f, snow = 1, sat = -16 },
            new() { cover = .74f, dim = .62f, fog = .2f, wind = 3.5f, grey = .6f, rain = .2f, sat = -8 }, new() { cover = .45f, dim = .88f, fog = .05f, wind = 12.5f, grey = .22f, sat = 0 }, new() { cover = .06f, dim = 1.12f, fog = .14f, wind = 1.2f, grey = 0, sat = 9 },
            new() { cover = .3f, dim = .86f, fog = .22f, wind = 1.6f, grey = .3f, sat = -12 }, new() { cover = .7f, dim = .6f, fog = .34f, wind = 6.5f, grey = .7f, snow = .12f, sat = -20 }, new() { cover = 1, dim = .3f, fog = .42f, wind = 9, grey = 1, rain = 1, sat = -20 }
        };
        /// <summary>Güneşin kısılması, gökyüzünün grileşmesi, bulut örtüsü ve genel sis; ışığı DayNight ayarlar.</summary>
        public static float Dim = 1, Grey, Cover, Fog, Flash, Rain, Clock; public static Vector3 Wind;
        Look now; bool first = true; float strike = 6, thunder = -1, pulse, windTurn; int loads; Material rain, snow, ring, leaf; readonly List<GameObject> layers = new();
        ColorAdjustments color; WhiteBalance white; Bloom bloom; const float H = 34;
        static readonly int Amount = Shader.PropertyToID("_Miktar");

        void Start()
        {
            Dim = 1; Flash = 0; var fog = Resources.Load<Shader>("Sis");
            if (fog)
            {
                var m = new Mesh { name = "sis", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, bounds = new Bounds(Vector3.zero, Vector3.one * 5000) }; Put("Sis", m, new Material(fog));
            }
            rain = Layer("Yagmur", 0, 7000); ring = Layer("Halka", 2, 2600); snow = Layer("Kar", 1, 7500); leaf = Layer("Yaprak", 3, 520);
            var v = new GameObject("Hava tonu").AddComponent<Volume>(); v.transform.SetParent(transform); v.isGlobal = true; v.priority = 10; var pr = v.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            color = pr.Add<ColorAdjustments>(); color.saturation.overrideState = color.contrast.overrideState = true; white = pr.Add<WhiteBalance>(); white.temperature.overrideState = true; bloom = pr.Add<Bloom>(); bloom.intensity.overrideState = true;
        }
        GameObject Put(string name, Mesh m, Material mat)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; return g;
        }
        /// <summary>Yalnızca açık havaya düşen dörtgenler; hareketi Yagis.shader yapar.</summary>
        Material Layer(string name, int kind, int n)
        {
            var sh = Resources.Load<Shader>("Yagis"); if (!sh) return null; var map = Game.I.map; var v = new List<Vector3>(); var k = new List<Vector4>(); var r = new List<Vector2>(); var t = new List<int>(); float w = kind == 1 || kind == 0 ? 120 : 82, d0 = kind == 3 || kind == 2 ? -66 : -90, d1 = kind == 3 || kind == 2 ? 58 : 95;
            bool Inside(Vector3 p) { for (int f = 0; f < 3; f++) { int z = map.ZoneAt(new Vector3(p.x, f * SchoolMap.FloorH, p.z), f, 0); if (z >= 0 && !map.zones[z].Outdoor) return true; } return false; }
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(Random.Range(-w, w), Random.value, Random.Range(d0, d1)); if (Inside(p)) continue; var rn = new Vector2(Random.value, Random.value); int b = v.Count;
                for (int c = 0; c < 4; c++) { v.Add(p); r.Add(rn); k.Add(new Vector4(c == 0 || c == 1 ? -1 : 1, c == 0 || c == 3 ? -1 : 1, 0, 0)); }
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetUVs(0, k); m.SetUVs(1, r); m.SetTriangles(t, 0); m.bounds = new Bounds(new Vector3(0, H / 2, 0), new Vector3(320, H + 20, 260));
            var mat = new Material(sh); mat.SetFloat("_Tur", kind); mat.SetFloat("_Boy", H); layers.Add(Put(name, m, mat)); return mat;
        }
        void Set(int i, Material m, float a) { if (!m) return; layers[i].SetActive(a > .01f); m.SetFloat(Amount, a); }

        void Update()
        {
            var g = Game.I; float dt = Mathf.Min(Time.unscaledDeltaTime, .1f), sp = g.Speed, run = sp <= 0 ? 0 : sp < 2 ? 1 : sp < 5 ? 1.6f : 2.4f; if (loads != g.loads) { loads = g.loads; first = true; }
            var to = Looks[(int)g.hava]; float e = first ? 1 : 1 - Mathf.Exp(-dt * (.12f + run * .22f)); first = false; float L(float a, float b) => Mathf.Lerp(a, b, e);
            now = new Look { cover = L(now.cover, to.cover), dim = L(now.dim, to.dim), fog = L(now.fog, to.fog), wind = L(now.wind, to.wind), grey = L(now.grey, to.grey), rain = L(now.rain, to.rain), snow = L(now.snow, to.snow), sat = L(now.sat, to.sat) };
            Clock = (Clock + dt * run) % 7200; Dim = now.dim; Grey = now.grey; Cover = now.cover; Fog = now.fog; Rain = now.rain;
            windTurn = 25 + 30 * Mathf.Sin(Clock * .011f); Wind = Quaternion.Euler(0, windTurn, 0) * Vector3.right * (now.wind * (1 + .3f * Mathf.Sin(Clock * .9f) * Mathf.Sin(Clock * .37f)));
            float rs = Mathf.InverseLerp(.04f, 1, now.rain); Set(0, rain, rs); Set(1, ring, rs * .9f); Set(2, snow, Mathf.InverseLerp(.04f, 1, now.snow));
            Set(3, leaf, Mathf.Clamp01((g.Season == 0 ? .28f : g.Season == 1 ? 0 : .05f) + Mathf.InverseLerp(6, 17, now.wind) * (g.Season == 1 ? .15f : .7f)));
            Storm(g, dt, sp > 0);
            float dark = DayNight.Dark(g.minute % 1440), m = g.minute % 1440, gold = Mathf.Max(1 - Mathf.Abs(m - 440) / 70, 1 - Mathf.Abs(m - 1060) / 75); if (!color) return;
            color.saturation.value = now.sat - dark * 6; color.contrast.value = 5 - now.fog * 8; white.temperature.value = Mathf.Clamp01(gold) * 14 * (1 - now.grey) - now.grey * 7 - dark * 5; bloom.intensity.value = .25f + dark * .4f + Mathf.Clamp01(gold) * .15f;
        }
        /// <summary>Uzakta yumuşak şimşek, ardından gök gürültüsü.</summary>
        void Storm(Game g, float dt, bool run)
        {
            pulse = Mathf.MoveTowards(pulse, 0, dt * 1.6f); Flash = pulse * pulse * .55f; if (!run) return;
            if (thunder > 0 && (thunder -= dt) <= 0) Ambience.Thunder(); if (g.hava is not (Hava.Firtina or Hava.Sel) || now.rain < .75f) return;
            if ((strike -= dt) <= 0) { strike = Random.Range(8f, 19); pulse = Random.Range(.6f, 1); thunder = Random.Range(.5f, 2.4f); }
        }
    }

    /// <summary>Dosyasız ortam sesleri: yağmur, rüzgâr, gök gürültüsü, gündüz kuşlar, gece cırcır böcekleri.</summary>
    public class Ambience : MonoBehaviour
    {
        const int Rate = 22050; AudioSource rain, wind, birds, night; static AudioSource one; static AudioClip boom;
        void Start()
        {
            rain = Loop("yagmur", 4, (d, r) => { float a = 0, b = 0; for (int i = 0; i < d.Length; i++) { float n = Rnd(r); a += (n - a) * .45f; b += (a - b) * .04f; d[i] = (a - b) * .5f + (r.NextDouble() < .004 ? Rnd(r) * .35f : 0); } });
            wind = Loop("ruzgar", 8, (d, r) => { float a = 0, b = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate, k = .02f + .014f * Mathf.Sin(t * Mathf.PI / 2) + .008f * Mathf.Sin(t * Mathf.PI * 1.25f); a += (Rnd(r) - a) * k; b += (a - b) * k * 1.5f; d[i] = b * 5 * (.7f + .3f * Mathf.Sin(t * Mathf.PI / 2)); } });
            birds = Loop("kuslar", 12, (d, r) => { for (int c = 0; c < 9; c++) { int at = r.Next(d.Length - Rate), n = 2 + r.Next(4); float f = 2600 + (float)r.NextDouble() * 1700, v = .03f + (float)r.NextDouble() * .05f; for (int j = 0; j < n; j++) { float ph = 0; int len = Rate / 11; for (int i = 0; i < len; i++) { float u = i / (float)len; ph += (f + 700 * Mathf.Sin(u * 5)) / Rate * 6.283f; int q = at + j * Rate / 7 + i; if (q < d.Length) d[q] += Mathf.Sin(ph) * Mathf.Sin(u * Mathf.PI) * v; } } } });
            night = Loop("cirlak", 4, (d, r) => { for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate; d[i] = Mathf.Sin(t * 4200 * 6.283f) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 28 * Mathf.PI)), 3) * (t % 1 < .55f ? 1 : 0) * .03f; } });
            one = gameObject.AddComponent<AudioSource>();
        }
        static float Rnd(System.Random r) => (float)r.NextDouble() * 2 - 1;
        AudioSource Loop(string n, int sec, System.Action<float[], System.Random> fill)
        {   // Sonu başına karışır, döngünün dikişi duyulmaz
            int len = Rate * sec, x = Rate / 2; var d = new float[len + x]; fill(d, new System.Random(n.Length * 977)); for (int i = 0; i < x; i++) { float u = i / (float)x; d[i] = d[i] * u + d[len + i] * (1 - u); }
            var c = AudioClip.Create(n, len, 1, Rate, false); c.SetData(d[..len], 0); var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.volume = 0; s.Play(); return s;
        }
        public static void Thunder()
        {
            if (!one) return; if (!boom)
            {
                var d = new float[Rate * 4]; var r = new System.Random(5); float a = 0, b = 0; for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate; a += (Rnd(r) - a) * .05f; b += (a - b) * .06f; d[i] = Mathf.Clamp(b * 9 * Mathf.Exp(-t * 1.1f) * Mathf.Min(1, t * 14) * (.65f + .35f * Mathf.Sin(t * 17 + Mathf.Sin(t * 5) * 3)), -.9f, .9f); }
                boom = AudioClip.Create("gok", d.Length, 1, Rate, false); boom.SetData(d, 0);
            }
            one.pitch = Random.Range(.8f, 1.1f); one.PlayOneShot(boom, .7f);
        }
        void Update()
        {
            var g = Game.I; float k = g.Speed > 0 ? 1 : .35f, dark = DayNight.Dark(g.minute % 1440), calm = 1 - Weather.Grey, w = Weather.Wind.magnitude, e = Time.unscaledDeltaTime * .8f; bool warm = g.Season != 1;
            void V(AudioSource s, float v) => s.volume = Mathf.MoveTowards(s.volume, v * k, e); V(rain, Weather.Rain * .5f); V(wind, Mathf.InverseLerp(3, 18, w) * .7f); V(birds, warm ? calm * (1 - dark) * .3f : 0); V(night, warm ? calm * dark * .35f : 0);
        }
    }
}
