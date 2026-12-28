using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace SifirAtik.EditorTools
{
    /// <summary>
    /// Okulu sahneye kurar: Sıfır Atık > Okulu Yeniden Kur.
    /// Plan BAKMTAL'dan esinlenir: U avlu, iki 3 katlı kanat (21 derslik / 21 atölye), ortada kırmızı çatılı giriş.
    /// </summary>
    public static class SchoolBuilder
    {
        const string Dir = "Assets/SifirAtik/Generated"; const float H = SchoolMap.FloorH, LW = 1.25f;
        static SchoolMap map; static Material lit; static Transform env; static Dictionary<string, Material> mats; static List<Mesh> made; static MeshKit k;
        static Color C(string h) => Data.Hex(h);
        static readonly Color Conc = C("D6D1C6"), Conc2 = C("B8B2A6"), Plum = C("8E3350"), Glass = C("35566E"), Roof = C("C23A3E"), Cream = C("F1EADB"), Cap = C("6A5F54"), Wood = C("C99A63"), Dark = C("33383E"), White = C("F5F5F2"), Steel = C("AEB7BE"), Green = C("2E7D4F");

        [MenuItem("Sıfır Atık/Okulu Yeniden Kur")]
        public static void Build()
        {
            Random.InitState(4972);
            foreach (var n in new[] { "OKUL", "OYUN", "ARAYUZ" }) { var o = GameObject.Find(n); if (o) UnityEngine.Object.DestroyImmediate(o); }
            mats = new(); made = new();
            lit = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Temel.mat");
            if (!lit) { lit = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(lit, Dir + "/Temel.mat"); }
            var root = new GameObject("OKUL").transform; map = root.gameObject.AddComponent<SchoolMap>(); env = New("Cevre", root);
            for (int f = 0; f < 3; f++) { map.interior[f] = New("Ic mekan " + f, root).gameObject; map.facade[f] = New("Dis cephe " + f, root).gameObject; map.slab[f] = New("Doseme " + f, root).gameObject; }
            Outside(); Middle(); Wing(true); Wing(false); Halls(); WasteCenter(); Surroundings(); Portals();
            SaveAssets(); Setup(root);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
            Debug.Log($"Okul kuruldu: {map.zones.Count} bölge, {map.portals.Count} geçiş, {made.Count} mesh.");
        }

        // ---------- Altyapı ----------
        static Transform New(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }
        static Material Mat(Color c, float s)
        {
            string key = ColorUtility.ToHtmlStringRGB(c) + "_" + Mathf.RoundToInt(s * 10); if (mats.TryGetValue(key, out var m)) return m;
            string path = $"{Dir}/R_{key}.mat"; m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", s); EditorUtility.SetDirty(m); return mats[key] = m;
        }
        static GameObject Emit(string n, Transform parent, bool shadow = true)
        {
            if (k.Empty) return null; var g = new GameObject(n); g.transform.SetParent(parent, false); var m = k.ToMesh(n, Mat, out var ma); made.Add(m);
            g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = ma; if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.OccluderStatic | StaticEditorFlags.ReflectionProbeStatic); return g;
        }
        static void SaveAssets()
        {
            string p = Dir + "/OkulMesh.asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(made[0], p);
            for (int i = 1; i < made.Count; i++) AssetDatabase.AddObjectToAsset(made[i], p); AssetDatabase.SaveAssets();
        }
        static int Z(string n, ZoneKind kind, int f, float x0, float x1, float z0, float z1) { map.zones.Add(new Zone { name = n, kind = kind, floor = f, x0 = x0, x1 = x1, z0 = z0, z1 = z1 }); return map.zones.Count - 1; }
        static void P(int a, int b, float x0, float z0, float x1, float z1) { float y = Mathf.Max(0, map.zones[a].floor) * H; map.portals.Add(new Portal { a = a, b = b, p = new Vector3(x0, y, z0), q = new Vector3(x1, y, z1) }); }
        static int Id(string n) { int i = map.zones.FindIndex(z => z.name == n); if (i < 0) throw new Exception("Bölge yok: " + n); return i; }
        static void Label(Transform p, string s, Vector3 pos, float h, Color c, Quaternion rot, float w = 9)
        {
            var g = new GameObject("Yazi " + s, typeof(Canvas)); g.transform.SetParent(p, false); g.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace; var rt = (RectTransform)g.transform;
            float sc = h / 60; rt.sizeDelta = new Vector2(w / sc, 150); rt.localScale = Vector3.one * sc; rt.SetPositionAndRotation(pos, rot);
            var t = new GameObject("T", typeof(RectTransform)).AddComponent<Text>(); t.transform.SetParent(rt, false); var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontStyle = FontStyle.Bold; t.text = s; t.fontSize = 60; t.color = c; t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
        }
        static readonly Quaternion Flat = Quaternion.Euler(90, 0, 0);

        /// <summary>Kesit görünümde alçak duvar; gaps: duvar boyunca kapı boşlukları (merkez, genişlik).</summary>
        static void Wall(float x0, float z0, float x1, float z1, float y, params (float c, float w)[] gaps)
        {
            bool ax = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float a = ax ? Mathf.Min(x0, x1) : Mathf.Min(z0, z1), b = ax ? Mathf.Max(x0, x1) : Mathf.Max(z0, z1), o = ax ? z0 : x0; var l = new List<(float c, float w)>(gaps); l.Sort((p, q) => p.c.CompareTo(q.c));
            void Seg(float s, float e) { if (e - s < .05f) return; float m = (s + e) / 2, n = e - s; var c = ax ? new Vector3(m, y + LW / 2, o) : new Vector3(o, y + LW / 2, m); k.Box(c, ax ? new Vector3(n, LW, .18f) : new Vector3(.18f, LW, n), Cream); k.Box(c + Vector3.up * (LW / 2 + .03f), ax ? new Vector3(n + .02f, .06f, .22f) : new Vector3(.22f, .06f, n + .02f), Cap); }
            float cur = a; foreach (var g in l) { Seg(cur, g.c - g.w / 2); cur = g.c + g.w / 2; } Seg(cur, b);
        }

        /// <summary>Betonarme çerçeve, bordo doğramalı büyük pencereler (okulun gerçek cephe dili).</summary>
        static void Facade(float x0, float z0, float x1, float z1, float y, Vector3 n, int bays, int door = -1)
        {
            Vector3 a = new(x0, y, z0), d = new Vector3(x1 - x0, 0, z1 - z0) / bays; float w = d.magnitude; var r = Quaternion.LookRotation(n);
            void B(Vector3 c, float sx, float sy, float sz, Color col, float s = .1f) => k.Box(c, new Vector3(sx, sy, sz), col, s, r);
            for (int i = 0; i <= bays; i++) B(a + d * i + Vector3.up * H / 2 + n * .05f, .7f, H, .5f, Conc);
            for (int i = 0; i < bays; i++)
            {
                var c = a + d * (i + .5f); bool dr = i == door; float sill = dr ? 0 : .8f, top = H - .55f, hh = top - sill;
                if (!dr) B(c + Vector3.up * sill / 2, w, sill, .3f, Conc); B(c + Vector3.up * (H - .275f), w, .55f, .34f, Conc2);
                B(c + Vector3.up * (sill + hh / 2) - n * .05f, w - .7f, hh, .08f, Glass, .92f); float ww = w - .7f;
                foreach (float t in new[] { -.5f, -.17f, .17f, .5f }) B(c + r * Vector3.right * (ww * t) + Vector3.up * (sill + hh / 2) + n * .02f, .1f, hh, .12f, Plum, .3f);
                foreach (float t in new[] { 0f, .68f, 1f }) B(c + Vector3.up * (sill + hh * t) + n * .02f, ww, .1f, .12f, Plum, .3f);
            }
        }

        // ---------- Kanatlar ----------
        static void Wing(bool west)
        {
            float s = west ? -1 : 1, xi = 26 * s, xc0 = 33 * s, xc1 = 37 * s, xo = 44 * s; string side = west ? "Batı" : "Doğu"; int no = 0;
            for (int f = 0; f < 3; f++)
            {
                float y = f * H; var inn = map.interior[f].transform; var room = New((west ? "Derslik kanadi " : "Atolye kanadi ") + f, inn);
                k = new MeshKit(); // döşeme (merdiven boşluğu açık)
                void Fl(float ax, float bx, float z0, float z1) => k.Box((ax + bx) / 2, y - .1f, (z0 + z1) / 2, Mathf.Abs(bx - ax), .2f, z1 - z0, C("DAD7CF"));
                if (f == 0) Fl(xi, xo, -26, 24); else { Fl(xc0, xo, -26, 24); Fl(xi, xc0, -26, -6); Fl(xi, xc0, 4, 24); Fl(xi, xc0, -6, -4); Fl(xi, 26.7f * s, -4, 4); }
                Emit("Doseme " + side + f, map.slab[f].transform);

                int cor = Z($"Koridor {side} {f}", ZoneKind.Koridor, f, Mathf.Min(xc0, xc1), Mathf.Max(xc0, xc1), -26, 24);
                k = new MeshKit(); k.Box(35 * s, y + .01f, -1, 4, .03f, 50, C("C9CDD0"), .5f); k.Box(35 * s, y + .015f, -1, .25f, .03f, 50, west ? Plum : C("E09A2B"), .4f);
                bool g = f == 0; Wall(xc0, -26, xc1, -26, y, g ? new[] { (35 * s, 2.4f) } : new (float, float)[0]); Wall(xc0, 24, xc1, 24, y, g ? new[] { (35 * s, 2.4f) } : new (float, float)[0]);
                Emit("Koridor", room);
                for (int o = 0; o < 2; o++) for (int i = 0; i < 5; i++)
                    {
                        bool outer = o == 0; float cx = outer ? xc1 : xc0, dir = outer ? s : -s, z0 = -26 + i * 10; float x0 = Mathf.Min(cx, cx + dir * 7), x1 = Mathf.Max(cx, cx + dir * 7);
                        k = new MeshKit(); bool stairs = !outer && i == 2, link = !outer && i == 3 && f == 0; int z;
                        // dış çeper + v=0 bölme duvarı
                        if (!link) Wall(cx + dir * 7, z0, cx + dir * 7, z0 + 10, y); if (i > 0 || true) Wall(x0, z0, x1, z0, y); if (i == 4) Wall(x0, 24, x1, 24, y);
                        if (link)
                        {
                            z = Z($"Geçiş {side}", ZoneKind.Koridor, 0, x0, x1, z0, z0 + 10); P(z, cor, cx, z0 + 1, cx, z0 + 9); k.Box((x0 + x1) / 2, .01f, z0 + 5, 7, .03f, 10, C("C9CDD0"), .5f); Wall(xi, 4, xi, 14, 0, (10.5f, 4.6f)); Emit("Gecis", room); continue;
                        }
                        float dv = stairs ? 1 : 8.5f, dw = stairs ? 1.9f : 1.3f; Wall(cx, z0, cx, z0 + 10, y, (z0 + dv, dw));
                        string name; ZoneKind kind;
                        // Zemin: 7 oda + WC. Üst katlar: 7 oda + WC/idare + özel oda
                        bool wc = !outer && i == 4, special = !outer && i == 3;
                        if (stairs) { name = $"Merdiven {side} {f}"; kind = ZoneKind.Merdiven; }
                        else if (wc) { name = f == 0 ? $"WC {side}" : west ? (f == 1 ? "Öğretmenler Odası" : "Resim Dersliği") : (f == 1 ? "Teknik Öğretmenler" : "Malzeme Deposu"); kind = ZoneKind.Oda; }
                        else if (special) { name = west ? (f == 1 ? "Kütüphane" : "Rehberlik") : (f == 1 ? "Fizik Laboratuvarı" : "Kimya Laboratuvarı"); kind = ZoneKind.Oda; }
                        else { int n = no++; kind = west ? ZoneKind.Sinif : ZoneKind.Atolye; name = west ? $"{9 + n % 4}-{(char)('A' + n / 4)}" : ShopName(n); }
                        z = Z(name, kind, f, x0, x1, z0, z0 + 10); if (!stairs) P(z, cor, cx, z0 + dv - .5f, cx, z0 + dv + .5f); else P(z, cor, cx, z0 + .3f, cx, z0 + 1.7f);
                        Vector3 L(float u, float v, float h = 0) => new(cx + dir * u, y + h, z0 + v);
                        Furnish(z, kind, name, no - 1, f, L, dir, y); if (!stairs) Label(room, name, L(3.5f, kind == ZoneKind.Oda ? 8.75f : 7.5f, .06f), kind == ZoneKind.Atolye ? .5f : .75f, kind == ZoneKind.Sinif ? C("7A4A22") : C("3D4852"), Flat, 5.4f);
                        Emit(name, room);
                    }
                // cephe
                k = new MeshKit(); Facade(xo, -26, xo, 24, y, Vector3.right * s, 10);
                if (f == 0) { Facade(xi, -26, xi, 4, y, Vector3.left * s, 6); } else Facade(xi, -26, xi, 24, y, Vector3.left * s, 10);
                Facade(Mathf.Min(xi, xo), -26, Mathf.Max(xi, xo), -26, y, Vector3.back, 3, f == 0 ? 1 : -1); Facade(Mathf.Min(xi, xo), 24, Mathf.Max(xi, xo), 24, y, Vector3.forward, 3, f == 0 ? 1 : -1);
                if (f == 2) Parapet(s); Emit("Cephe " + side + f, map.facade[f].transform);
            }
            for (int f = 0; f < 2; f++)
            {   // iki kollu merdiven bağlantısı
                float y = f * H; Vector3 W(float u, float z, float h) => new(xc0 - s * u, y + h, z);
                map.portals.Add(new Portal { stairs = true, a = Id($"Merdiven {side} {f}"), b = Id($"Merdiven {side} {f + 1}"), p = W(2.4f, -5, 0), q = W(5.1f, -5, H), way = new[] { W(2.4f, -4.2f, 0), W(2.4f, 2, H / 2), W(2.4f, 3, H / 2), W(5.1f, 3, H / 2), W(5.1f, 2, H / 2), W(5.1f, -4.2f, H), W(3.5f, -5, H) } });
            }
        }
        static void Parapet(float s)
        {   // çatı ve üstte yatay yarıklı beton çerçeve
            float y = 3 * H, cx = 35 * s; k.Box(cx, y + .1f, -1, 18.4f, .25f, 50.4f, C("9C978C"));
            foreach (float x in new[] { 26 * s, 44 * s }) { for (int i = 0; i <= 10; i++) k.Box(x, y + .7f, -26 + i * 5, .6f, 1.4f, .7f, Conc); k.Box(x, y + 1.45f, -1, .7f, .35f, 50.8f, Conc); k.Box(x, y + .3f, -1, .5f, .4f, 50.4f, Conc); }
            foreach (float z in new[] { -26f, 24f }) { for (int i = 0; i <= 3; i++) k.Box(26 * s + s * i * 6, y + .7f, z, .7f, 1.4f, .6f, Conc); k.Box(cx, y + 1.45f, z, 18.6f, .35f, .7f, Conc); k.Box(cx, y + .3f, z, 18.2f, .4f, .5f, Conc); }
            for (int i = 0; i < 4; i++) { k.Box(cx + 3 * s, y + .8f, -20 + i * 11, 2.4f, 1.2f, 2, Steel, .5f); k.Box(cx - 3.5f * s, y + .55f, -18 + i * 11, 4, .1f, 7, C("20344F"), .9f, Quaternion.Euler(-12, 0, 0)); }
        }
        static string ShopName(int n)
        {
            string[] b = { "Bilişim", "Elektrik-Elektronik", "Motorlu Araçlar", "Makine ve Tasarım" }; int[] map7 = { 2, 2, 3, 3, 1, 2, 3, 0, 0, 1, 1, 0, 1, 3, 0, 0, 0, 1, 1, 0, 1 }; int t = map7[n % 21], c = 1; for (int i = 0; i < n; i++) if (map7[i] == t) c++;
            return $"{b[t]} {c}";
        }

        static void Furnish(int z, ZoneKind kind, string name, int n, int f, Func<float, float, float, Vector3> L, float dir, float y)
        {
            void B(float u, float v, float h, float su, float sh, float sv, Color c, float s = .15f) => k.Box(L(u, v, h), new Vector3(su, sh, sv), c, s);
            var zone = map.zones[z];
            void Floor(Color c, float s = .25f) => k.Box(zone.Center + Vector3.up * .01f, new Vector3(6.9f, .03f, 9.9f), c, s);
            void Seat(float u, float v, float au, float sit, float entry = 7.7f) => zone.seats.Add(new Seat { pos = L(u, v, sit), via1 = L(au, entry, 0), via2 = L(au, v, 0), yaw = 0 });
            void PC(float u, float v, float h) { B(u, v + .15f, h + .28f, .55f, .36f, .05f, Dark, .5f); B(u, v + .12f, h + .28f, .48f, .3f, .02f, C("4FB3E8"), .8f); B(u, v + .15f, h + .05f, .1f, .1f, .1f, Dark); B(u, v - .15f, h + .02f, .45f, .03f, .16f, Dark); }
            switch (kind)
            {
                case ZoneKind.Merdiven:
                    Floor(C("BDBFC0")); if (f == 2) { k = new MeshKit(); Wall(zone.x0, zone.z0, zone.x1, zone.z0, y); break; }
                    for (int i = 0; i < 11; i++) { float h = (i + 1) * H / 22; B(2.4f, 2.1f + i * .54f, h / 2, 2.4f, h, .56f, C("CFCBC2")); float h2 = H / 2 + (i + 1) * H / 22; B(5.1f, 7.6f - i * .54f, h2 - .2f, 2.4f, .4f, .56f, C("CFCBC2")); }
                    B(3.75f, 9, H / 2 - .1f, 5.2f, .2f, 1.9f, C("CFCBC2")); B(3.75f, 5, H / 2 + .5f, .08f, .1f, 6, Plum); break;
                case ZoneKind.Sinif:
                    Floor(C("D9B27C"));
                    for (int r = 0; r < 4; r++) for (int c = 0; c < 3; c++)
                        {
                            float u = 1.35f + c * 2.05f, v = 1.5f + r * 1.55f; B(u, v, .72f, 1.15f, .06f, .55f, Wood, .4f); foreach (float d in new[] { -.5f, .5f }) B(u + d, v, .35f, .05f, .7f, .45f, Steel, .6f);
                            B(u, v - .62f, .42f, .9f, .05f, .38f, C("3F6E9A"), .3f); B(u, v - .82f, .72f, .9f, .4f, .05f, C("3F6E9A"), .3f); B(u, v - .62f, .2f, .06f, .4f, .06f, Steel); if (Random.value < .5f) B(u + Random.Range(-.3f, .3f), v, .76f, .24f, .03f, .3f, Random.value < .5f ? White : C("E2574C"));
                        }
                    // önce arka sıralar dolmasın diye karışık sıra
                    foreach (int q in new[] { 10, 6, 8, 1, 3, 11, 0, 4, 7, 9, 2, 5 }) { float u = 1.35f + q % 3 * 2.05f, v = 1.5f + q / 3 * 1.55f; Seat(u, v - .55f, u + 1.02f, .08f); }
                    B(3.5f, 9.86f, 1.05f, 3.6f, .95f, .06f, C("1F5B45")); B(3.5f, 9.82f, .56f, 3.7f, .06f, .12f, Wood); B(5.4f, 8.8f, .75f, 1.4f, .07f, .7f, C("8A5A34"), .4f); B(5.4f, 8.8f, .37f, 1.2f, .7f, .5f, C("9A693F")); break;
                case ZoneKind.Atolye:
                    Floor(C("A9B4BC"), .55f); int t = name[0] == 'B' ? 0 : name[0] == 'E' ? 1 : name[1] == 'o' ? 2 : 3;
                    for (int r = 0; r < 3; r++) for (int c = 0; c < 2; c++)
                        {
                            float u = c == 0 ? 1.75f : 5.25f, v = 1.6f + r * 2; if (t == 2 && c == 1) continue; if (t == 3 && c == 1 && r < 2) continue;
                            B(u, v, .85f, 2.3f, .09f, .85f, t == 0 ? White : Wood, .4f); B(u - 1, v, .42f, .08f, .84f, .7f, Dark); B(u + 1, v, .42f, .08f, .84f, .7f, Dark);
                            if (t == 0) { PC(u - .55f, v, .9f); PC(u + .55f, v, .9f); }
                            if (t == 1) { B(u, v + .35f, 1.2f, 2.2f, .7f, .06f, C("E8E4D6")); for (int i = 0; i < 5; i++) B(u - .8f + i * .4f, v + .31f, 1.2f + (i % 2) * .15f, .16f, .16f, .05f, Data.WasteColor[i], .5f); }
                            if (t >= 2) { B(u - .5f, v, .98f, .35f, .18f, .3f, C("2F6FB5"), .5f); B(u + .4f, v, .94f, .5f, .08f, .3f, C("D2402F"), .4f); }
                        }
                    for (int i = 0; i < 12; i++) { int c = i % 2, r = i / 2 % 3; Seat((c == 0 ? 1.75f : 5.25f) + (i < 6 ? -.45f : .45f) - (t == 2 && c == 1 ? .9f : 0), 1.6f + r * 2 - .75f, 3.45f, 0, 7.4f); }
                    if (t == 2)
                    {   // sökülmüş bir araba + lift
                        B(5.4f, 3.6f, .75f, 1.8f, .5f, 4.1f, C("C8362F"), .7f); B(5.4f, 3.4f, 1.2f, 1.55f, .5f, 2.1f, Glass, .9f); B(5.4f, 3.4f, 1.47f, 1.5f, .06f, 1.9f, C("C8362F"), .7f); foreach (float a in new[] { -.85f, .85f }) foreach (float b in new[] { -1.3f, 1.3f }) k.Cyl(L(5.4f + a, 3.6f + b, .5f) - Vector3.right * .1f, .34f, .34f, .2f, Dark, .2f, 14, Quaternion.Euler(0, 0, -90)); B(6.6f, 3.6f, .9f, .2f, 1.8f, .3f, C("F2B632"));
                    }
                    if (t == 3) for (int r = 0; r < 2; r++) { float v = 2 + r * 2.4f; B(5.4f, v, .5f, 2.3f, 1, .9f, C("3E7F70"), .4f); B(4.7f, v, 1.2f, .7f, .5f, .8f, C("3E7F70"), .4f); k.Cyl(L(5.4f, v, 1.2f) - Vector3.right * .3f, .12f, .12f, .9f, Steel, .8f, 10, Quaternion.Euler(0, 0, -90)); B(6.2f, v, 1.2f, .3f, .35f, .4f, C("F2B632")); }
                    B(3.5f, 9.8f, .75f, 3.4f, 1.4f, .3f, C("5B6B78"), .3f); for (int i = 0; i < 6; i++) B(2.1f + i * .55f, 9.6f, .8f + i % 3 * .3f, .3f, .2f, .15f, Data.WasteColor[i % 6]); break;
                default:
                    if (name.StartsWith("WC")) { Floor(C("CFE3E6"), .7f); for (int i = 0; i < 4; i++) { B(5.8f, 1 + i * 1.7f, .55f, 2, 1.1f, .06f, C("7FB4BD")); B(6.3f, 1.8f + i * 1.7f, .22f, .5f, .44f, .45f, White, .8f); } B(.6f, 4, .75f, .6f, .16f, 4.5f, White, .8f); }
                    else if (name == "Kütüphane") { Floor(C("C8A06A")); for (int i = 0; i < 4; i++) for (int j = 0; j < 14; j++) { if (j == 0) B(4.6f, 2 + i * 1.9f, .6f, 3.8f, 1.2f, .4f, C("7A5230")); B(2.85f + j * .27f, 2 + i * 1.9f, .9f + Random.value * .05f, .2f, .5f, .46f, Color.HSVToRGB(Random.value, .5f, .75f)); } }
                    else if (name.Contains("Laboratuvar")) { Floor(C("C3D3CF"), .5f); for (int r = 0; r < 3; r++) { B(3.7f, 2.2f + r * 2, .45f, 4.6f, .9f, .9f, White, .4f); for (int j = 0; j < 5; j++) k.Cyl(L(2 + j * .8f, 2.2f + r * 2, .9f), .12f, .05f, .26f, Color.HSVToRGB(j * .19f, .65f, .9f), .9f, 8); } }
                    else { Floor(C("C9B08E")); B(4, 4.6f, .72f, 3.6f, .08f, 1.7f, C("8A5A34"), .5f); B(4, 4.6f, .35f, 2.8f, .7f, .9f, C("7A4E2C")); for (int i = 0; i < 4; i++) foreach (float d in new[] { -1.25f, 1.25f }) { B(2.7f + i * .87f, 4.6f + d, .42f, .55f, .1f, .55f, Plum); B(2.7f + i * .87f, 4.6f + d * 1.2f, .75f, .55f, .6f, .08f, Plum); } B(3.5f, 9.7f, .9f, 4.5f, 1.2f, .4f, C("8A6A48")); }
                    break;
            }
        }

        // ---------- Orta blok ----------
        static void Middle()
        {
            var inn = New("Orta blok", map.interior[0].transform); int hol = Z("Giriş Holü", ZoneKind.Koridor, 0, -8, 8, 8, 24), kw = Z("Koridor Orta Batı", ZoneKind.Koridor, 0, -26, -8, 8, 13), ke = Z("Koridor Orta Doğu", ZoneKind.Koridor, 0, 8, 26, 8, 13), kan = Z("Kantin", ZoneKind.Kantin, 0, -26, -8, 13, 24), la = Z("Robot Lab 4972", ZoneKind.RobotLab, 0, 8, 17, 13, 24), lb = Z("Robot Lab 7444", ZoneKind.RobotLab, 0, 17, 26, 13, 24);
            P(hol, kw, -8, 8.5f, -8, 12.5f); P(hol, ke, 8, 8.5f, 8, 12.5f); P(kan, kw, -13, 13, -11, 13); P(kan, kw, -23, 13, -21, 13); P(la, ke, 12, 13, 13.4f, 13); P(lb, ke, 21, 13, 22.4f, 13);
            k = new MeshKit(); k.Box(0, -.1f, 16, 52, .2f, 16, C("DAD7CF")); Emit("Doseme orta", map.slab[0].transform);
            k = new MeshKit(); k.Box(0, .01f, 16, 15.9f, .03f, 16, C("E4DCCB"), .6f); k.Box(-17, .01f, 10.5f, 18, .03f, 5, C("C9CDD0"), .5f); k.Box(17, .01f, 10.5f, 18, .03f, 5, C("C9CDD0"), .5f); k.Cyl(new Vector3(0, .02f, 16), 3.2f, 3.2f, .02f, Plum, .5f, 32); k.Cyl(new Vector3(0, .025f, 16), 2.8f, 2.8f, .02f, C("F2E7CE"), .5f, 32);
            Wall(-26, 8, 26, 8, 0, (0, 5)); Wall(-26, 24, 26, 24, 0, (0, 3)); Wall(-8, 13, -8, 24, 0); Wall(8, 13, 8, 24, 0); Wall(-26, 13, -8, 13, 0, (-12, 2.2f), (-22, 2.2f)); Wall(8, 13, 26, 13, 0, (12.7f, 1.6f), (21.7f, 1.6f)); Wall(17, 13, 17, 24, 0); Wall(-26, 14, -26, 24, 0); Wall(26, 14, 26, 24, 0);
            foreach (float s in new[] { -1f, 1f }) { k.Box(6.2f * s, .45f, 14.5f, 1, .1f, 3.4f, Wood); k.Box(6.2f * s, .2f, 14.5f, .7f, .4f, 3, Dark); k.Cyl(new Vector3(6.6f * s, 0, 22.5f), .4f, .5f, .7f, C("B5603C"), .2f, 12); k.Ball(new Vector3(6.6f * s, 1.3f, 22.5f), new Vector3(.7f, .8f, .7f), C("4C8F45")); }
            k.Box(-4.5f, .7f, 23.4f, 3.5f, 1.2f, .5f, C("8A5A34")); for (int i = 0; i < 5; i++) k.Cyl(new Vector3(-5.8f + i * .65f, 1.3f, 23.4f), .12f, .16f, .35f, C("E3B23C"), .9f, 10); // kupa dolabı
            Emit("Giris holu", inn);
            // Kantin
            k = new MeshKit(); k.Box(-17, .01f, 18.5f, 17.8f, .03f, 10.8f, C("E9D3A8"), .4f); for (int i = 0; i < 18; i++) for (int j = 0; j < 11; j++) if ((i + j) % 2 == 0) k.Box(-25.5f + i, .02f, 13.5f + j, 1, .03f, 1, C("D9774A"), .4f);
            k.Box(-17, .5f, 22, 13, 1, .8f, C("9A4B2C"), .3f); k.Box(-17, 1.03f, 22, 13.3f, .08f, 1, White, .6f); k.Box(-24.4f, .95f, 23, 1.6f, 1.9f, .9f, C("D23C3C"), .5f); k.Box(-24.4f, 1.1f, 22.53f, 1.3f, 1.3f, .04f, C("9ED7EE"), .9f);
            for (int i = 0; i < 16; i++) k.Cyl(new Vector3(-23 + i * .8f, 1.07f, 22 + (i % 2) * .2f), .09f, .07f, .3f, Data.WasteColor[i % 6], .7f, 8); k.Box(-12.5f, 1.4f, 21.9f, 1.4f, .65f, .6f, C("BFE2EE"), .9f);
            var zk = map.zones[kan];
            for (int i = 0; i < 5; i++) for (int j = 0; j < 2; j++)
                {
                    float x = -24 + i * 3.4f, z = 15.6f + j * 2.9f; k.Cyl(new Vector3(x, .72f, z), .7f, .7f, .06f, White, .5f, 18); k.Cyl(new Vector3(x, 0, z), .3f, .06f, .72f, Dark, .3f, 10);
                    for (int q = 0; q < 4; q++) { float a = q * 90 + 45; var d = Quaternion.Euler(0, a, 0) * Vector3.forward; var sp = new Vector3(x, 0, z) + d * 1.05f; k.Cyl(sp, .2f, .22f, .46f, C("2F7DD1"), .4f, 10); var via = new Vector3(x + 1.7f, 0, z + d.z * 1.05f); zk.seats.Add(new Seat { pos = sp + Vector3.up * .1f, via1 = via, via2 = via, yaw = a + 180 }); }
                }
            Label(inn, "KANTİN", new Vector3(-17, .07f, 20.4f), 1f, C("7A2F18"), Flat); Emit("Kantin", inn);
            // Robotik laboratuvarları
            for (int t = 0; t < 2; t++)
            {
                var tc = t == 0 ? C("C8202F") : C("1F5FBF"); float cx = 12.5f + 9 * t; k = new MeshKit(); k.Box(cx, .01f, 18.5f, 8.8f, .03f, 10.8f, C("9FA9B2"), .6f); k.Box(cx, .025f, 18, 4.6f, .02f, 5, tc, .4f); k.Box(cx, .03f, 18, 4.3f, .02f, 4.7f, C("8B959E"), .4f);
                k.Box(cx, .75f, 18.1f, 1.6f, .1f, 3.4f, Wood); k.Box(cx, .35f, 18.1f, 1.2f, .7f, 3, Dark); k.Box(cx, 1, 18.1f, .9f, .16f, 1.1f, Steel, .7f); k.Box(cx, 1, 18.7f, 1.1f, .2f, .12f, tc); k.Box(cx, 1, 17.5f, 1.1f, .2f, .12f, tc); k.Cyl(new Vector3(cx, 1.05f, 18), .05f, .05f, .8f, Steel, .7f, 8);
                k.Box(cx, .5f, 23.3f, 7.6f, 1, .9f, C("4A545E")); for (int i = 0; i < 3; i++) { k.Box(cx - 2.6f + i * 1.3f, 1.35f, 23.4f, .8f, .5f, .06f, Dark, .5f); k.Box(cx - 2.6f + i * 1.3f, 1.35f, 23.36f, .7f, .42f, .02f, C("4FB3E8"), .9f); }
                k.Box(cx + 2.3f, 1.3f, 23.3f, 1.2f, .7f, .7f, C("F2A31B"), .4f); k.Box(cx + 2.3f, 1.3f, 22.94f, .8f, .45f, .03f, Dark, .8f); // 3B yazıcı
                k.Box(cx - 4, .9f, 16, .5f, 1.8f, 3, C("5B6B78")); for (int i = 0; i < 9; i++) k.Box(cx - 3.75f, .5f + i / 3 * .5f, 15 + i % 3, .3f, .3f, .6f, i % 2 == 0 ? tc : C("F2B632"));
                Emit("Robot lab " + t, inn); Label(inn, t == 0 ? "4972\nROBOTİK" : "7444\nAY YILDIZ", new Vector3(cx + 2.6f, .07f, 15.5f), .65f, tc, Flat, 4);
            }
            // Dış cephe: camlı alçak blok + kırmızı metal çatı + ışıklıklar
            k = new MeshKit(); Facade(-26, 8, 26, 8, 0, Vector3.back, 11, 5); Facade(-26, 24, 26, 24, 0, Vector3.forward, 11, 5);
            Vector3 s0 = new(-26, H - .1f, 6.8f), s1 = new(26, H - .1f, 6.8f), r0 = new(-26, 8.4f, 16), r1 = new(26, 8.4f, 16), n0 = new(-26, H - .1f, 25.2f), n1 = new(26, H - .1f, 25.2f); k.Quad(s0, r0, r1, s1, new Vector3(0, 1, -1), Roof, .45f); k.Quad(n0, r0, r1, n1, new Vector3(0, 1, 1), Roof, .45f); k.Quad(s0, s1, n1, n0, Vector3.down, Conc2);
            k.Quad(s0, r0, n0, s0, Vector3.left, Conc); k.Quad(s1, r1, n1, s1, Vector3.right, Conc); k.Box(0, 8.42f, 16, 52, .18f, .5f, C("9E2B30"), .4f); k.Box(0, H - .1f, 6.75f, 52, .25f, .2f, White);
            var slope = Quaternion.LookRotation(r0 - s0, Vector3.Cross(r0 - s0, Vector3.right)); for (int i = 0; i < 53; i++) { var c = Vector3.Lerp(s0, r0, .5f) + Vector3.right * i; k.Box(c, new Vector3(.07f, .12f, (r0 - s0).magnitude), C("A83036"), .4f, slope); }
            foreach (float x in new[] { -21f, -15.5f, -10f, 10, 15.5f, 21 }) { var c = Vector3.Lerp(new Vector3(x, s0.y, s0.z), new Vector3(x, r0.y, r0.z), .55f) + slope * Vector3.up * .28f; k.Box(c, new Vector3(2.6f, .5f, 5.4f), White, .3f, slope); k.Box(c + slope * Vector3.up * .24f, new Vector3(2.2f, .1f, 5), C("7FA3BA"), .95f, slope); for (int i = 0; i < 5; i++) k.Box(c + slope * new Vector3(0, .3f, -2 + i), new Vector3(2.3f, .05f, .08f), White, .3f, slope); }
            // Giriş portalı
            foreach (float x in new[] { -5.2f, 5.2f }) k.Box(x, 3, 5.2f, .8f, 6, .8f, White); k.Box(0, 5.9f, 5.2f, 11.2f, .8f, .8f, White); k.Box(0, 3.75f, 6, 10.4f, .25f, 2.6f, White); k.Box(0, 4.75f, 4.75f, 8.6f, 1.5f, .15f, C("F5AE1B"), .3f);
            Emit("Orta cephe", map.facade[0].transform); Label(map.facade[0].transform, "BAKMTAL", new Vector3(0, 5.03f, 4.64f), .72f, C("22252B"), Quaternion.identity, 8.4f); Label(map.facade[0].transform, "MESLEKİ VE TEKNİK ANADOLU LİSESİ", new Vector3(0, 4.35f, 4.64f), .36f, C("22252B"), Quaternion.identity, 8.4f);
        }

        // ---------- Dış alan ----------
        static void Outside()
        {
            Z("Avlu", ZoneKind.Bahce, -1, -26, 26, -26, 8); Z("Ön Bahçe", ZoneKind.Bahce, -1, -78, 78, -56, -26); Z("Batı Yolu", ZoneKind.Bahce, -1, -52, -44, -26, 29); Z("Doğu Yolu", ZoneKind.Bahce, -1, 44, 52, -26, 29); Z("Kuzey Yolu", ZoneKind.Bahce, -1, -44, 44, 24, 29); Z("Bahçe", ZoneKind.Bahce, -1, -78, -52, -26, -4); Z("Basket Sahası", ZoneKind.Bahce, -1, 52, 78, 10, 29); Z("Kaldırım", ZoneKind.Kaldirim, -1, -78, 78, -64, -58);
            k = new MeshKit(); k.Box(0, -.35f, 0, 420, .3f, 420, C("8DB26B"), 0); k.Box(0, -.18f, -.5f, 164, .3f, 116, C("83AD5E"), 0); Emit("Zemin", env, false);
            k = new MeshKit(); void Pave(float x0, float x1, float z0, float z1, Color c, float y = .0f) => k.Box((x0 + x1) / 2, y - .05f, (z0 + z1) / 2, x1 - x0, .1f, z1 - z0, c, .1f);
            var pv = C("CFCAC0"); Pave(-26, 26, -26, 8, pv); Pave(-5, 5, -58, -26, pv); Pave(-52, 52, -34, -26, C("C2BDB2")); Pave(-52, -44, -26, 29, C("C2BDB2")); Pave(44, 52, -26, 29, C("C2BDB2")); Pave(-44, 44, 24, 29.2f, C("C2BDB2")); Pave(-140, 140, -64, -57.5f, C("BDB8AE")); Pave(-210, 210, -76, -64.5f, C("4A4E54")); Pave(79, 87, -65, 200, C("4A4E54")); Pave(52, 79, -14, -6, C("4A4E54"));
            for (int x = -25; x < 26; x += 5) k.Box(x, .005f, -9, .1f, .02f, 34, C("AFA99C")); for (int z = -25; z < 8; z += 5) k.Box(0, .005f, z, 52, .02f, .1f, C("AFA99C"));
            // boyalı voleybol sahası ve sıfır atık dairesi
            Pave(-19, -7, -23, -5, C("4F9A72"), .012f); foreach (float x in new[] { -18.7f, -7.3f }) k.Box(x, .02f, -14, .14f, .02f, 17.4f, White); foreach (float z in new[] { -22.7f, -17, -14, -11, -5.3f }) k.Box(-13, .02f, z, 11.4f, .02f, .14f, White);
            for (int i = 0; i < 5; i++) k.Cyl(new Vector3(13, .004f + i * .004f, -14), 5.5f - i * .85f, 5.5f - i * .85f, .012f, Data.WasteColor[i], .2f, 40); k.Cyl(new Vector3(13, .024f, -14), 1.25f, 1.25f, .014f, White, .2f, 30);
            for (int x = -200; x < 200; x += 8) k.Box(x, .01f, -70.2f, 4, .02f, .25f, White); for (int z = -55; z < 195; z += 8) k.Box(83, .01f, z, .2f, .02f, 4, White);
            Pave(52.5f, 77.5f, 10.5f, 28.5f, C("B5553A"), .02f); foreach (float x in new[] { 52.8f, 65, 77.2f }) k.Box(x, .03f, 19.5f, .15f, .02f, 18, White); foreach (float z in new[] { 10.7f, 28.3f }) k.Box(65, .03f, z, 24.5f, .02f, .15f, White);
            foreach (float s in new[] { -1f, 1f }) { float x = 65 + 11.6f * s; k.Cyl(new Vector3(x, 0, 19.5f), .12f, .1f, 3.2f, Steel, .5f, 8); k.Box(x - .5f * s, 3.4f, 19.5f, .08f, 1.1f, 1.8f, White); k.Cyl(new Vector3(x - .85f * s, 3f, 19.5f), .3f, .3f, .05f, C("E8641B"), .3f, 14); }
            Pave(-75, -55, 2, 22, C("E2DAC8")); k.Box(-65, .03f, 12, 16, .04f, 9, C("3BB3D9"), .97f); for (int i = 1; i < 4; i++) k.Box(-65, .06f, 7.5f + i * 2.25f, 15.6f, .03f, .1f, i == 2 ? White : C("E2574C")); // havuz
            Emit("Zemin kaplama", env, false);
            // çit, kapı, bayrak direkleri, avlu
            k = new MeshKit(); void Fence(float x0, float z0, float x1, float z1) { var a = new Vector3(x0, 0, z0); var b = new Vector3(x1, 0, z1); int n = Mathf.RoundToInt((b - a).magnitude / 2.6f); var r = Quaternion.LookRotation(b - a); k.Box((a + b) / 2 + Vector3.up * .25f, new Vector3(.3f, .5f, (b - a).magnitude), Conc2, 0, r); foreach (float h in new[] { .9f, 1.7f }) k.Box((a + b) / 2 + Vector3.up * h, new Vector3(.05f, .07f, (b - a).magnitude), Plum, .3f, r); for (int i = 0; i <= n; i++) k.Box(Vector3.Lerp(a, b, (float)i / n) + Vector3.up * .95f, new Vector3(.12f, 1.9f, .12f), Plum, .3f); }
            Fence(-79, -57, -5.5f, -57); Fence(5.5f, -57, 79, -57); Fence(-79, -57, -79, 57); Fence(-79, 57, 79, 57); Fence(79, -57, 79, -15); Fence(79, -5, 79, 57);
            foreach (float s in new[] { -1f, 1f }) { k.Box(6 * s, 1.9f, -57, 1.2f, 3.8f, 1.2f, Conc); } k.Box(0, 4, -57, 13.4f, .8f, 1, C("F5AE1B"), .3f); Emit("Cit", env);
            Label(env, "BAKMTAL", new Vector3(0, 4, -57.56f), .62f, C("22252B"), Quaternion.identity);
            k = new MeshKit(); for (int i = 0; i < 4; i++) k.Cyl(new Vector3(8 + i * 1.8f, 0, 1.5f), .09f, .06f, i == 0 ? 10 : 8.5f, White, .5f, 8); k.Box(10.7f, .15f, 1.5f, 8, .3f, 1.6f, Conc2);
            Flag(new Vector3(8.1f, 8, 1.5f)); foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 4; i++)
                { k.Box(21 * s, .42f, -21 + i * 7, .7f, .1f, 2.4f, Wood); k.Box(21 * s, .2f, -21 + i * 7, .5f, .4f, 2, Conc2); float lx = 23.4f * s, lz = -17.5f + i * 7; k.Cyl(new Vector3(lx, 0, lz), .07f, .05f, 2.6f, White, .3f, 8); k.Ball(new Vector3(lx, 2.8f, lz), Vector3.one * .3f, White, .7f); }
            Emit("Avlu", env);
            k = new MeshKit(); var trees = new List<Vector2>(); foreach (float s in new[] { -1f, 1f }) { for (int i = 0; i < 4; i++) trees.Add(new Vector2(24.3f * s, -24 + i * 7)); for (int i = 0; i < 9; i++) { trees.Add(new Vector2((12 + i * 7.5f) * s, -53.5f)); trees.Add(new Vector2((16 + i * 7.2f) * s, -38)); } }
            for (int i = 0; i < 12; i++) { trees.Add(new Vector2(-76.5f, -22 + i * 6.5f)); trees.Add(new Vector2(-72 + i * 13, 54.5f)); } for (int i = 0; i < 8; i++) trees.Add(new Vector2(-74 + i * 2.7f, -8 - (i * 37 % 14)));
            int ti = 0; foreach (var t in trees) { if (t.y > 50 && t.x > -36 && t.x < 44) continue; Tree(t.x + Random.Range(-.4f, .4f), t.y + Random.Range(-.4f, .4f), ti++ % 4 == 0); } Emit("Agaclar", env);
            // otopark
            k = new MeshKit(); k.Box(55, .0f, -47, 34, .06f, 9, C("5A5F66")); for (int i = 0; i < 11; i++) { k.Box(40 + i * 3, .04f, -47, .12f, .02f, 7, White); if (i < 10 && i % 3 != 2) Car(41.5f + i * 3, -47, Color.HSVToRGB(i * .23f % 1, i % 2 * .6f, .8f)); } Emit("Otopark", env);
        }
        static void Tree(float x, float z, bool pine)
        {
            float s = Random.Range(.85f, 1.25f); k.Cyl(new Vector3(x, 0, z), .22f * s, .14f * s, 1.8f * s, C("7A5636"), 0, 7); var g = Color.Lerp(C("4E8B3E"), C("7DB04B"), Mathf.Round(Random.value * 3) / 3);
            if (pine) for (int i = 0; i < 3; i++) k.Cyl(new Vector3(x, (1 + i * 1.2f) * s, z), (1.5f - i * .4f) * s, .02f, 1.9f * s, C("33704A"), 0, 9); else { k.Ball(new Vector3(x, 2.9f * s, z), new Vector3(1.5f, 1.35f, 1.5f) * s, g, 0, 9, 6); k.Ball(new Vector3(x + .7f * s, 3.7f * s, z + .3f), new Vector3(1.05f, 1, 1.05f) * s, g, 0, 8, 6); }
        }
        static void Car(float x, float z, Color c) { k.Box(x, .62f, z, 1.8f, .55f, 4.2f, c, .75f); k.Box(x, 1.1f, z - .2f, 1.6f, .5f, 2.2f, Glass, .9f); k.Box(x, 1.37f, z - .2f, 1.5f, .06f, 1.9f, c, .75f); foreach (float a in new[] { -.95f, .75f }) foreach (float b in new[] { -1.3f, 1.3f }) k.Cyl(new Vector3(x + a, .34f, z + b), .34f, .34f, .2f, Dark, .2f, 12, Quaternion.Euler(0, 0, -90)); }
        static void Flag(Vector3 o)
        {   // Türk bayrağı oranı 2:3; iki yüzü de görünür
            var red = C("E30A17"); float h = 1.7f, w = h * 1.5f; k.Box(o + new Vector3(w / 2, h / 2, 0), new Vector3(w, h, .05f), red);
            foreach (float s in new[] { -1f, 1f })
            {
                var q = Quaternion.Euler(90 * s, 0, 0); k.Cyl(o + new Vector3(h * .5f, h / 2, .02f * s), h * .25f, h * .25f, .015f, White, .1f, 28, q); k.Cyl(o + new Vector3(h * .5625f, h / 2, .025f * s), h * .2f, h * .2f, .02f, red, .1f, 28, q);
                var c = o + new Vector3(h * .85f, h / 2, .05f * s); for (int i = 0; i < 5; i++) { Vector3 D(float a, float r) => c + new Vector3(-Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0) * r; float a0 = i * 72; k.Quad(c, D(a0 - 36, h * .048f), D(a0, h * .125f), D(a0 + 36, h * .048f), new Vector3(0, 0, s), White); }
            }
        }

        static void Halls()
        {
            int c = Z("Konferans Salonu", ZoneKind.Konferans, 0, -34, -6, 29, 49), g = Z("Spor Salonu", ZoneKind.Spor, 0, 6, 42, 29, 55); map.stageSpot = new Vector3(-20, 0, 44.5f); var inn = map.interior[0].transform;
            k = new MeshKit(); k.Box(-20, -.1f, 39, 28, .2f, 20, C("8C4A4A")); k.Box(24, -.1f, 42, 36, .2f, 26, C("D9A25C"), .6f); Emit("Doseme salonlar", map.slab[0].transform);
            k = new MeshKit(); Wall(-34, 29, -6, 29, 0, (-20, 3)); Wall(-34, 49, -6, 49, 0); Wall(-34, 29, -34, 49, 0); Wall(-6, 29, -6, 49, 0); k.Box(-20, .15f, 46.8f, 22, .3f, 3.6f, Wood, .5f); k.Box(-20, .75f, 48.7f, 9, 1.3f, .1f, White); k.Box(-15.5f, .8f, 45.8f, .8f, 1, .6f, C("7A4E2C")); k.Box(-20, 1f, 48.62f, 7, .5f, .03f, Green);
            var zc = map.zones[c]; for (int r = 0; r < 6; r++) for (int i = 0; i < 14; i++) { float x = -31 + i * 1.55f + (i > 6 ? 2 : 0), z = 32.5f + r * 1.9f; k.Box(x, .42f, z, .8f, .14f, .7f, Plum); k.Box(x, .8f, z - .35f, .8f, .75f, .12f, Plum); if (i > 1 && i < 12) zc.seats.Add(new Seat { pos = new Vector3(x, .08f, z + .05f), via1 = new Vector3(-20, 0, 30.6f), via2 = new Vector3(-20, 0, z + .7f), yaw = 0 }); }
            Label(inn, "KONFERANS SALONU", new Vector3(-20, .07f, 31.3f), .8f, White, Flat, 20); Emit("Konferans", inn);
            k = new MeshKit(); Wall(6, 29, 42, 29, 0, (24, 3)); Wall(6, 55, 42, 55, 0); Wall(6, 29, 6, 55, 0); Wall(42, 29, 42, 55, 0); foreach (float x in new[] { 10f, 24, 38 }) k.Box(x, .01f, 42, .12f, .02f, 16, White); foreach (float z in new[] { 34f, 50 }) k.Box(24, .01f, z, 28, .02f, .12f, White); k.Cyl(new Vector3(24, .005f, 42), 2.4f, 2.4f, .01f, C("2F6FB5"), .5f, 28);
            foreach (float s in new[] { -1f, 1f }) { k.Cyl(new Vector3(24 + 15 * s, 0, 42), .12f, .1f, 3, Steel, .5f, 8); k.Box(24 + 14.4f * s, 3.1f, 42, .08f, 1.1f, 1.8f, White); } for (int r = 0; r < 3; r++) k.Box(24, .2f + r * .2f, 52.4f + r * .8f, 30, .4f + r * .4f, .8f, r % 2 == 0 ? C("2F6FB5") : C("E9E4D8")); Label(inn, "SPOR SALONU", new Vector3(24, .07f, 32.6f), .9f, C("7A4A22"), Flat, 14); Emit("Spor salonu", inn);
            k = new MeshKit(); void Shell(float x0, float x1, float z0, float z1, float h, int bx, int bz) { for (int l = 0; l < 2; l++) { float y = l * H; Facade(x0, z0, x1, z0, y, Vector3.back, bx, l == 0 ? bx / 2 : -1); Facade(x0, z1, x1, z1, y, Vector3.forward, bx); Facade(x0, z0, x0, z1, y, Vector3.left, bz); Facade(x1, z0, x1, z1, y, Vector3.right, bz); } float cx = (x0 + x1) / 2; Vector3 a = new(x0 - .6f, 2 * H, z0 - .6f), b = new(x1 + .6f, 2 * H, z0 - .6f), c2 = new(x1 + .6f, 2 * H, z1 + .6f), d = new(x0 - .6f, 2 * H, z1 + .6f), r0 = new(x0 - .6f, h, (z0 + z1) / 2), r1 = new(x1 + .6f, h, (z0 + z1) / 2); k.Quad(a, r0, r1, b, new Vector3(0, 1, -1), Roof, .45f); k.Quad(d, r0, r1, c2, new Vector3(0, 1, 1), Roof, .45f); k.Quad(a, r0, d, a, Vector3.left, Conc); k.Quad(b, r1, c2, b, Vector3.right, Conc); k.Quad(a, b, c2, d, Vector3.down, Conc2); }
            Shell(-34, -6, 29, 49, 10.2f, 7, 5); Shell(6, 42, 29, 55, 11, 9, 6); Emit("Salon cepheleri", map.facade[0].transform);
        }

        static void WasteCenter()
        {
            Z("Atık Merkezi", ZoneKind.AtikMerkezi, -1, 52, 76, -24, 4); map.dropSpot = new Vector3(56.5f, 0, -10); map.sortSpots = new[] { new Vector3(62, 0, -13.3f), new Vector3(64.5f, 0, -13.3f), new Vector3(67, 0, -13.3f), new Vector3(69.5f, 0, -13.3f) };
            map.chargeSpots = new Vector3[8]; for (int i = 0; i < 8; i++) map.chargeSpots[i] = new Vector3(54 + i * 1.7f, 0, 1.6f); map.stockSpots = new Vector3[7]; for (int i = 0; i < 7; i++) map.stockSpots[i] = new Vector3(55.2f + i * 3.05f, 0, -21.4f);
            map.truckPath = new[] { new Vector3(-190, 0, -67.5f), new Vector3(81.2f, 0, -67.5f), new Vector3(81.2f, 0, -10), new Vector3(81.2f, 0, 180) };
            k = new MeshKit(); k.Box(64, .0f, -10, 24.4f, .08f, 28.4f, C("B9BEC1"), .3f); void W(float x, float z, float sx, float sz) { k.Box(x, .9f, z, sx, 1.8f, sz, Green, .2f); k.Box(x, 1.84f, z, sx + .06f, .1f, sz + .06f, Dark); }
            W(64, -24, 24, .3f); W(64, 4, 24, .3f); W(52, -19, .3f, 10); W(52, -1, .3f, 10); W(76, -19, .3f, 10); W(76, -.5f, .3f, 9);
            // ayrıştırma bandı
            k.Box(65.5f, .85f, -12.2f, 12, .14f, 1.2f, Dark, .4f); foreach (float x in new[] { 60.5f, 65.5f, 70.5f }) k.Box(x, .4f, -12.2f, .2f, .8f, 1, Steel, .6f); foreach (float z in new[] { -12.85f, -11.55f }) k.Box(65.5f, .95f, z, 12, .16f, .1f, C("F2B632"), .4f); k.Box(59, 1.1f, -12.2f, 1.6f, 1.6f, 1.8f, C("5B6B78"), .3f); for (int i = 0; i < 14; i++) k.Ball(new Vector3(60.4f + i * .8f, 1, -12.2f + (i % 3 - 1) * .25f), Vector3.one * .14f, Data.WasteColor[i % 7], .3f, 6, 5);
            // atık bölmeleri
            for (int i = 0; i < 7; i++) { var p = map.stockSpots[i]; var c = Data.WasteColor[i]; k.Box(p.x, .7f, -23.5f, 2.8f, 1.3f, .15f, c, .4f); foreach (float s in new[] { -1.4f, 1.4f }) k.Box(p.x + s, .55f, -21.8f, .12f, 1, 3.4f, c, .4f); k.Box(p.x, .3f, -20.1f, 2.8f, .5f, .12f, c, .4f); Label(env, Data.WasteName[i], new Vector3(p.x, .06f, -19.2f), .42f, C("22252B"), Flat, 2.9f); }
            for (int i = 0; i < 8; i++) { var p = map.chargeSpots[i]; k.Box(p.x, .05f, 1.6f, 1.3f, .04f, 1.6f, C("F2B632")); k.Box(p.x, .6f, 3.2f, .5f, 1.1f, .3f, Dark, .4f); k.Box(p.x, .9f, 3.03f, .3f, .16f, .03f, C("6BE36B"), .8f); }
            k.Box(56.5f, .06f, -10, 3.6f, .04f, 4.6f, White); k.Box(56.5f, .065f, -10, 3.3f, .04f, 4.3f, C("8FBF6A")); Label(env, "ATIK MERKEZİ", new Vector3(66, .06f, -7.6f), 1.3f, Green, Flat, 16); Label(env, "ROBOT ŞARJ", new Vector3(60, .06f, -.2f), .6f, C("22252B"), Flat, 8); Emit("Atik merkezi", env);
            var piles = New("Atik yiginlari", env).gameObject.AddComponent<StockPiles>(); piles.lit = lit;
        }

        static void Surroundings()
        {
            k = new MeshKit(); var pal = new[] { C("E8D9BF"), C("E3B79A"), C("BCD0D6"), C("E9E6DE"), C("D8C08F"), C("C9A3A0") };
            void Apt(float x, float z, float w, float d, int fl) { var c = pal[Random.Range(0, pal.Length)]; float h = fl * 3; k.Box(x, h / 2, z, w, h, d, c); k.Box(x, h + .3f, z, w + .5f, .6f, d + .5f, Conc2); for (int f = 0; f < fl; f++) { for (float a = -w / 2 + 1.8f; a < w / 2 - 1; a += 3) { k.Box(x + a, f * 3 + 1.7f, z + d / 2, 1.5f, 1.4f, .1f, Glass, .8f); k.Box(x + a, f * 3 + 1.7f, z - d / 2, 1.5f, 1.4f, .1f, Glass, .8f); } for (float a = -d / 2 + 1.8f; a < d / 2 - 1; a += 3) { k.Box(x + w / 2, f * 3 + 1.7f, z + a, .1f, 1.4f, 1.5f, Glass, .8f); k.Box(x - w / 2, f * 3 + 1.7f, z + a, .1f, 1.4f, 1.5f, Glass, .8f); } } }
            for (int i = 0; i < 9; i++) { Apt(-128 + i * 27, 82 + i % 2 * 5, 18, 14, 4 + i * 5 % 5); Apt(-108 - i % 2 * 5, -50 + i * 16, 14, 11, 4 + i * 3 % 4); Apt(108 + i % 2 * 5, -50 + i * 16, 14, 11, 3 + i * 7 % 5); }
            for (int i = 0; i < 26; i++) Tree(-125 + i * 10, -81 - i % 3, i % 5 == 0); Emit("Mahalle", env);
        }

        static void Portals()
        {
            int av = Id("Avlu"), on = Id("Ön Bahçe"), bw = Id("Batı Yolu"), de = Id("Doğu Yolu"), ku = Id("Kuzey Yolu"), hol = Id("Giriş Holü");
            P(av, on, -25, -26, 25, -26); P(on, bw, -52, -26, -44, -26); P(on, de, 44, -26, 52, -26); P(bw, ku, -44, 24.5f, -44, 28.5f); P(de, ku, 44, 24.5f, 44, 28.5f); P(bw, Id("Bahçe"), -52, -25, -52, -5); P(on, Id("Bahçe"), -77, -26, -53, -26); P(de, Id("Basket Sahası"), 52, 11, 52, 28);
            P(de, Id("Atık Merkezi"), 52, -13.5f, 52, -6.5f); P(on, Id("Kaldırım"), -4.5f, -57, 4.5f, -57); P(hol, av, -2.2f, 8, 2.2f, 8); P(hol, ku, -1.4f, 24, 1.4f, 24); P(Id("Konferans Salonu"), ku, -21.2f, 29, -18.8f, 29); P(Id("Spor Salonu"), ku, 22.8f, 29, 25.2f, 29);
            foreach (bool w in new[] { true, false }) { float s = w ? -1 : 1; string n = w ? "Batı" : "Doğu"; int c = Id($"Koridor {n} 0"); P(c, on, 35 * s - 1, -26, 35 * s + 1, -26); P(c, ku, 35 * s - 1, 24, 35 * s + 1, 24); P(Id($"Geçiş {n}"), Id(w ? "Koridor Orta Batı" : "Koridor Orta Doğu"), 26 * s, 8.6f, 26 * s, 12.4f); }
        }

        // ---------- Sahne ayarı ----------
        static void Setup(Transform root)
        {
            var g = new GameObject("OYUN"); var game = g.AddComponent<Game>(); game.map = map; game.litMaterial = lit; g.AddComponent<Interaction>(); new GameObject("ARAYUZ", typeof(RectTransform)).AddComponent<UI>();
            var cam = Camera.main; if (!cam.GetComponent<CameraRig>()) cam.gameObject.AddComponent<CameraRig>(); cam.fieldOfView = 38; cam.farClipPlane = 600; cam.nearClipPlane = .5f; var rig = cam.GetComponent<CameraRig>(); rig.focus = new Vector3(0, 0, 4); rig.dist = 96; rig.pitch = 50; rig.Snap(); EditorUtility.SetDirty(rig);
            var ex = UnityEngine.Object.FindAnyObjectByType<Light>(); ex.transform.rotation = Quaternion.Euler(48, -38, 0); ex.color = C("FFF0D6"); ex.intensity = 1.55f; ex.shadows = LightShadows.Soft; ex.shadowStrength = .8f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = C("B7CDE0"); RenderSettings.ambientEquatorColor = C("B9B7A8"); RenderSettings.ambientGroundColor = C("7A7C68"); RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = C("C5DAE8"); RenderSettings.fogStartDistance = 150; RenderSettings.fogEndDistance = 420;
            var rp = new SerializedObject(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline); void Set(string n, Action<SerializedProperty> a) { var p = rp.FindProperty(n); if (p != null) a(p); } Set("m_ShadowDistance", p => p.floatValue = 170); Set("m_MainLightShadowmapResolution", p => p.intValue = 4096); Set("m_ShadowCascadeCount", p => p.intValue = 4); Set("m_MSAA", p => p.intValue = 4); rp.ApplyModifiedProperties();
            PlayerSettings.productName = "Sıfır Atık";
            map.SetView(-1);
        }
    }
}
