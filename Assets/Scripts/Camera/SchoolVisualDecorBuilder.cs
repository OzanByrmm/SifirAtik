using System.Collections.Generic;
using UnityEngine;

public class SchoolVisualDecorBuilder : MonoBehaviour
{
    public static SchoolVisualDecorBuilder Instance { get; private set; }

    private const float FLOOR_STEP_Y = 5.5f;
    private readonly Dictionary<Color32, Material> matCache = new Dictionary<Color32, Material>();
    private Shader cachedLitShader;
    private bool built = false;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        BuildAllDecor();
    }

    public void BuildAllDecor()
    {
        if (built) return;
        built = true;

        cachedLitShader = Shader.Find("Universal Render Pipeline/Lit");
        if (cachedLitShader == null) cachedLitShader = Shader.Find("Standard");

        BuildFloor0Decor();
        BuildClassroomsDecor();
        BuildCourtyardDecor();
    }

    Material GetSharedMat(Color color, float smoothness = 0.25f)
    {
        Color32 key = color;
        if (matCache.TryGetValue(key, out Material existing) && existing != null)
            return existing;

        Material mat = new Material(cachedLitShader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        mat.enableInstancing = true;
        matCache[key] = mat;
        return mat;
    }

    GameObject MakeDecor(PrimitiveType type, string objName, Transform parent, Vector3 worldOrLocalPos, Vector3 scale, Color color, Quaternion? rot = null, bool local = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = objName;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        if (parent != null) go.transform.SetParent(parent, false);
        if (local)
        {
            go.transform.localPosition = worldOrLocalPos;
            go.transform.localRotation = rot ?? Quaternion.identity;
        }
        else
        {
            go.transform.position = worldOrLocalPos;
            go.transform.rotation = rot ?? Quaternion.identity;
        }
        go.transform.localScale = scale;

        Renderer rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.sharedMaterial = GetSharedMat(color);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go;
    }

    void BuildFloor0Decor()
    {
        GameObject floor0 = GameObject.Find("Kat_0_Yemekhane_Kantin");
        Transform root = new GameObject("Decor_Kat0").transform;
        if (floor0 != null) root.SetParent(floor0.transform, true);

        // 1. Kantin Çizgili Tente (Mavi / Beyaz)
        Color blueAwning = new Color(0.20f, 0.48f, 0.84f);
        Color whiteAwning = new Color(0.95f, 0.96f, 0.98f);
        for (int s = 0; s < 6; s++)
        {
            float ax = -20.5f + s * 1.8f;
            MakeDecor(PrimitiveType.Cube, $"KantinTente_{s}", root,
                new Vector3(ax, 3.05f, 6.2f), new Vector3(1.75f, 0.14f, 2.6f),
                (s % 2 == 0) ? blueAwning : whiteAwning,
                Quaternion.Euler(14f, 0f, 0f));
        }

        // Kantin Tezgah Üstü Cam / Gövde Vurgusu
        MakeDecor(PrimitiveType.Cube, "KantinTezgahOn", root,
            new Vector3(-16f, 0.65f, 6.8f), new Vector3(10.5f, 1.3f, 0.4f),
            new Color(0.18f, 0.36f, 0.58f));

        // 2. Yemekhane Masalarının Yanına Ahşap Banklar
        Color woodBench = new Color(0.60f, 0.41f, 0.24f);
        int foundTables = 0;
        for (int i = 1; i <= 4; i++)
        {
            GameObject tbl = GameObject.Find($"Yemekhane_Dikey_Masa_{i}");
            if (tbl != null)
            {
                foundTables++;
                Vector3 tp = tbl.transform.position;
                MakeDecor(PrimitiveType.Cube, $"YemekhaneBank_{i}_L", root,
                    new Vector3(tp.x - 1.35f, 0.35f, tp.z), new Vector3(0.42f, 0.32f, 5.2f), woodBench);
                MakeDecor(PrimitiveType.Cube, $"YemekhaneBank_{i}_R", root,
                    new Vector3(tp.x + 1.35f, 0.35f, tp.z), new Vector3(0.42f, 0.32f, 5.2f), woodBench);
            }
        }
        if (foundTables == 0)
        {
            for (int i = 0; i < 4; i++)
            {
                float tx = -2f + i * 4.2f;
                MakeDecor(PrimitiveType.Cube, $"YemekhaneBankFb_{i}_L", root,
                    new Vector3(tx - 1.15f, 0.35f, 2.0f), new Vector3(0.40f, 0.30f, 4.2f), woodBench);
                MakeDecor(PrimitiveType.Cube, $"YemekhaneBankFb_{i}_R", root,
                    new Vector3(tx + 1.15f, 0.35f, 2.0f), new Vector3(0.40f, 0.30f, 4.2f), woodBench);
            }
        }

        // 3. Zemin Kat Koridor Halı/Şerit Yolu
        MakeDecor(PrimitiveType.Cube, "KoridorSeridi_K0", root,
            new Vector3(0f, 0.03f, -6.2f), new Vector3(38f, 0.04f, 1.5f),
            new Color(0.28f, 0.56f, 0.48f));

        // 4. Duyuru Panosu
        MakeDecor(PrimitiveType.Cube, "DuyuruPanosuCerceve_K0", root,
            new Vector3(-7f, 2.0f, -1.2f), new Vector3(3.4f, 1.6f, 0.14f),
            new Color(0.48f, 0.31f, 0.16f));
        MakeDecor(PrimitiveType.Cube, "DuyuruPanosuIc_K0", root,
            new Vector3(-7f, 2.0f, -1.28f), new Vector3(3.1f, 1.32f, 0.08f),
            new Color(0.84f, 0.72f, 0.50f));
        MakeDecor(PrimitiveType.Cube, "DuyuruNot1", root,
            new Vector3(-7.7f, 2.15f, -1.34f), new Vector3(0.65f, 0.55f, 0.03f),
            new Color(0.98f, 0.94f, 0.64f));
        MakeDecor(PrimitiveType.Cube, "DuyuruNot2", root,
            new Vector3(-6.4f, 1.95f, -1.34f), new Vector3(0.75f, 0.60f, 0.03f),
            new Color(0.78f, 0.92f, 0.98f));
    }

    void BuildClassroomsDecor()
    {
        float[] classX = { -18f, -3f, 13f };
        Color boardGreen = new Color(0.14f, 0.36f, 0.24f);
        Color woodFrame = new Color(0.50f, 0.33f, 0.18f);
        Color deskTop = new Color(0.76f, 0.60f, 0.40f);
        Color deskLeg = new Color(0.32f, 0.36f, 0.42f);
        Color[] posterColors = {
            new Color(0.96f, 0.80f, 0.22f),
            new Color(0.24f, 0.58f, 0.94f),
            new Color(0.26f, 0.76f, 0.44f),
            new Color(0.90f, 0.52f, 0.22f)
        };

        for (int f = 1; f <= 3; f++)
        {
            GameObject flObj = GameObject.Find($"Kat_{f}_Siniflar");
            Transform flRoot = new GameObject($"Decor_Kat{f}").transform;
            if (flObj != null) flRoot.SetParent(flObj.transform, true);

            float y = f * FLOOR_STEP_Y;

            // Koridor Şeridi
            MakeDecor(PrimitiveType.Cube, $"KoridorSeridi_K{f}", flRoot,
                new Vector3(0f, y + 0.03f, -6.2f), new Vector3(38f, 0.04f, 1.35f),
                new Color(0.26f + f * 0.04f, 0.48f, 0.64f));

            // 3 Sınıf
            for (int c = 0; c < classX.Length; c++)
            {
                float cx = classX[c];

                // Yeşil Yazı Tahtası + Ahşap Çerçeve
                MakeDecor(PrimitiveType.Cube, $"TahtaCerceve_K{f}_{c}", flRoot,
                    new Vector3(cx, y + 2.2f, 8.9f), new Vector3(5.6f, 1.8f, 0.12f), woodFrame);
                MakeDecor(PrimitiveType.Cube, $"Tahta_K{f}_{c}", flRoot,
                    new Vector3(cx, y + 2.2f, 8.8f), new Vector3(5.2f, 1.48f, 0.08f), boardGreen);

                // Öğretmen Masası
                MakeDecor(PrimitiveType.Cube, $"OgretmenMasasi_K{f}_{c}", flRoot,
                    new Vector3(cx - 1.6f, y + 0.55f, 7.1f), new Vector3(2.2f, 0.72f, 0.9f), woodFrame);

                // 6 Öğrenci Sırası (2x3)
                for (int row = 0; row < 2; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        float dx = cx - 2.6f + col * 2.6f;
                        float dz = 4.6f - row * 2.2f;
                        MakeDecor(PrimitiveType.Cube, $"SiraUst_K{f}_{c}_{row}_{col}", flRoot,
                            new Vector3(dx, y + 0.62f, dz), new Vector3(1.55f, 0.10f, 0.78f), deskTop);
                        MakeDecor(PrimitiveType.Cube, $"SiraAlt_K{f}_{c}_{row}_{col}", flRoot,
                            new Vector3(dx, y + 0.31f, dz), new Vector3(1.30f, 0.52f, 0.55f), deskLeg);
                    }
                }
            }

            // Renkli Sıfır Atık Koridor Posterleri
            for (int p = 0; p < 4; p++)
            {
                float px = -14f + p * 9.5f;
                MakeDecor(PrimitiveType.Cube, $"SifirAtikPoster_K{f}_{p}", flRoot,
                    new Vector3(px, y + 2.0f, -1.8f), new Vector3(1.25f, 1.55f, 0.08f),
                    posterColors[(p + f) % posterColors.Length]);
            }
        }
    }

    void BuildCourtyardDecor()
    {
        GameObject building = GameObject.Find("Okul_4_Katli_Bina");
        Transform root = new GameObject("Decor_Bahce").transform;
        if (building != null) root.SetParent(building.transform, true);

        // 1. Okul Giriş Kemeri (0, 0, -18.5)
        Color archCol = new Color(0.24f, 0.36f, 0.52f);
        Color archAccent = new Color(0.22f, 0.68f, 0.44f);
        MakeDecor(PrimitiveType.Cube, "GirisKemerSol", root, new Vector3(-4.2f, 2.3f, -18.5f), new Vector3(0.75f, 4.6f, 0.75f), archCol);
        MakeDecor(PrimitiveType.Cube, "GirisKemerSag", root, new Vector3(4.2f, 2.3f, -18.5f), new Vector3(0.75f, 4.6f, 0.75f), archCol);
        MakeDecor(PrimitiveType.Cube, "GirisKemerUst", root, new Vector3(0f, 4.85f, -18.5f), new Vector3(9.6f, 0.85f, 1.0f), archAccent);

        // 2. Bayrak Direği ve Türk Bayrağı (-10, 0, -24)
        MakeDecor(PrimitiveType.Cylinder, "BayrakDiregi", root, new Vector3(-10f, 4.8f, -24f), new Vector3(0.18f, 4.8f, 0.18f), new Color(0.84f, 0.86f, 0.90f));
        MakeDecor(PrimitiveType.Sphere, "BayrakAlem", root, new Vector3(-10f, 9.75f, -24f), new Vector3(0.38f, 0.38f, 0.38f), new Color(0.95f, 0.78f, 0.22f));
        MakeDecor(PrimitiveType.Cube, "TurkBayragi", root, new Vector3(-8.5f, 8.7f, -24f), new Vector3(2.8f, 1.8f, 0.08f), new Color(0.86f, 0.14f, 0.18f));
        MakeDecor(PrimitiveType.Cylinder, "BayrakHilal", root, new Vector3(-8.9f, 8.7f, -23.94f), new Vector3(0.55f, 0.05f, 0.55f), Color.white, Quaternion.Euler(90f, 0f, 0f));

        // 3. Mini Basketbol Sahası (12, 0.02, -33)
        Color courtBlue = new Color(0.24f, 0.44f, 0.64f);
        Color lineWhite = new Color(0.94f, 0.96f, 0.98f);
        MakeDecor(PrimitiveType.Cube, "BasketSahaZemin", root, new Vector3(12f, 0.02f, -33f), new Vector3(13f, 0.04f, 8.5f), courtBlue);
        MakeDecor(PrimitiveType.Cube, "BasketOrtaCizgi", root, new Vector3(12f, 0.045f, -33f), new Vector3(0.16f, 0.02f, 8.3f), lineWhite);
        MakeDecor(PrimitiveType.Cube, "BasketCerceveK", root, new Vector3(12f, 0.045f, -28.9f), new Vector3(13f, 0.02f, 0.16f), lineWhite);
        MakeDecor(PrimitiveType.Cube, "BasketCerceveG", root, new Vector3(12f, 0.045f, -37.1f), new Vector3(13f, 0.02f, 0.16f), lineWhite);

        // 2 Basketbol Potası
        BuildHoop(root, new Vector3(5.8f, 0f, -33f), 1f);
        BuildHoop(root, new Vector3(18.2f, 0f, -33f), -1f);

        // 4. 8 Low-Poly Ağaç (x = ±36..44)
        Vector3[] treePositions = {
            new Vector3(-37f, 0f, -28f),
            new Vector3(-42f, 0f, -18f),
            new Vector3(-38f, 0f, -6f),
            new Vector3(-43f, 0f, 8f),
            new Vector3(37f, 0f, -28f),
            new Vector3(42f, 0f, -16f),
            new Vector3(38f, 0f, -4f),
            new Vector3(43f, 0f, 10f)
        };
        Color trunkCol = new Color(0.42f, 0.28f, 0.16f);
        Color leafA = new Color(0.22f, 0.58f, 0.30f);
        Color leafB = new Color(0.28f, 0.68f, 0.36f);
        for (int i = 0; i < treePositions.Length; i++)
        {
            Vector3 tp = treePositions[i];
            float hScale = 1f + (i % 3) * 0.18f;
            MakeDecor(PrimitiveType.Cylinder, $"AgacGovde_{i}", root,
                tp + new Vector3(0f, 1.4f * hScale, 0f), new Vector3(0.55f, 1.4f * hScale, 0.55f), trunkCol);
            MakeDecor(PrimitiveType.Sphere, $"AgacTacA_{i}", root,
                tp + new Vector3(0f, 3.4f * hScale, 0f), new Vector3(2.8f, 2.2f, 2.8f), (i % 2 == 0) ? leafA : leafB);
            MakeDecor(PrimitiveType.Sphere, $"AgacTacB_{i}", root,
                tp + new Vector3(0.4f, 4.5f * hScale, -0.2f), new Vector3(2.0f, 1.6f, 2.0f), (i % 2 == 0) ? leafB : leafA);
        }

        // 5. 4 Bahçe Bankı
        Vector3[] benchPositions = {
            new Vector3(-16f, 0.35f, -30f),
            new Vector3(-8f, 0.35f, -32f),
            new Vector3(-16f, 0.35f, -35f),
            new Vector3(-4f, 0.35f, -29f)
        };
        Color benchWood = new Color(0.62f, 0.42f, 0.24f);
        Color benchIron = new Color(0.22f, 0.25f, 0.30f);
        for (int i = 0; i < benchPositions.Length; i++)
        {
            Vector3 bp = benchPositions[i];
            MakeDecor(PrimitiveType.Cube, $"BahceBankOturma_{i}", root, bp, new Vector3(2.6f, 0.18f, 0.72f), benchWood);
            MakeDecor(PrimitiveType.Cube, $"BahceBankSirt_{i}", root, bp + new Vector3(0f, 0.42f, -0.32f), new Vector3(2.6f, 0.46f, 0.12f), benchWood);
            MakeDecor(PrimitiveType.Cube, $"BahceBankAyakL_{i}", root, bp + new Vector3(-1.0f, -0.18f, 0f), new Vector3(0.16f, 0.34f, 0.65f), benchIron);
            MakeDecor(PrimitiveType.Cube, $"BahceBankAyakR_{i}", root, bp + new Vector3(1.0f, -0.18f, 0f), new Vector3(0.16f, 0.34f, 0.65f), benchIron);
        }
    }

    void BuildHoop(Transform root, Vector3 basePos, float dirX)
    {
        Color poleCol = new Color(0.25f, 0.29f, 0.35f);
        MakeDecor(PrimitiveType.Cylinder, "PotaDirek", root, basePos + new Vector3(0f, 2.0f, 0f), new Vector3(0.22f, 2.0f, 0.22f), poleCol);
        MakeDecor(PrimitiveType.Cube, "PotaPanya", root, basePos + new Vector3(dirX * 0.45f, 3.65f, 0f), new Vector3(0.14f, 1.15f, 1.75f), Color.white);
        MakeDecor(PrimitiveType.Cube, "PotaCember", root, basePos + new Vector3(dirX * 0.85f, 3.25f, 0f), new Vector3(0.65f, 0.10f, 0.65f), new Color(0.92f, 0.36f, 0.16f));
    }
}
