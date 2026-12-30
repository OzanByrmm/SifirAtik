using System.Collections.Generic;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Çalışma anında üretilen görseller: insanlar, robotlar, kutular, çöpler.</summary>
    public static class Art
    {
        static Material lit;
        static readonly Dictionary<string, Material> mats = new();
        static readonly Dictionary<string, (Mesh, Material[])> meshes = new();

        public static void Init(Material baseMat) { lit = baseMat; mats.Clear(); meshes.Clear(); }
        public static Material Mat(Color c, float s)
        {
            string k = ColorUtility.ToHtmlStringRGB(c) + s.ToString("0.0");
            if (mats.TryGetValue(k, out var m) && m) return m;
            m = new Material(lit) { name = k }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", s);
            return mats[k] = m;
        }

        public static GameObject Make(string key, Transform parent, System.Action<MeshKit> build)
        {
            if (!meshes.TryGetValue(key, out var e) || !e.Item1)
            {
                var k = new MeshKit(); build(k);
                var m = k.ToMesh(key, Mat, out var ma); meshes[key] = e = (m, ma);
            }
            var g = new GameObject(key); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = e.Item1;
            g.AddComponent<MeshRenderer>().sharedMaterials = e.Item2;
            return g;
        }

        public class Rig { public Transform root, legL, legR, armL, armR; }
        static readonly Color[] Skin = { Data.Hex("F0C8A4"), Data.Hex("E3B089"), Data.Hex("C98F66") };
        static readonly Color[] Hair = { Data.Hex("2B1D16"), Data.Hex("4A3020"), Data.Hex("17151A"), Data.Hex("8A5A2C") };

        /// <summary>look: 0 öğrenci, 1 temizlik görevlisi, 2 ayrıştırıcı, 3 eğitimci, 4/5 robot takımı üyeleri</summary>
        public static Rig Person(Transform parent, int look, int variant)
        {
            Color skin = Skin[variant % 3], hair = Hair[variant / 3 % 4]; bool longHair = variant % 2 == 0;
            Color top, pants = Data.Hex("4B5160");
            switch (look)
            {
                case 1: top = Data.Hex("F07D1A"); pants = Data.Hex("2F4A6B"); break;
                case 2: top = Data.Hex("2E8B57"); pants = Data.Hex("2E8B57"); break;
                case 3: top = Data.Hex("2B3350"); pants = Data.Hex("2B3350"); break;
                case 4: top = Data.Hex("C8202F"); break;
                case 5: top = Data.Hex("1F5FBF"); break;
                default: top = variant % 5 < 3 ? Data.Hex("8C2F45") : Data.Hex("EDEDED"); break;
            }
            bool uncle = look == 1 && variant == 12; string id = look + "_" + (uncle ? 12 : variant % 12) + "_" + (look == 0 ? variant % 5 / 3 : 0);
            var r = new Rig { root = new GameObject("Model").transform }; r.root.SetParent(parent, false);
            Make("govde" + id, r.root, k =>
            {
                k.Cyl(new Vector3(0, .78f, 0), .21f, .25f, .5f, top, .1f, 10);
                k.Ball(new Vector3(0, 1.28f, 0), new Vector3(.25f, .12f, .2f), top);
                k.Ball(new Vector3(0, .8f, 0), new Vector3(.22f, .14f, .19f), pants);
                k.Cyl(new Vector3(0, 1.34f, 0), .07f, .07f, .12f, skin, .1f, 8);
                k.Ball(new Vector3(0, 1.62f, 0), new Vector3(.21f, .24f, .21f), skin, .2f);
                if (look == 1 || look == 2)
                {
                    var cap = look == 1 ? Data.Hex("1F7A4D") : Data.Hex("F2C230");
                    k.Ball(new Vector3(0, 1.72f, -.01f), new Vector3(.235f, .17f, .235f), cap);
                    k.Box(0, 1.7f, .22f, .26f, .03f, .18f, cap);
                    k.Box(0, 1.02f, 0, .5f, .06f, .47f, Data.Hex("F4F0C0"), .5f);
                    if (uncle) { var grey = Data.Hex("D9D6CF"); k.Ball(new Vector3(-.055f, 1.56f, .2f), new Vector3(.07f, .03f, .035f), grey); k.Ball(new Vector3(.055f, 1.56f, .2f), new Vector3(.07f, .03f, .035f), grey); foreach (float s in new[] { -.2f, .2f }) k.Ball(new Vector3(s, 1.6f, 0), new Vector3(.03f, .08f, .08f), grey); }
                }
                else
                {
                    k.Ball(new Vector3(0, 1.7f, -.04f), new Vector3(.23f, .2f, .22f), hair);
                    if (longHair) k.Ball(new Vector3(0, 1.52f, -.14f), new Vector3(.2f, .26f, .11f), hair);
                    if (look == 0) k.Box(0, 1.05f, -.27f, .34f, .42f, .16f, Color.HSVToRGB(variant * .137f % 1, .55f, .65f));
                    if (look == 3) k.Box(0, 1.14f, .235f, .07f, .3f, .03f, Data.Hex("C23B3B"));
                }
                k.Ball(new Vector3(-.08f, 1.64f, .195f), new Vector3(.025f, .035f, .02f), Color.black, .6f, 6, 4);
                k.Ball(new Vector3(.08f, 1.64f, .195f), new Vector3(.025f, .035f, .02f), Color.black, .6f, 6, 4);
            });
            Transform Limb(string n, Vector3 p, System.Action<MeshKit> b) { var g = Make(n, r.root, b); g.transform.localPosition = p; return g.transform; }
            System.Action<MeshKit> leg = k => { k.Cyl(new Vector3(0, -.74f, 0), .075f, .1f, .74f, pants, .1f, 8); k.Box(0, -.74f, .05f, .15f, .1f, .28f, Data.Hex("24262B")); };
            System.Action<MeshKit> arm = k => { k.Cyl(new Vector3(0, -.3f, 0), .06f, .075f, .32f, top, .1f, 8); k.Cyl(new Vector3(0, -.52f, 0), .05f, .055f, .24f, skin, .1f, 8); };
            r.legL = Limb("bacak" + id, new Vector3(-.11f, .8f, 0), leg); r.legR = Limb("bacak" + id, new Vector3(.11f, .8f, 0), leg);
            r.armL = Limb("kol" + id, new Vector3(-.3f, 1.27f, 0), arm); r.armR = Limb("kol" + id, new Vector3(.3f, 1.27f, 0), arm);
            return r;
        }

        /// <summary>FRC tarzı temizlik robotu: tamponlu şasi, ön silindir, çöp haznesi, sensör direği.</summary>
        public static Transform Robot(Transform parent, int team, RobotSpec sp)
        {
            var bumper = team == 0 ? Data.Hex("C8202F") : Data.Hex("1F5FBF");
            float h = sp.body == 0 ? .42f : sp.body == 1 ? .62f : .95f; return Make("robot" + team + "_" + sp.Code, parent, k =>
            {
                Color alu = Data.Hex("C9D0D6"), dark = Data.Hex("22262B");
                k.Box(0, .3f, 0, .95f, .14f, 1.15f, alu, .6f);
                k.Box(0, .3f, .62f, 1.15f, .2f, .12f, bumper); k.Box(0, .3f, -.62f, 1.15f, .2f, .12f, bumper);
                k.Box(-.55f, .3f, 0, .12f, .2f, 1.3f, bumper); k.Box(.55f, .3f, 0, .12f, .2f, 1.3f, bumper);
                foreach (float x in new[] { -.42f, .42f }) foreach (float z in new[] { -.4f, 0, .4f })
                        k.Cyl(new Vector3(x - .05f, .16f, z), .16f, .16f, .1f, dark, .1f, 12, Quaternion.Euler(0, 0, -90));
                k.Box(0, .37f + h / 2, -.18f, sp.body == 2 ? .88f : .75f, h, sp.body == 2 ? .8f : .65f, Data.Hex(sp.body == 0 ? "9ED45F" : sp.body == 1 ? "7BC143" : "4E9A3F"), .3f);
                k.Box(0, .37f + h, -.18f, .66f, .03f, .56f, dark); float top = h - .62f;
                if (sp.bat != 1) k.Box(0, .5f, -.66f, sp.bat == 2 ? .7f : .3f, sp.bat == 2 ? .36f : .16f, .2f, Data.Hex("F2B632"), .4f);
                if (sp.mouth == 2) { k.Cyl(new Vector3(-.3f, .4f, .4f), .06f, .06f, .8f, alu, .6f, 8, Quaternion.Euler(28, 0, 0)); k.Box(-.3f, 1.02f, 1.02f, .06f, .06f, .55f, alu, .6f, Quaternion.Euler(35, 0, 0)); foreach (float s in new[] { -.1f, .1f }) k.Box(-.3f + s, .78f, 1.28f, .04f, .22f, .06f, dark); }
                float mw = sp.mouth == 1 ? .75f : .42f; k.Cyl(new Vector3(-mw, .5f, .72f), .1f, .1f, mw * 2, Data.Hex("F2A31B"), .3f, 10, Quaternion.Euler(0, 0, -90));
                k.Box(-.44f, .42f, .55f, .05f, .08f, .5f, alu, .6f, Quaternion.Euler(-15, 0, 0)); k.Box(.44f, .42f, .55f, .05f, .08f, .5f, alu, .6f, Quaternion.Euler(-15, 0, 0));
                k.Cyl(new Vector3(.3f, .99f + top, -.42f), .025f, .025f, .45f, alu, .6f, 6);
                k.Box(.3f, 1.47f + top, -.4f, .2f, .13f, .16f, dark, .5f); k.Ball(new Vector3(.3f, 1.47f + top, -.31f), new Vector3(.045f, .045f, .03f), Data.Hex("45E0FF"), .9f, 8, 5);
                k.Cyl(new Vector3(.3f, 1.54f + top, -.42f), .05f, .04f, .08f, Data.Hex("FF8A1F"), .8f, 8);
                if (sp.sensor == 1) { k.Box(-.18f, .37f + h + .16f, .06f, .26f, .2f, .22f, Data.Hex("F4F6F7"), .5f); k.Cyl(new Vector3(-.18f, .37f + h + .16f, .17f), .07f, .07f, .06f, Data.Hex("2F78C4"), .9f, 12, Quaternion.Euler(90, 0, 0)); }
                if (sp.sensor == 2) { k.Cyl(new Vector3(-.15f, .37f + h, -.18f), .1f, .1f, .12f, dark, .4f, 12); k.Cyl(new Vector3(-.15f, .49f + h, -.18f), .16f, .16f, .14f, Data.Hex("19A7A0"), .8f, 16); }
            }).transform;
        }

        public static GameObject Bin(Transform parent, BinKind kind) => Make("kutu" + kind, parent, k =>
        {
            Color dark = Data.Hex("33383E");
            if (kind == BinKind.Cop)
            {
                k.Cyl(new Vector3(0, .05f, 0), .27f, .33f, .85f, dark, .3f, 14);
                k.Cyl(new Vector3(0, .9f, 0), .36f, .3f, .1f, Data.Hex("555C64"), .4f, 14);
                k.Cyl(new Vector3(0, 1.0f, 0), .16f, .16f, .01f, Color.black, .1f, 12);
            }
            else if (kind == BinKind.GeriDonusum)
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = (i - 2) * .5f; var c = Data.WasteColor[i];
                    k.Box(x, .52f, 0, .46f, .95f, .5f, c, .35f);
                    k.Box(x, 1.03f, 0, .47f, .07f, .52f, c * .7f + Color.black * .3f, .35f);
                    k.Box(x, .82f, .252f, .28f, .11f, .01f, Color.black);
                    k.Box(x, .5f, .252f, .22f, .22f, .01f, Color.white);
                }
                k.Box(0, .03f, 0, 2.55f, .06f, .56f, dark);
                k.Box(-1.26f, .95f, -.24f, .05f, 1.8f, .05f, dark); k.Box(1.26f, .95f, -.24f, .05f, 1.8f, .05f, dark);
                k.Box(0, 1.62f, -.24f, 2.55f, .42f, .05f, Data.Hex("1F7A4D")); k.Box(0, 1.62f, -.21f, 1.9f, .1f, .02f, Color.white);
            }
            else
            {
                k.Box(0, .55f, 0, .42f, 1.1f, .36f, Data.WasteColor[5], .4f);
                k.Box(0, 1.12f, 0, .46f, .06f, .4f, dark); k.Cyl(new Vector3(0, .85f, .15f), .09f, .09f, .05f, Color.black, .1f, 12, Quaternion.Euler(90, 0, 0));
                k.Box(0, .5f, .185f, .26f, .12f, .01f, Color.white);
            }
        });

        public static GameObject Litter(Transform parent, Waste w) => Make("cop" + w, parent, k =>
        {
            switch (w)
            {
                case Waste.Kagit: k.Ball(new Vector3(0, .13f, 0), new Vector3(.17f, .13f, .15f), Data.Hex("F5F3EC"), 0, 5, 4); k.Box(.16f, .03f, .14f, .24f, .02f, .3f, Data.Hex("DDE8F5")); break;
                case Waste.Plastik:
                    var q = Quaternion.Euler(90, 35, 0);
                    k.Cyl(new Vector3(0, .1f, 0), .1f, .1f, .32f, Data.Hex("7FD0F0"), .8f, 9, q); k.Cyl(q * Vector3.up * .32f + Vector3.up * .1f, .1f, .04f, .1f, Data.Hex("7FD0F0"), .8f, 9, q);
                    k.Cyl(q * Vector3.up * .42f + Vector3.up * .1f, .05f, .05f, .05f, Data.Hex("F2BE22"), .3f, 8, q); break;
                case Waste.Cam: k.Cyl(new Vector3(0, .1f, 0), .1f, .1f, .28f, Data.Hex("2F8F4E"), .9f, 9, Quaternion.Euler(90, -20, 0)); k.Cyl(new Vector3(-.1f, .1f, .26f), .05f, .04f, .16f, Data.Hex("2F8F4E"), .9f, 8, Quaternion.Euler(90, -20, 0)); break;
                case Waste.Metal: k.Cyl(new Vector3(0, .09f, 0), .09f, .09f, .25f, Data.Hex("D8343F"), .8f, 10, Quaternion.Euler(90, 60, 0)); k.Cyl(new Vector3(-.03f, .09f, -.02f), .08f, .08f, .3f, Data.Hex("C9D0D6"), .8f, 10, Quaternion.Euler(90, 60, 0)); break;
                case Waste.Organik: k.Ball(new Vector3(0, .12f, 0), new Vector3(.12f, .12f, .12f), Data.Hex("B6402E"), .4f, 8, 6); k.Box(.18f, .04f, .05f, .26f, .05f, .09f, Data.Hex("F0D24A"), .1f, Quaternion.Euler(0, 40, 0)); break;
                case Waste.Pil: k.Cyl(new Vector3(0, .07f, 0), .07f, .07f, .22f, Data.Hex("2A2A2A"), .6f, 9, Quaternion.Euler(90, 10, 0)); k.Cyl(new Vector3(.04f, .07f, .22f), .07f, .07f, .1f, Data.Hex("D9822B"), .7f, 9, Quaternion.Euler(90, 10, 0)); break;
                default: k.Box(0, .05f, 0, .34f, .07f, .24f, Data.Hex("B0427A"), .5f, Quaternion.Euler(6, 25, 8)); break;
            }
        });

        public static GameObject Bag(Transform parent) => Make("poset", parent, k =>
        {
            k.Ball(new Vector3(0, .3f, 0), new Vector3(.3f, .32f, .28f), Data.Hex("24272B"), .6f, 10, 7);
            k.Cyl(new Vector3(0, .56f, 0), .1f, .16f, .14f, Data.Hex("24272B"), .6f, 8);
        });

        public static GameObject Ring(Transform parent) => Make("halka", parent, k =>
        {
            for (int i = 0; i < 28; i++)
            {
                Vector3 D(int j) => new(Mathf.Cos(j * Mathf.PI / 14), 0, Mathf.Sin(j * Mathf.PI / 14));
                k.Quad(D(i) * .75f, D(i) * .92f, D(i + 1) * .92f, D(i + 1) * .75f, Vector3.up, Data.Hex("B8F13C"));
            }
        });

        public static GameObject Truck(Transform parent) => Make("kamyon", parent, k =>
        {
            Color g = Data.Hex("2E8B57"), d = Data.Hex("23272C");
            k.Box(0, .7f, 0, 2.2f, .3f, 7, d); k.Box(0, 2.1f, -.9f, 2.4f, 2.5f, 5, g, .4f); k.Box(0, 2.1f, -3.5f, 2.1f, 2.1f, .4f, d);
            k.Box(0, 1.75f, 2.6f, 2.3f, 1.8f, 1.7f, Color.white, .5f); k.Box(0, 2.1f, 3.46f, 2, .8f, .04f, Data.Hex("2C4B66"), .9f);
            k.Box(-1.21f, 2.2f, -.9f, .02f, .5f, 3, Color.white); k.Box(1.21f, 2.2f, -.9f, .02f, .5f, 3, Color.white);
            foreach (float z in new[] { 2.4f, -1.2f, -2.6f }) foreach (float x in new[] { -1.15f, .85f }) k.Cyl(new Vector3(x, .5f, z), .5f, .5f, .3f, d, .1f, 14, Quaternion.Euler(0, 0, -90));
        });
    }
}
