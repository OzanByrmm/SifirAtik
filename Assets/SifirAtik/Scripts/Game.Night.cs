using System;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Okul 18:00'de kapanır; gece saat hızlı akar, çalışanlar evdedir, robotlar temizliğe devam eder.</summary>
    public partial class Game
    {
        public const int NightRate = 6, Morning = 24 * 60 + Data.DayStart;
        [NonSerialized] public bool night;
        public void StartNight()
        {
            if (!dayOver || gameOver) return; dayOver = false; night = true; minute = Data.DayEnd; ledger.Clear(); UseHalls(); NightIn(); version++;
        }
        void NightIn()
        {
            foreach (var c in collectors) if (!c.robot && !c.away) c.GoHome();
            foreach (var s in sorters) { Deselect(s); s.gameObject.SetActive(false); }
            foreach (var s in students) { Deselect(s); s.StopAllCoroutines(); s.attending = false; s.gameObject.SetActive(false); }
        }
        void NightOut()
        {
            night = false; foreach (var c in collectors) if (!c.away) c.gameObject.SetActive(true);
            foreach (var s in sorters) s.gameObject.SetActive(true); foreach (var s in students) s.gameObject.SetActive(true);
        }
        static void Deselect(Agent a) { if (Interaction.I && ReferenceEquals(Interaction.I.selected, a)) Interaction.I.Select(null); }
    }

    /// <summary>Güneş, gökyüzü, sokak lambaları ve pencere ışıkları oyun saatine göre değişir.</summary>
    public class DayNight : MonoBehaviour
    {
        struct Key { public float t, sun, sky; public Color light, up, mid, low, fog, top; }
        static Key K(float t, float sun, float sky, string light, string up, string mid, string low, string fog, string top) => new() { t = t, sun = sun, sky = sky, light = Data.Hex(light), up = Data.Hex(up), mid = Data.Hex(mid), low = Data.Hex(low), fog = Data.Hex(fog), top = Data.Hex(top) };
        static Key Night(float t) => K(t, .5f, .16f, "9DB6F2", "4A5C90", "3E4A6E", "2A3146", "26335A", "0A1130");
        // saat, güneş, yansıma, ışık, ortam (üst, orta, alt), ufuk, tepe
        static readonly Key[] Keys =
        {
            Night(0), Night(320), K(365, .35f, .4f, "E59A8A", "6A6E9C", "62607E", "403F52", "A87F8C", "39457F"), K(410, .7f, .75f, "FFB37A", "8E8FB0", "8A7F86", "57525A", "F0BC96", "6480BE"), K(480, 1.3f, 1.1f, "FFE2B8", "B4C4DA", "B8B0A0", "777564", "E3DFD6", "6A9FDA"), K(600, 1.55f, 1.3f, "FFF0D6", "B7CDE0", "B9B7A8", "7A7C68", "C8DDEA", "3F86D2"),
            K(930, 1.55f, 1.3f, "FFF0D6", "B7CDE0", "B9B7A8", "7A7C68", "C8DDEA", "3F86D2"), K(1020, 1.35f, 1.1f, "FFC27A", "C2B4B8", "B9A48E", "776B5C", "EFCFA8", "6088C4"), K(1080, .8f, .7f, "F59A5C", "8F84A4", "84727C", "5A5054", "E3A07A", "4A5A9C"), K(1125, .45f, .4f, "E0785A", "666A98", "5C5876", "3E3C4E", "A56C7C", "2E3470"), Night(1200), Night(1440)
        };
        const float Rise = 350, Set = 1140;
        Light sun; Material sky, glass, bulb; readonly System.Collections.Generic.List<(Light l, float power)> lamps = new(); 

        void Start()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
            var sh = Resources.Load<Shader>("Gokyuzu"); if (sh) RenderSettings.skybox = sky = new Material(sh); RenderSettings.fogStartDistance = 5000; RenderSettings.fogEndDistance = 9000; // sisi artık Sis.shader çizer
            var glow = Resources.Load<Material>("Isik"); var map = Game.I.map;
            if (glow)
            {
                bulb = new Material(glow); glass = new Material(glow);
                foreach (var f in map.facade) foreach (var r in f.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var l = r.sharedMaterials; bool any = false;
                        for (int i = 0; i < l.Length; i++) if (l[i] && l[i].name == "R_35566E_9") { glass.SetColor("_BaseColor", l[i].GetColor("_BaseColor")); glass.SetFloat("_Smoothness", l[i].GetFloat("_Smoothness")); l[i] = glass; any = true; }
                        if (any) r.sharedMaterials = l;
                    }
            }
            foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 4; i++) Lamp(transform, new Vector3(23.4f * s, 2.8f, -17.5f + i * 7), 15, 9, true); // avlu direkleri
            var wc = map.zones[map.Find(ZoneKind.AtikMerkezi)].Center; Lamp(transform, wc + Vector3.up * 4.5f, 24, 22, false); Lamp(transform, new Vector3(0, 5, -53), 20, 16, false); Lamp(transform, new Vector3(65, 6, 19.5f), 22, 18, false);
            foreach (var z in map.zones) if (!z.Outdoor && z.kind is ZoneKind.Koridor or ZoneKind.Kantin or ZoneKind.Spor or ZoneKind.Konferans)
                    for (int i = 0; i < (z.z1 - z.z0 > 30 ? 3 : 1); i++) { bool hall = z.kind is ZoneKind.Spor or ZoneKind.Konferans; float n = z.z1 - z.z0 > 30 ? (i + .5f) / 3 : .5f; Lamp(map.interior[z.floor].transform, new Vector3(z.Center.x, z.Y + (hall ? 9 : 3), Mathf.Lerp(z.z0, z.z1, n)), hall ? 30 : 17, hall ? 45 : 10, false); }
        }
        void Lamp(Transform p, Vector3 pos, float range, float power, bool ball)
        {
            var g = new GameObject("Gece lambası"); g.transform.SetParent(p, false); g.transform.position = pos; var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = range; l.color = Data.Hex("FFD79A"); l.shadows = LightShadows.None; l.intensity = 0; l.enabled = false; lamps.Add((l, power));
            if (!ball || !bulb) return; var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(b.GetComponent<Collider>()); b.transform.SetParent(g.transform, false); b.transform.localScale = Vector3.one * .66f; var r = b.GetComponent<MeshRenderer>(); r.sharedMaterial = bulb; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        /// <summary>0 gündüz, 1 tam karanlık.</summary>
        public static float Dark(float m) => m < 720 ? 1 - Mathf.InverseLerp(390, 450, m) : Mathf.InverseLerp(1035, 1110, m);
        static readonly int Tepe = Shader.PropertyToID("_SaTepe"), Ufuk = Shader.PropertyToID("_SaUfuk"), Gunes = Shader.PropertyToID("_SaGunes"), GunesRenk = Shader.PropertyToID("_SaGunesRenk"), Ay = Shader.PropertyToID("_SaAy"), Acik = Shader.PropertyToID("_SaBulutAcik"), Koyu = Shader.PropertyToID("_SaBulutKoyu"), HavaId = Shader.PropertyToID("_SaHava"), Ruzgar = Shader.PropertyToID("_SaRuzgar"), SisId = Shader.PropertyToID("_SaSis"), Isik = Shader.PropertyToID("_SaIsik");
        static void Put(int id, Color c, float a = 1) { var l = c.linear; Shader.SetGlobalVector(id, new Vector4(l.r, l.g, l.b, a)); }
        /// <summary>Gökyüzü, sis ve yağış gölgelendiricilerinin ortak değerleri.</summary>
        static void SkyValues(float m, Color light, Color ufuk, Color tepe, Color up, float pow, float grey, float flash)
        {
            float f = Mathf.InverseLerp(Rise, Set, m), el = m > Rise && m < Set ? -5 + 60 * Mathf.Sin(f * Mathf.PI) : -12, low = Mathf.Clamp01(1 - Mathf.Abs(el - 5) / 26), day = Mathf.Clamp01((el + 5) / 6), night = Dark(m);
            var dir = -(Quaternion.Euler(el, Mathf.Lerp(-118, 58, f), 0) * Vector3.forward); Shader.SetGlobalVector(Gunes, dir); Shader.SetGlobalVector(Ay, -(Quaternion.Euler(9.5f, 200, 0) * Vector3.forward));
            Put(Tepe, tepe); Put(Ufuk, ufuk); Put(GunesRenk, Color.Lerp(light, Data.Hex("FF8A4A"), low * .55f) * day, low * day * (1 - grey)); float b = Mathf.Lerp(Mathf.Clamp01(pow / 1.3f), .2f, night);
            Put(Acik, Color.Lerp(Color.Lerp(Color.white, light, .3f + low * .5f) * Mathf.Lerp(.2f, 1, b), ufuk, .15f + grey * .55f)); Put(Koyu, Color.Lerp(tepe, ufuk, .45f) * Mathf.Lerp(.92f, .62f, grey));
            Shader.SetGlobalVector(HavaId, new Vector4(Weather.Cover, night, Weather.Clock, flash)); Shader.SetGlobalVector(Ruzgar, Weather.Wind); Shader.SetGlobalVector(SisId, new Vector4(Mathf.Lerp(128, 84, Weather.Fog), Mathf.Lerp(200, 180, Weather.Fog), Weather.Fog, .24f * Mathf.Clamp01((el - 6) / 14) * Mathf.Clamp01(1 - grey * 1.3f)));
            Put(Isik, up * 1.05f + light * (pow * Weather.Dim * .22f) + Color.white * flash);
        }
        void LateUpdate()
        {
            float m = Game.I.minute % 1440, grey = Weather.Grey, flash = Weather.Flash;
            int i = 0; while (i + 2 < Keys.Length && Keys[i + 1].t <= m) i++; var a = Keys[i]; var b = Keys[i + 1]; float u = Mathf.InverseLerp(a.t, b.t, m), dim = Mathf.Lerp(.75f, 1, Weather.Dim) * (1 + flash * .8f);
            // Kapalı havada renkler aynı parlaklıkta griye kayar
            Color Dull(Color c, float k) { float l = c.grayscale; return Color.Lerp(c, new Color(l * .92f, l * .98f, l * 1.05f), grey * k); }
            Color up = Dull(Color.Lerp(a.up, b.up, u), .6f) * dim, light = Dull(Color.Lerp(a.light, b.light, u), .7f), ufuk = Dull(Color.Lerp(a.fog, b.fog, u), .85f) * Mathf.Lerp(1, .52f + Weather.Dim * .4f, grey), tepe = Dull(Color.Lerp(a.top, b.top, u), .9f) * Mathf.Lerp(1, .85f, grey);
            RenderSettings.ambientSkyColor = up; RenderSettings.ambientEquatorColor = Dull(Color.Lerp(a.mid, b.mid, u), .6f) * dim; RenderSettings.ambientGroundColor = Color.Lerp(a.low, b.low, u) * dim; RenderSettings.fogColor = ufuk;
            float ex = Mathf.Lerp(a.sky, b.sky, u), pow = Mathf.Lerp(a.sun, b.sun, u); RenderSettings.reflectionIntensity = Mathf.Clamp01(ex / 1.3f) * Mathf.Lerp(1, .7f, grey); SkyValues(m, light, ufuk, tepe, up, pow, grey, flash);
            if (sun)
            {   // Güneşten aya geçerken ışık bir an kısılır, gölgelerin yön değiştirdiği görünmez
                bool day = m > Rise && m < Set; float f = Mathf.InverseLerp(Rise, Set, m), fade = Mathf.Clamp01(Mathf.Min(Mathf.Abs(m - Rise), Mathf.Abs(m - Set)) / 30);
                sun.transform.rotation = day ? Quaternion.Euler(12 + 42 * Mathf.Sin(f * Mathf.PI), Mathf.Lerp(-118, 58, f), 0) : Quaternion.Euler(46, 200, 0);
                sun.color = light; sun.intensity = pow * Weather.Dim * fade + flash * .7f;
            }
            float dark = Dark(m); foreach (var (l, p) in lamps) if (l) { l.enabled = dark > .02f; l.intensity = p * dark; }
            var warm = Data.Hex("FFC66B"); if (bulb) { bulb.SetColor("_BaseColor", Color.white); bulb.SetColor("_EmissionColor", warm * (dark * 2.4f)); }
            if (glass) { float late = m > 720 ? Mathf.Lerp(1, .22f, Mathf.InverseLerp(1230, 1320, m)) : .22f; glass.SetColor("_EmissionColor", warm * (dark * late * .95f)); }
        }
    }
}
