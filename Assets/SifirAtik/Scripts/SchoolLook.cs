using System.Collections.Generic;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Okulun yönetime göre değişen görüntüsü: bilinç arttıkça afiş ve çiçek, çöp biriktikçe sinek ve martı. Yalnızca görseldir.</summary>
    public class SchoolLook : MonoBehaviour
    {
        /// <summary>Her basamağın bilinç eşiği. Geri düşmesi için 4 puan altına inmesi gerekir, böylece titremez.</summary>
        public static readonly float[] Step = { .28f, .38f, .48f, .60f, .75f };
        static readonly string[] News = { "Öğrenciler sınıflara ve koridorlara ilk afişlerini astı.", "Avluya çiçek saksıları geldi.", "Ön bahçede çiçekler açtı, sınıflar afişle doldu.", "Okulun cephesine sıfır atık bayrakları asıldı.", "Bahçeye yeni fidanlar dikildi, kelebekler geldi." };
        public int stage; public int Gulls => gulls.Count; public int Swarms { get { int n = 0; foreach (var f in flies) if (f.activeSelf) n++; return n; } }
        readonly List<GameObject>[] made = new List<GameObject>[5]; float timer; bool ready; int day = -1;
        readonly List<GameObject> flies = new(); readonly List<Gull> gulls = new(); readonly List<Transform> bugs = new();

        void Update()
        {
            timer -= Time.unscaledDeltaTime; if (timer <= 0) { timer = 1; Stage(); Dirt(); }
            for (int i = 0; i < flies.Count; i++) if (flies[i].activeSelf) for (int j = 0; j < 3; j++) flies[i].transform.GetChild(j).localRotation = Quaternion.Euler(Mathf.Sin(Time.time * (1.3f + j)) * 40, Time.time * (190 + j * 70) * (j == 1 ? -1 : 1), Mathf.Cos(Time.time * (1.7f - j * .3f)) * 40);
            for (int i = 0; i < bugs.Count; i++)
            {
                float t = Time.time * .35f + i * 7; var p = new Vector3(-20 + i * 8 + Mathf.Sin(t) * 7, 1.6f + Mathf.Sin(t * 5) * .5f, -40 + Mathf.Cos(t * 1.3f) * 6); bugs[i].rotation = Quaternion.LookRotation(p - bugs[i].position + Vector3.forward * .001f); bugs[i].position = p;
                for (int s = 0; s < 2; s++) bugs[i].GetChild(s).localRotation = Quaternion.Euler(0, 0, (s == 0 ? 1 : -1) * (20 + Mathf.Sin(Time.time * 16 + i) * 50));
            }
        }

        // ---------- İyi yönetim ----------
        void Stage()
        {
            var g = Game.I; float a = g.Awareness; int s = stage; while (s < 5 && a >= Step[s]) s++; while (s > 0 && a < Step[s - 1] - .04f) s--;
            bool quiet = !ready || g.day < day || Mathf.Abs(s - stage) > 1; ready = true; day = g.day; if (s == stage) return; // yeni açılan ya da yüklenen oyunda duyuru yapılmaz
            if (s > stage && !quiet) g.Toast(News[s - 1]); stage = s;
            for (int i = 0; i < 5; i++)
            {
                if (i < s && made[i] == null) { made[i] = new(); Build(i); } else if (i >= s && made[i] != null) { foreach (var o in made[i]) Destroy(o); made[i] = null; if (i == 4) bugs.Clear(); }
            }
        }
        void Add(int i, string key, Transform parent, System.Action<MeshKit> build) => made[i].Add(Art.Make("gorunum" + key, parent, build));
        static readonly Color[] Petal = { Data.Hex("E8503A"), Data.Hex("F2BE22"), Data.Hex("D9589B"), Data.Hex("F5F5F2"), Data.Hex("8C5BD0") };
        static void Flower(MeshKit k, Vector3 p, int c, float s = 1) { k.Ball(p, new Vector3(.24f, .2f, .24f) * s, Data.Hex("4E9A3F"), 0, 6, 4); k.Ball(p + Vector3.up * .2f * s, new Vector3(.17f, .13f, .17f) * s, Petal[c % 5], 0, 6, 4); }
        void Posters(int i, bool second)
        {
            for (int f = 0; f < 3; f++)
            {
                int fl = f; Add(i, $"afis{f}{second}", Game.I.map.interior[f].transform, k =>
                {   // Koridor duvarlarına, kapıların arasına
                    int n = fl * 7 + (second ? 3 : 0);
                    foreach (int s in new[] { -1, 1 }) for (int w = 0; w < 2; w++) for (int r = 0; r < (w == 0 ? 5 : 2); r++)
                            {
                                float x = (w == 0 ? 37 : 33) * s, dir = (w == 0 ? -1 : 1) * s, z = -26 + r * 10 + (second ? 5.6f : 2.6f), y = fl * SchoolMap.FloorH + .72f; x += dir * .12f; var c = Data.WasteColor[n++ % 5];
                                k.Box(x, y, z, .04f, .98f, 1.5f, Color.white); k.Box(x + dir * .03f, y + .12f, z, .02f, .6f, 1.34f, c); k.Box(x + dir * .045f, y + .12f, z, .02f, .3f, .3f, Color.white); k.Box(x + dir * .03f, y - .32f, z, .02f, .1f, 1.1f, Data.Hex("3A3F45")); k.Box(x, y + .55f, z, .3f, .06f, 1.5f, c);
                            }
                    // Dersliklerde tahtanın yanına, kameraya bakan duvara
                    foreach (var o in Game.I.map.zones)
                    {
                        if (o.floor != fl || o.kind is not (ZoneKind.Sinif or ZoneKind.Atolye)) continue; float x = (o.x0 < 0) == second ? o.x0 + .85f : o.x1 - .85f, y = o.Y + .8f, z = o.z1 - .14f; var c = Data.WasteColor[n++ % 5];
                        k.Box(x, y, z, 1.15f, 1.0f, .04f, Color.white); k.Box(x, y + .12f, z - .03f, 1.02f, .62f, .02f, c); k.Ball(new Vector3(x, y + .14f, z - .04f), new Vector3(.17f, .24f, .02f), Color.white, .1f, 10, 6); k.Box(x, y - .34f, z - .03f, .84f, .1f, .02f, Data.Hex("3A3F45"));
                    }
                });
            }
        }
        void Build(int i)
        {
            var facade = Game.I.map.facade[2].transform;
            switch (i)
            {
                case 0:
                    Posters(0, false);
                    Add(0, "pano", transform, k => { foreach (int s in new[] { -1, 1 }) for (int j = 0; j < 2; j++) { var o = new Vector3(s * (15 + j * 5), 0, -24.6f); foreach (float x in new[] { -1.5f, 1.5f }) k.Cyl(o + new Vector3(x, 0, 0), .07f, .07f, 2.5f, Data.Hex("7A5636"), 0, 6); k.Box(o + Vector3.up * 1.75f, new Vector3(3.3f, 1.5f, .12f), Data.Hex("A87B4C")); for (int q = 0; q < 6; q++) foreach (float f in new[] { -.08f, .08f }) k.Box(o + new Vector3(-1.05f + q % 3 * 1.05f, 1.42f + q / 3 * .66f, f), new Vector3(.8f, .5f, .03f), q % 2 == 0 ? Data.WasteColor[(q + j) % 5] : Color.white); } });
                    break;
                case 1:
                    Add(1, "saksi", transform, k => { int c = 0; foreach (int s in new[] { -1, 1 }) for (int j = 0; j < 4; j++) { float x = s * (11 + j * 3.9f); k.Box(x, .3f, 7.1f, 2.8f, .6f, .9f, Data.Hex("A87B4C")); k.Box(x, .6f, 7.1f, 2.5f, .06f, .7f, Data.Hex("5B4330")); for (int q = 0; q < 6; q++) Flower(k, new Vector3(x - 1.05f + q * .42f, .74f, 7.1f + (q % 2 - .5f) * .3f), c++, 1.15f); } });
                    break;
                case 2:
                    Posters(2, true);
                    Add(2, "cicek", transform, k =>
                    {
                        foreach (int s in new[] { -1, 1 }) for (int j = 0; j < 5; j++)
                            {   // Giriş yolunun iki yanında yuvarlak çiçek tarhları
                                var o = new Vector3(s * 8.6f, 0, -36.5f - j * 4.2f); k.Cyl(o, 1.6f, 1.5f, .14f, Data.Hex("6B4E37"), 0, 16); for (int q = 0; q < 13; q++) { float a = q * 2.4f, r = Mathf.Sqrt(q / 13f) * 1.35f; Flower(k, o + new Vector3(Mathf.Cos(a) * r, .24f, Mathf.Sin(a) * r), j + (q < 4 ? 1 : 0), 1.3f); }
                            }
                    });
                    break;
                case 3:
                    Add(3, "bayrak", facade, k =>
                    {
                        foreach (int s in new[] { -1, 1 }) for (int j = 0; j < 3; j++)
                            {
                                float x = s * (29 + j * 6), z = -26.75f; k.Box(x, 9.9f, z, 2.7f, .14f, .14f, Data.Hex("33383E")); k.Box(x, 6.6f, z, 2.4f, 6.4f, .06f, j == 1 ? Data.Hex("2E7D4F") : Color.white);
                                for (int q = 0; q < 5; q++) k.Box(x, 4.2f + q * .5f, z - .05f, 2.4f, .4f, .03f, Data.WasteColor[q]); // şeritler, üstünde yaprak
                                var leaf = j == 1 ? Color.white : Data.Hex("2E7D4F"); k.Ball(new Vector3(x, 8.2f, z - .05f), new Vector3(.62f, .95f, .05f), leaf, .1f, 16, 10); k.Box(x, 7.1f, z - .05f, .09f, .7f, .05f, leaf);
                            }
                    });
                    break;
                case 4:
                    Add(4, "fidan", transform, k =>
                    {
                        for (int j = 0; j < 14; j++)
                        {
                            var o = new Vector3((j % 2 == 0 ? -1 : 1) * (14 + j / 2 * 3.7f), 0, -36 - j % 3 * 2.2f); if (o.x > 36) continue; float h = 1.7f + j % 4 * .2f; k.Cyl(o, .09f, .06f, h, Data.Hex("7A5636"), 0, 6); k.Cyl(o + new Vector3(.4f, 0, 0), .04f, .04f, 1.5f, Data.Hex("C99A63"), 0, 5);
                            k.Ball(o + Vector3.up * (h + .4f), new Vector3(.8f, .85f, .8f), Data.Hex(j % 3 == 0 ? "8CC152" : "6FAE45"), 0, 9, 6); for (int q = 0; q < 5; q++) k.Ball(o + new Vector3(Mathf.Cos(q * 1.26f) * .7f, h + .3f + q % 2 * .4f, Mathf.Sin(q * 1.26f) * .7f), Vector3.one * .13f, Petal[j % 3 == 0 ? 2 : 3], 0, 5, 4);
                        }
                    });
                    for (int j = 0; j < 6; j++)
                    {
                        var b = new GameObject("Kelebek").transform; b.SetParent(transform); made[4].Add(b.gameObject); bugs.Add(b); var c = Petal[j % 5];
                        foreach (int s in new[] { -1, 1 }) { int q = s; Art.Make($"kanat{j % 5}{s}", b, k => { k.Box(q * .2f, 0, .08f, .36f, .02f, .3f, c); k.Box(q * .16f, 0, -.16f, .26f, .02f, .2f, c); }); }
                    }
                    break;
            }
        }

        // ---------- Kötü yönetim ----------
        void Dirt()
        {
            var g = Game.I; var cell = new Dictionary<(int, int, int), (Vector3 sum, int n, int zone)>(); var spots = new List<(Vector3 p, int zone, float w)>(); var open = new List<Litter>();
            foreach (var l in g.litter)
            {
                if (g.map.zones[l.zone].Outdoor) open.Add(l); var k = (Mathf.FloorToInt(l.pos.x / 6), Mathf.RoundToInt(l.pos.y), Mathf.FloorToInt(l.pos.z / 6)); cell.TryGetValue(k, out var v); cell[k] = (v.sum + l.pos, v.n + 1, l.zone);
            }
            foreach (var v in cell.Values) if (v.n >= 8) spots.Add((v.sum / v.n + Vector3.up * .7f, v.zone, v.n)); foreach (var b in g.bins) if (b.Full) spots.Add((b.transform.position + Vector3.up * 1.4f, b.zone, 50));
            spots.RemoveAll(s => !g.map.Visible(s.zone)); spots.Sort((a, b) => b.w.CompareTo(a.w)); int want = Mathf.Min(12, spots.Count);
            while (flies.Count < want) flies.Add(Swarm()); for (int i = 0; i < flies.Count; i++) { flies[i].SetActive(i < want); if (i < want) flies[i].transform.position = spots[i].p; }
            int birds = Mathf.Clamp((open.Count - 30) / 10, 0, 10); if (birds > 0 && gulls.Count == 0) g.Toast("Bahçedeki çöpe martılar üşüştü!", true);
            while (gulls.Count < birds) gulls.Add(Gull.Create(transform, gulls.Count)); while (gulls.Count > birds) { gulls[^1].Leave(); gulls.RemoveAt(gulls.Count - 1); }
            foreach (var x in gulls) x.food = open;
        }
        GameObject Swarm()
        {
            var o = new GameObject("Sinekler"); o.transform.SetParent(transform);
            for (int j = 0; j < 3; j++) { int q = j; Art.Make("sinek" + j, o.transform, k => { for (int i = 0; i < 6; i++) { float a = i * 1.05f + q, r = .5f + (i * 37 + q * 11) % 10 * .07f; k.Ball(new Vector3(Mathf.Cos(a) * r, (i % 3 - 1) * .35f, Mathf.Sin(a) * r), new Vector3(.075f, .06f, .075f), Data.Hex("1B1B1F"), .3f, 5, 4); } }); }
            return o;
        }
    }

    /// <summary>Bahçedeki çöpün üstünde dönen, arada inip gagalayan martı.</summary>
    public class Gull : MonoBehaviour
    {
        public List<Litter> food; Transform wl, wr; int id; float t, eat; Vector3? land; bool leaving; Vector3 mid;
        public static Gull Create(Transform p, int i)
        {
            var g = new GameObject("Marti").AddComponent<Gull>(); g.transform.SetParent(p); g.id = i; g.t = i * 2.1f; g.transform.position = new Vector3(-70 + i * 14, 24, -75); g.eat = Random.Range(3, 14f); Color w = Data.Hex("F7F7F4"), gr = Data.Hex("9AA5B0"), or = Data.Hex("F0932B"), bk = Data.Hex("26292E");
            Art.Make("marti", g.transform, k => { k.Ball(new Vector3(0, .35f, 0), new Vector3(.24f, .22f, .52f), w, .1f, 10, 7); k.Ball(new Vector3(0, .58f, .46f), Vector3.one * .17f, w, .1f, 8, 6); k.Box(0, .55f, .7f, .06f, .06f, .2f, or); k.Box(0, .37f, -.58f, .26f, .04f, .3f, w); foreach (float x in new[] { -.09f, .09f }) { k.Box(x, .1f, 0, .03f, .2f, .03f, or); k.Ball(new Vector3(x * 1.7f, .62f, .56f), Vector3.one * .03f, bk, .4f, 5, 4); } });
            Transform Wing(int s) { var x = Art.Make("martikanat" + s, g.transform, k => { k.Box(s * .5f, 0, 0, .9f, .05f, .42f, gr); k.Box(s * 1.1f, 0, -.05f, .4f, .04f, .28f, gr); k.Box(s * 1.36f, 0, -.07f, .2f, .04f, .2f, bk); }).transform; x.localPosition = new Vector3(s * .12f, .45f, 0); return x; }
            g.wl = Wing(-1); g.wr = Wing(1); g.transform.localScale = Vector3.one * 1.25f; return g;
        }
        public void Leave() { leaving = true; Destroy(gameObject, 6); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt == 0) return; t += dt; var p = transform.position; eat -= dt; bool down = false;
            if (!leaving && food != null && food.Count > 0) { if (eat <= 0 && land == null) { var l = food[Random.Range(0, food.Count)]; land = l.pos; eat = 9; } else if (eat <= 0) { land = null; eat = Random.Range(6, 16f); } }
            Vector3 goal; if (leaving) goal = p + new Vector3(20, 14, -20); else if (land != null) { goal = land.Value + Vector3.up * .02f; down = (goal - p).magnitude < .15f; }
            else { if (food != null && food.Count > 0) mid = Vector3.Lerp(mid, food[id % food.Count].pos, dt * .3f); float a = t * .55f + id, r = 7 + id % 4 * 3; goal = new Vector3(mid.x + Mathf.Cos(a) * r, 7 + id % 3 * 2.4f, mid.z + Mathf.Sin(a) * r); }
            var d = goal - p; if (!down && d.sqrMagnitude > .001f) { transform.position = p + Vector3.ClampMagnitude(d, 9 * dt); var f = d; f.y *= .3f; if (f.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f), dt * 5); }
            else if (down) { var e = transform.eulerAngles; transform.rotation = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(t * 7)) * 28, e.y, 0); }
            float flap = down ? 0 : Mathf.Sin(t * (land != null ? 13 : 6)) * 28 + 8; wl.localRotation = Quaternion.Euler(0, down ? -68 : 0, -flap); wr.localRotation = Quaternion.Euler(0, down ? 68 : 0, flap); float fold = down ? .55f : 1; wl.localScale = wr.localScale = new Vector3(fold, 1, 1);
        }
    }
}
