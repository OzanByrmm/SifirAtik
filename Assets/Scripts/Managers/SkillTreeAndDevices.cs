using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// ============================================================================
// 1. YÜZEN GERİ BİLDİRİM YAZILARI ("+TL / +P")
// ============================================================================
public class FloatingTextManager : MonoBehaviour
{
    private class FloatingEntry
    {
        public Vector3 worldPos;
        public string text;
        public Color bgColor;
        public float lifetime;
        public float maxLifetime;
    }

    private static readonly List<FloatingEntry> entries = new List<FloatingEntry>();

    public static void Spawn(Vector3 worldPos, string text, Color bgColor, float duration = 1.6f)
    {
        if (entries.Count > 35) entries.RemoveAt(0);
        entries.Add(new FloatingEntry
        {
            worldPos = worldPos + Vector3.up * 1.6f,
            text = text,
            bgColor = bgColor,
            lifetime = 0f,
            maxLifetime = duration
        });
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            entries[i].lifetime += dt;
            entries[i].worldPos += Vector3.up * (dt * 1.15f);
            if (entries[i].lifetime >= entries[i].maxLifetime)
            {
                entries.RemoveAt(i);
            }
        }
    }

    void OnGUI()
    {
        if (Camera.main == null || entries.Count == 0) return;
        if (SchoolSkillTree.IsTreeWindowOpen) return;

        int activeFloor = (SchoolFloorFocus.Instance != null) ? SchoolFloorFocus.Instance.CurrentFloorIndex : 4;
        float maxVisY = (activeFloor == 4) ? 999f : (activeFloor * 5.5f + 4.5f);

        BinPlacementManager.EnsureCleanStyles();

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.worldPos.y > maxVisY + 1.5f) continue;

            Vector3 sp = Camera.main.WorldToScreenPoint(e.worldPos);
            if (sp.z <= 0f) continue;

            float alpha = 1f - Mathf.Clamp01((e.lifetime - e.maxLifetime * 0.55f) / (e.maxLifetime * 0.45f));
            float guiY = Screen.height - sp.y;
            float w = Mathf.Max(78f, e.text.Length * 7.5f + 18f);
            Rect r = new Rect(sp.x - w * 0.5f, guiY - 11f, w, 22f);

            Color c = e.bgColor;
            c.a = 0.94f * alpha;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            BinPlacementManager.DrawCleanPanel(r, c);
            GUI.Label(r, e.text, BinPlacementManager.GetCenterLabelStyle());
            GUI.color = Color.white;
        }
    }
}

// ============================================================================
// 2. DOĞRUSU-YANLIŞI OLMAYAN 3 FARKLI YÖNETİM YOLU (AR-GE SÜRELİ DOKTRİN AĞACI)
// ============================================================================
public enum SkillId
{
    // YOL 0: ENDÜSTRİYEL ÜRETİM & LOJİSTİK DOKTRİNİ ("Yüksek Hacim = Yüksek Ticari Gelir")
    ErgonomicGear = 0,       // Kademe 1: Hademe hızı +%45, kutu kapasitesi +2
    MultiCarryBag = 1,       // Kademe 2 (En az 1 Atölye Kurulmuş Olmalı): 3'lü toplama çantası + %25 yürüme hızı
    IndustrialContract = 2,  // Kademe 3 (Herhangi Bir Atölye Sv.2): Eko-Otomat inşası açılır + Atölye/Depo satış gelirleri +%60!
    FactoryMassLine = 3,     // Kademe 4 (Herhangi Bir Atölye Sv.3): 6'lı konteyner arabası + 0.5sn kutu boşaltma + Tüm Atölyeler 1.7x hızlı seri üretim!

    // YOL 1: OTONOM TEKNOLOJİ & ROBOTİK DOKTRİNİ ("İnsansız Kampüs = Sıfır Personel Maaşı")
    SmartSensorGrid = 4,     // Kademe 1 (Robot Atölyesi Kurulmuş Olmalı): Tüm kutular otomatik Akıllı Sensörlü + Saha teftiş radarı
    PneumaticOpticSort = 5,  // Kademe 2 (Robot Atölyesi Sv.2): Kat Atık Şutlarını kurar + Optik göz ile atölye arıza riskini %70 düşürür
    CleanBotUnlock = 6,      // Kademe 3 (Robot Atölyesi Sv.2 + Yüksek Ar-Ge): İnsansız FRC 7444 Robot üretimi açılır! Hademeleri çıkarıp maaşı sıfırlayabilirsin
    SwarmAutomation = 7,     // Kademe 4 (Robot Atölyesi Sv.3): Robotlar dolu kutuları da otomatik vakumlar, Robot hızı 2x, %0 arıza (Tam İnsansız Okul!)

    // YOL 2: EKO-KÜLTÜR & KAYNAĞINDA AZALTMA DOKTRİNİ ("Sıfır Giderli Bilinçli Öğrenci Topluluğu")
    WaterDispenserUnlock = 8,// Kademe 1: Su Sebili inşası açılır (Kattaki plastik -%45) + Kutu maliyetleri -%30
    GreenCurriculum = 9,     // Kademe 2: Kulüp öğrencilerinin ders cezası kalkar + Çevre Kulübü akran eğitimi 2.5x güçlenir + Bilinç +%12
    PeerStewardship = 10,    // Kademe 3 (Çevre Bilinci >= %65): %0 kontaminasyon + Normal öğrenciler bile yerde gördüğü çöpü alıp kutuya atar!
    ZeroWasteFlag = 11       // Kademe 4 (Çevre Bilinci >= %80): Kaynağında toplam atık yarıya iner + Günlük +180 TL Bakanlık Eko-Okul Hibesi!
}

public class SkillNodeDef
{
    public SkillId id;
    public int branch; // 0: Sanayi & Lojistik, 1: Robotik & Otonom, 2: Eko-Kültür
    public int tier;   // 0, 1, 2, 3
    public string title;
    public string description;
    public string requirementHint;
    public int costTL;
    public int costGP;
    public float researchSeconds;
    public SkillId? prerequisite;
    public bool unlocked;
}

public class SchoolSkillTree : MonoBehaviour
{
    public static SchoolSkillTree Instance { get; private set; }
    public static bool IsTreeWindowOpen = false;

    private readonly Dictionary<SkillId, SkillNodeDef> nodes = new Dictionary<SkillId, SkillNodeDef>();
    private readonly List<SkillNodeDef> orderedNodes = new List<SkillNodeDef>();
    private SkillId selectedNodeId = SkillId.ErgonomicGear;

    // Aktif Ar-Ge Araştırması (Yetenekler anında değil, araştırma süresiyle açılır!)
    [System.NonSerialized] public SkillNodeDef activeResearch = null;
    public float activeResearchProgress = 0f;

    private Texture2D lineTex;

    void Awake()
    {
        Instance = this;
        lineTex = new Texture2D(1, 1);
        lineTex.SetPixel(0, 0, Color.white);
        lineTex.Apply();
        BuildTreeDefinitions();
    }

    void BuildTreeDefinitions()
    {
        nodes.Clear();
        orderedNodes.Clear();

        // YOL 0: SANAYİ & LOJİSTİK EKOLÜ (Atığı para basan fabrikaya çevirir)
        AddNode(SkillId.ErgonomicGear, 0, 0, "Saha Lojistik Ekipmanı",
            "Birimlerin toplama/boşaltma hızı +%45 artar, tüm kutu kapasiteleri +2 büyür.",
            "Başlangıç Araştırması", 65, 15, 12f, null);

        AddNode(SkillId.MultiCarryBag, 0, 1, "Çoklu Toplama Arabası",
            "Hademeler tek seferde 3 atık birden toplar ve +%25 daha hızlı yürür.",
            "Şart: En az 1 Atölye kurulmuş olmalı", 125, 45, 20f, SkillId.ErgonomicGear);

        AddNode(SkillId.IndustrialContract, 0, 2, "Eko-Otomat & Sanayi İhalesi",
            "İnşa menüsüne para basan Eko-Otomat ekler; tüm Atölye ve Depo satış gelirlerini +%60 artırır!",
            "Şart: Herhangi bir Atölye Seviye 2 olmalı", 210, 95, 30f, SkillId.MultiCarryBag);

        AddNode(SkillId.FactoryMassLine, 0, 3, "Büyük Geri Dönüşüm Fabrikası",
            "6'lı konteyner taşıma, 0.5sn kutu boşaltma ve tüm atölyelerde 1.7x seri üretim hızı!",
            "Şart: Herhangi bir Atölye Seviye 3 olmalı", 310, 160, 40f, SkillId.IndustrialContract);

        // YOL 1: OTONOM TEKNOLOJİ & ROBOTİK EKOLÜ (Yüksek yatırım, sıfır personel maaşı, insansız okul!)
        AddNode(SkillId.SmartSensorGrid, 1, 0, "IoT Sensör & Veri Ağı",
            "Tüm mevcut ve yeni kutular Akıllı Sensörlü olur; birimler yürürken 10m çevreyi tarar.",
            "Şart: Robot & Sensör Atölyesi kurulmuş olmalı", 95, 30, 15f, null);

        AddNode(SkillId.PneumaticOpticSort, 1, 1, "Pnömatik Şut & Optik Göz",
            "Üst katlara otomatik Kat Atık Şutu kurar ve atölye kirli atık arıza ihtimalini %70 azaltır.",
            "Şart: Robot & Sensör Atölyesi Seviye 2 olmalı", 175, 70, 25f, SkillId.SmartSensorGrid);

        AddNode(SkillId.CleanBotUnlock, 1, 2, "FRC 7444 İnsansız Botlar",
            "İnsansız 7444-Bot üretimini açar (+1 prototip indirir). Hademeleri çıkarıp maaş kaybını sıfırlayabilirsin!",
            "Şart: Robot Atölyesi Sv.2 + Pnömatik Şut tamamlanmış olmalı", 250, 120, 36f, SkillId.PneumaticOpticSort);

        AddNode(SkillId.SwarmAutomation, 1, 3, "Tam İnsansız Sürü Kampüsü",
            "Robotlar dolu kutuları da otomatik vakumlayıp depoya aktarır! Robot hızı 2x, %0 makine arızası.",
            "Şart: Robot & Sensör Atölyesi Seviye 3 olmalı", 350, 190, 45f, SkillId.CleanBotUnlock);

        // YOL 2: EKO-KÜLTÜR & ÖĞRENCİ HAREKETİ EKOLÜ (Atığı kaynağında kurutur, gönüllü öğrenci gücü!)
        AddNode(SkillId.WaterDispenserUnlock, 2, 0, "Su Sebili & Tasarruf Kültürü",
            "İnşa menüsüne Su Sebili ekler (kattaki plastik -%45 azalır) ve kutu maliyetini %30 ucuzlatır.",
            "Başlangıç Araştırması", 70, 20, 12f, null);

        AddNode(SkillId.GreenCurriculum, 2, 1, "Yeşil Müfredat Reformu",
            "Kulüp öğrencileri derste çalışırken Akademik Başarı düşmez; akran eğitimi 2.5x hızlanır (+%12 Bilinç).",
            "Şart: En az 1 Çevre Kulübü öğrencisi olmalı", 130, 50, 20f, SkillId.WaterDispenserUnlock);

        AddNode(SkillId.PeerStewardship, 2, 2, "Öz-Yönetimli Öğrenciler",
            "%0 yanlış kutu (kontaminasyon)! Normal öğrenciler bile teneffüste yerde gördüğü çöpü kutuya atar!",
            "Şart: Okul Çevre Bilinci en az %65 olmalı", 200, 95, 30f, SkillId.GreenCurriculum);

        AddNode(SkillId.ZeroWasteFlag, 2, 3, "Ulusal Yeşil Bayrak Okulu",
            "Okuldaki toplam atık üretimi kaynağında yarıya iner ve her gün sonu +180 TL Bakanlık Hibesi yatar!",
            "Şart: Çevre Bilinci %80 ve Akademik Başarı %75+", 290, 155, 40f, SkillId.PeerStewardship);
    }

    void AddNode(SkillId id, int branch, int tier, string title, string desc, string reqHint, int tl, int gp, float sec, SkillId? prereq)
    {
        var n = new SkillNodeDef
        {
            id = id,
            branch = branch,
            tier = tier,
            title = title,
            description = desc,
            requirementHint = reqHint,
            costTL = tl,
            costGP = gp,
            researchSeconds = sec,
            prerequisite = prereq,
            unlocked = false
        };
        nodes[id] = n;
        orderedNodes.Add(n);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.K))
        {
            ToggleWindow();
        }
        if (IsTreeWindowOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            IsTreeWindowOpen = false;
        }

        // Gerçek Zamanlı Ar-Ge Araştırma İlerlemesi (Teknik ve Çevre Kulübü öğrencileri araştırmayı hızlandırır!)
        if (activeResearch != null)
        {
            float clubBonus = 1.0f;
            if (SchoolCoreSystems.Instance != null)
            {
                int techCount = SchoolCoreSystems.Instance.CountUnitsByRole(UnitRole.TechClubStudent);
                int ecoCount = SchoolCoreSystems.Instance.CountUnitsByRole(UnitRole.EcoClubStudent);
                clubBonus += (techCount * 0.22f) + (ecoCount * 0.12f);
            }

            activeResearchProgress += Time.deltaTime * clubBonus;
            if (activeResearchProgress >= activeResearch.researchSeconds)
            {
                CompleteResearch(activeResearch);
            }
        }
    }

    public static void ToggleWindow()
    {
        IsTreeWindowOpen = !IsTreeWindowOpen;
        if (IsTreeWindowOpen)
        {
            BinPlacementManager.CloseAllBottomDrawers();
            if (BinPlacementManager.IsPlacing)
            {
                var bpm = FindAnyObjectByType<BinPlacementManager>();
                if (bpm != null) bpm.CancelPlacement();
            }
        }
    }

    public static bool IsUnlocked(SkillId id)
    {
        if (Instance == null) return false;
        return Instance.nodes.TryGetValue(id, out var n) && n.unlocked;
    }

    // Her doktrinin kendi saha/atölye/bilinç ön koşulunu kontrol eder!
    public bool AreWorldRequirementsMet(SkillNodeDef n, out string failReason)
    {
        failReason = "";
        if (n == null) return false;

        SchoolCoreSystems core = SchoolCoreSystems.Instance;
        SchoolRTSManager rts = SchoolRTSManager.Instance;

        switch (n.id)
        {
            case SkillId.MultiCarryBag:
                if (WorkshopStation.GetMaxAnyWorkshopLevel() < 1)
                {
                    failReason = "Önce en az 1 Atölye kurmalısın";
                    return false;
                }
                break;

            case SkillId.IndustrialContract:
                if (WorkshopStation.GetMaxAnyWorkshopLevel() < 2)
                {
                    failReason = "Herhangi bir Atölyeyi Sv.2 yapmalısın";
                    return false;
                }
                break;

            case SkillId.FactoryMassLine:
                if (WorkshopStation.GetMaxAnyWorkshopLevel() < 3)
                {
                    failReason = "Herhangi bir Atölyeyi Sv.3 yapmalısın";
                    return false;
                }
                break;

            case SkillId.SmartSensorGrid:
                if (core == null || core.roboticsLab == null || !core.roboticsLab.isUnlocked)
                {
                    failReason = "Önce Robot & Sensör Atölyesini kurmalısın";
                    return false;
                }
                break;

            case SkillId.PneumaticOpticSort:
            case SkillId.CleanBotUnlock:
                if (core == null || core.roboticsLab == null || core.roboticsLab.stationLevel < 2)
                {
                    failReason = "Robot Atölyesini Seviye 2 yapmalısın";
                    return false;
                }
                break;

            case SkillId.SwarmAutomation:
                if (core == null || core.roboticsLab == null || core.roboticsLab.stationLevel < 3)
                {
                    failReason = "Robot Atölyesini Seviye 3 yapmalısın";
                    return false;
                }
                break;

            case SkillId.GreenCurriculum:
                if (core == null || core.CountUnitsByRole(UnitRole.EcoClubStudent) < 1)
                {
                    failReason = "En az 1 Çevre Kulübü öğrencisi gerekli";
                    return false;
                }
                break;

            case SkillId.PeerStewardship:
                if (rts == null || rts.studentEcoAwareness < 65f)
                {
                    failReason = "Çevre Bilinci en az %65 olmalı";
                    return false;
                }
                break;

            case SkillId.ZeroWasteFlag:
                if (rts == null || rts.studentEcoAwareness < 80f || core == null || core.academicSuccess < 75f)
                {
                    failReason = "Bilinç %80+ ve Akademik %75+ olmalı";
                    return false;
                }
                break;
        }

        return true;
    }

    public bool CanStartResearch(SkillNodeDef n, out string blockReason)
    {
        blockReason = "";
        if (n == null || n.unlocked) return false;
        if (activeResearch != null)
        {
            blockReason = "Başka bir Ar-Ge sürüyor";
            return false;
        }
        if (n.prerequisite.HasValue && !IsUnlocked(n.prerequisite.Value))
        {
            blockReason = "Önce üst kademeyi araştır";
            return false;
        }
        if (!AreWorldRequirementsMet(n, out string worldFail))
        {
            blockReason = worldFail;
            return false;
        }
        if (RecyclingBin.SchoolBudget < n.costTL || RecyclingBin.TotalRecyclingScore < n.costGP)
        {
            blockReason = "TL veya Puan Yetersiz";
            return false;
        }
        return true;
    }

    public void TryStartResearch(SkillNodeDef n)
    {
        if (!CanStartResearch(n, out _)) return;

        RecyclingBin.SchoolBudget -= n.costTL;
        RecyclingBin.TotalRecyclingScore -= n.costGP;

        activeResearch = n;
        activeResearchProgress = 0f;

        if (SchoolCoreSystems.Instance != null)
        {
            SchoolCoreSystems.Instance.ShowBanner($"AR-GE BAŞLADI: {n.title} ({n.researchSeconds:F0} sn)");
        }
    }

    void CompleteResearch(SkillNodeDef n)
    {
        n.unlocked = true;
        activeResearch = null;
        activeResearchProgress = 0f;
        ApplyImmediateSkillEffects(n.id);
    }

    void ApplyImmediateSkillEffects(SkillId id)
    {
        switch (id)
        {
            case SkillId.SmartSensorGrid:
                foreach (RecyclingBin b in RecyclingBin.AllBins)
                {
                    if (b != null && !b.isGeneralDumpster)
                        b.InstallSmartSensor();
                }
                break;

            case SkillId.PneumaticOpticSort:
                if (SchoolCoreSystems.Instance != null && !SchoolCoreSystems.Instance.wasteChuteInstalled)
                {
                    SchoolCoreSystems.Instance.ForceInstallFreeWasteChutes();
                }
                break;

            case SkillId.CleanBotUnlock:
                SpawnCleanBotOnFloor(0);
                break;

            case SkillId.GreenCurriculum:
                if (SchoolRTSManager.Instance != null)
                    SchoolRTSManager.Instance.studentEcoAwareness = Mathf.Clamp(SchoolRTSManager.Instance.studentEcoAwareness + 12f, 0f, 100f);
                break;

            case SkillId.ZeroWasteFlag:
                if (SchoolCoreSystems.Instance != null)
                    SchoolCoreSystems.Instance.ModifyMorale(15f);
                break;
        }

        if (SchoolCoreSystems.Instance != null)
        {
            SchoolCoreSystems.Instance.ShowBanner($"AR-GE TAMAMLANDI: {nodes[id].title}!");
        }
    }

    public string GetActiveResearchShortStatus()
    {
        if (activeResearch == null) return "";
        int pct = Mathf.Clamp(Mathf.RoundToInt((activeResearchProgress / activeResearch.researchSeconds) * 100f), 0, 100);
        return $"Ar-Ge: {activeResearch.title} (%{pct})";
    }

    public static CleanBotAgent SpawnCleanBotOnFloor(int floorIdx)
    {
        float y = floorIdx * 5.5f + 0.35f;
        GameObject botObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        int count = CleanBotAgent.AllBots.Count + 1;
        botObj.name = $"FRC_7444_Bot_{count}";
        botObj.transform.position = new Vector3(Random.Range(-6f, 6f), y, -2f);
        botObj.transform.localScale = new Vector3(1.05f, 0.22f, 1.05f);

        Collider col = botObj.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Renderer r = botObj.GetComponent<Renderer>();
        if (r != null) r.material.color = new Color(0.15f, 0.82f, 0.88f);

        GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(dome.GetComponent<Collider>());
        dome.transform.SetParent(botObj.transform);
        dome.transform.localPosition = new Vector3(0f, 0.9f, 0.18f);
        dome.transform.localScale = new Vector3(0.45f, 1.2f, 0.45f);
        Renderer dr = dome.GetComponent<Renderer>();
        if (dr != null) dr.material.color = Color.white;

        NavMeshAgent agent = botObj.AddComponent<NavMeshAgent>();
        agent.speed = 9.5f;
        agent.acceleration = 28f;
        agent.angularSpeed = 540f;
        agent.radius = 0.35f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;

        CleanBotAgent bot = botObj.AddComponent<CleanBotAgent>();
        bot.AssignToFloor(floorIdx);
        return bot;
    }

    void OnGUI()
    {
        if (!IsTreeWindowOpen) return;

        BinPlacementManager.EnsureCleanStyles();

        float winW = 810f;
        float winH = 500f;
        float winX = (Screen.width - winW) * 0.5f;
        float winY = (Screen.height - winH) * 0.5f - 12f;

        GUI.color = new Color(0.08f, 0.10f, 0.14f, 0.38f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), lineTex);
        GUI.color = Color.white;

        BinPlacementManager.DrawCleanPanel(new Rect(winX, winY, winW, winH), BinPlacementManager.CloudWhite);

        GUI.Label(new Rect(winX + 20f, winY + 12f, 450f, 24f),
            "OKUL YÖNETİM YÖNLERİ & AR-GE AĞACI (Her Yolun Oynanışı Farklıdır)", BinPlacementManager.GetBoldLabelStyle());

        string resInfo = $"Bütçe: {RecyclingBin.SchoolBudget} TL   •   Ar-Ge / Sıfır Atık Puanı: {RecyclingBin.TotalRecyclingScore} P";
        GUI.Label(new Rect(winX + 465f, winY + 12f, 295f, 24f), resInfo, BinPlacementManager.GetBoldLabelStyle());

        if (BinPlacementManager.DrawCleanButton(new Rect(winX + winW - 40f, winY + 10f, 28f, 26f), "✕", BinPlacementManager.SoftButtonBg))
        {
            IsTreeWindowOpen = false;
        }

        string[] branchTitles = {
            "YOL 1: SANAYİ & LOJİSTİK\n(Atıktan Yüksek Ticari Gelir)",
            "YOL 2: ROBOTİK & OTONOM\n(İnsansız Okul • Sıfır Maaş)",
            "YOL 3: EKO-KÜLTÜR & BİLİNÇ\n(Kaynağında Azaltma & Hibe)"
        };
        Color[] branchHeaderCols = {
            new Color(0.97f, 0.92f, 0.82f),
            new Color(0.84f, 0.94f, 0.98f),
            new Color(0.85f, 0.96f, 0.88f)
        };

        float colStartX = winX + 28f;
        float colWidth = 236f;
        float colGap = 23f;
        float treeTopY = winY + 46f;

        for (int b = 0; b < 3; b++)
        {
            float cx = colStartX + b * (colWidth + colGap);
            Rect hr = new Rect(cx, treeTopY, colWidth, 38f);
            BinPlacementManager.DrawCleanPanel(hr, branchHeaderCols[b]);
            GUI.Label(hr, branchTitles[b], BinPlacementManager.GetCenterLabelStyle());
        }

        float nodeStartY = treeTopY + 52f;
        float nodeH = 52f;
        float nodeGapY = 18f;

        // Dikey bağlantı çizgileri
        for (int b = 0; b < 3; b++)
        {
            float centerX = colStartX + b * (colWidth + colGap) + colWidth * 0.5f;
            for (int t = 0; t < 3; t++)
            {
                float y1 = nodeStartY + t * (nodeH + nodeGapY) + nodeH;
                float y2 = y1 + nodeGapY;
                SkillNodeDef childNode = GetNodeAt(b, t + 1);
                bool activeLine = childNode != null && (childNode.unlocked || (childNode.prerequisite.HasValue && IsUnlocked(childNode.prerequisite.Value)));

                GUI.color = activeLine ? new Color(0.28f, 0.72f, 0.45f, 1f) : new Color(0.78f, 0.81f, 0.86f, 1f);
                GUI.DrawTexture(new Rect(centerX - 2f, y1, 4f, y2 - y1), lineTex);
                GUI.color = Color.white;
            }
        }

        // 12 Araştırma Düğümü
        foreach (var node in orderedNodes)
        {
            float nx = colStartX + node.branch * (colWidth + colGap);
            float ny = nodeStartY + node.tier * (nodeH + nodeGapY);
            Rect nr = new Rect(nx, ny, colWidth, nodeH);

            bool isResearchingThis = (activeResearch == node);
            bool canStart = CanStartResearch(node, out string blockMsg);
            bool isSelected = (selectedNodeId == node.id);

            Color bg;
            string subTag;
            if (node.unlocked)
            {
                bg = new Color(0.75f, 0.93f, 0.80f);
                subTag = "✓ TAMAMLANDI";
            }
            else if (isResearchingThis)
            {
                int pct = Mathf.Clamp(Mathf.RoundToInt((activeResearchProgress / node.researchSeconds) * 100f), 0, 100);
                bg = new Color(0.99f, 0.90f, 0.68f);
                subTag = $"Araştırılıyor... %{pct}";
            }
            else if (canStart)
            {
                bg = new Color(0.84f, 0.92f, 0.99f);
                subTag = $"{node.costTL} TL • {node.costGP} P ({node.researchSeconds:F0}sn)";
            }
            else
            {
                bg = new Color(0.91f, 0.92f, 0.94f);
                subTag = $"{node.costTL} TL • {node.costGP} P";
            }

            if (isSelected)
            {
                GUI.color = new Color(0.25f, 0.55f, 0.92f, 1f);
                GUI.DrawTexture(new Rect(nr.x - 2f, nr.y - 2f, nr.width + 4f, nr.height + 4f), lineTex);
                GUI.color = Color.white;
            }

            if (BinPlacementManager.DrawCleanButton(nr, $"{node.title}\n{subTag}", bg))
            {
                if (selectedNodeId == node.id && canStart)
                {
                    TryStartResearch(node);
                }
                else
                {
                    selectedNodeId = node.id;
                }
            }
        }

        // Alt Detay, Ön Koşul ve Araştırma Başlatma Paneli
        if (nodes.TryGetValue(selectedNodeId, out SkillNodeDef sel))
        {
            Rect detailRect = new Rect(winX + 24f, winY + winH - 96f, winW - 48f, 82f);
            BinPlacementManager.DrawCleanPanel(detailRect, new Color(0.94f, 0.96f, 0.98f, 1f));

            GUI.Label(new Rect(detailRect.x + 14f, detailRect.y + 6f, detailRect.width - 220f, 22f),
                $"{sel.title}  |  {sel.costTL} TL + {sel.costGP} P  |  Ar-Ge Süresi: {sel.researchSeconds:F0} sn", BinPlacementManager.GetBoldLabelStyle());

            GUI.Label(new Rect(detailRect.x + 14f, detailRect.y + 28f, detailRect.width - 220f, 24f),
                sel.description, BinPlacementManager.GetBoldLabelStyle());

            GUI.Label(new Rect(detailRect.x + 14f, detailRect.y + 54f, detailRect.width - 220f, 20f),
                $"Gereksinim: {sel.requirementHint}  (Kulüp öğrencileri Ar-Ge hızını artırır)", BinPlacementManager.GetSmallCenterStyle());

            Rect actionRect = new Rect(detailRect.x + detailRect.width - 196f, detailRect.y + 22f, 182f, 38f);
            if (sel.unlocked)
            {
                BinPlacementManager.DrawCleanButton(actionRect, "✓ Aktif Doktrin", new Color(0.75f, 0.93f, 0.80f));
            }
            else if (activeResearch == sel)
            {
                int pct = Mathf.Clamp(Mathf.RoundToInt((activeResearchProgress / sel.researchSeconds) * 100f), 0, 100);
                BinPlacementManager.DrawCleanButton(actionRect, $"Ar-Ge Sürüyor (%{pct})", new Color(0.99f, 0.90f, 0.68f));
            }
            else if (CanStartResearch(sel, out string reason))
            {
                if (BinPlacementManager.DrawCleanButton(actionRect, "AR-GE BAŞLAT!", new Color(0.65f, 0.90f, 0.72f)))
                {
                    TryStartResearch(sel);
                }
            }
            else
            {
                BinPlacementManager.DrawCleanButton(actionRect, reason, new Color(0.88f, 0.89f, 0.91f));
            }
        }
    }

    SkillNodeDef GetNodeAt(int branch, int tier)
    {
        foreach (var n in orderedNodes)
        {
            if (n.branch == branch && n.tier == tier) return n;
        }
        return null;
    }
}

// ============================================================================
// 3. FRC 7444 OTONOM TEMİZLİK & LOJİSTİK ROBOTU (İleri Teknoloji Doktrini!)
// ============================================================================
public class CleanBotAgent : MonoBehaviour
{
    public static List<CleanBotAgent> AllBots = new List<CleanBotAgent>();
    public int assignedFloor = 0;

    private NavMeshAgent agent;
    private WasteItem targetWaste;
    private RecyclingBin targetFullBin;
    private float patrolTimer = 0f;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    void OnEnable()
    {
        if (!AllBots.Contains(this)) AllBots.Add(this);
    }

    void OnDisable()
    {
        AllBots.Remove(this);
    }

    public void AssignToFloor(int floorIdx)
    {
        assignedFloor = Mathf.Clamp(floorIdx, 0, 3);
        targetWaste = null;
        targetFullBin = null;
        float y = assignedFloor * 5.5f + 0.35f;
        Vector3 warpPos = new Vector3(Random.Range(-8f, 8f), y, -3f);
        if (agent != null && agent.isOnNavMesh)
            agent.Warp(warpPos);
        else
            transform.position = warpPos;
    }

    public void CycleNextFloor()
    {
        AssignToFloor((assignedFloor + 1) % 4);
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh) return;

        bool isSwarmMax = SchoolSkillTree.IsUnlocked(SkillId.SwarmAutomation);
        agent.speed = isSwarmMax ? 17f : 9.5f;

        // Kademe 4 'Tam İnsansız Sürü Kampüsü' açıksa Robotlar dolu kutuları da otomatik vakumlayıp depoya boşaltır!
        if (isSwarmMax && targetFullBin != null)
        {
            if (targetFullBin.currentCount <= 0)
            {
                targetFullBin = null;
                return;
            }

            if (Vector3.Distance(transform.position, targetFullBin.transform.position) <= 2.0f)
            {
                if (targetFullBin.ExtractWasteSack(out WasteType st, out int amt, out bool contam))
                {
                    if (WasteStorageDepot.Instance != null)
                        WasteStorageDepot.Instance.DeliverSack(st, amt, false); // Optik sensörle temiz aktarır!
                    FloatingTextManager.Spawn(targetFullBin.transform.position, $"+{amt} Kg (Sürü Bot)", new Color(0.78f, 0.96f, 0.98f), 1.2f);
                }
                targetFullBin = null;
            }
            return;
        }

        if (targetWaste != null)
        {
            if (targetWaste.isPickedUp)
            {
                targetWaste = null;
                return;
            }

            float dist = Vector3.Distance(transform.position, targetWaste.transform.position);
            if (dist <= 1.6f)
            {
                VacuumWasteInstantly(targetWaste);
                targetWaste = null;
            }
            return;
        }

        if (isSwarmMax)
        {
            targetFullBin = FindFullBinOnAssignedFloor();
            if (targetFullBin != null)
            {
                agent.SetDestination(targetFullBin.transform.position);
                return;
            }
        }

        targetWaste = FindNearestWasteOnAssignedFloor();
        if (targetWaste != null)
        {
            targetWaste.isBeingCollected = true;
            agent.SetDestination(targetWaste.transform.position);
        }
        else
        {
            patrolTimer -= Time.deltaTime;
            if (patrolTimer <= 0f)
            {
                patrolTimer = Random.Range(3f, 6f);
                float y = assignedFloor * 5.5f + 0.35f;
                Vector3 patrolPos = new Vector3(Random.Range(-18f, 16f), y, Random.Range(-8f, 8f));
                agent.SetDestination(patrolPos);
            }
        }
    }

    RecyclingBin FindFullBinOnAssignedFloor()
    {
        float floorY = assignedFloor * 5.5f;
        foreach (RecyclingBin b in RecyclingBin.AllBins)
        {
            if (b == null || b.isGeneralDumpster) continue;
            if (Mathf.Abs(b.transform.position.y - floorY) > 2.6f) continue;
            if (b.ActualPercentage >= 80f) return b;
        }
        return null;
    }

    WasteItem FindNearestWasteOnAssignedFloor()
    {
        float floorY = assignedFloor * 5.5f;
        WasteItem best = null;
        float minDist = Mathf.Infinity;

        foreach (WasteItem w in FindObjectsByType<WasteItem>())
        {
            if (w == null || w.isPickedUp || w.isBeingCollected) continue;
            if (Mathf.Abs(w.transform.position.y - floorY) > 2.6f) continue;

            float d = Vector3.Distance(transform.position, w.transform.position);
            if (d < minDist)
            {
                minDist = d;
                best = w;
            }
        }
        return best;
    }

    void VacuumWasteInstantly(WasteItem w)
    {
        if (w == null) return;
        WasteType t = w.wasteType;
        Vector3 fxPos = w.transform.position;

        if (WasteStorageDepot.Instance != null)
        {
            WasteStorageDepot.Instance.DeliverSack(t, 1, false);
        }
        else
        {
            RecyclingBin.TotalRecyclingScore += 8;
        }

        FloatingTextManager.Spawn(fxPos, $"+1 {WasteItem.GetTurkishName(t)} (Bot)", new Color(0.78f, 0.96f, 0.98f), 1.2f);
        Destroy(w.gameObject);
    }
}

// ============================================================================
// 4. KURULABİLİR OKUL CİHAZLARI: SU SEBİLİ & EKO-OTOMAT
// ============================================================================
public class WaterDispenserDevice : MonoBehaviour
{
    public static List<WaterDispenserDevice> AllDispensers = new List<WaterDispenserDevice>();

    void OnEnable()
    {
        if (!AllDispensers.Contains(this)) AllDispensers.Add(this);
    }

    void OnDisable()
    {
        AllDispensers.Remove(this);
    }

    public static bool HasDispenserOnFloor(float yPos)
    {
        foreach (var d in AllDispensers)
        {
            if (d != null && Mathf.Abs(d.transform.position.y - yPos) <= 2.8f)
                return true;
        }
        return false;
    }

    void OnGUI()
    {
        if (Camera.main == null || SchoolSkillTree.IsTreeWindowOpen) return;
        Renderer r = GetComponentInChildren<Renderer>();
        if (r != null && !r.enabled) return;

        Vector3 sp = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.8f);
        if (sp.z > 0f)
        {
            float guiY = Screen.height - sp.y;
            Rect rect = new Rect(sp.x - 58f, guiY - 10f, 116f, 20f);
            BinPlacementManager.DrawCleanPanel(rect, new Color(0.84f, 0.95f, 1f));
            GUI.Label(rect, "Su Sebili (-%45 Plst)", BinPlacementManager.GetSmallCenterStyle());
        }
    }
}

public class SmartEcoVendingDevice : MonoBehaviour
{
    public static List<SmartEcoVendingDevice> AllVendings = new List<SmartEcoVendingDevice>();

    void OnEnable()
    {
        if (!AllVendings.Contains(this)) AllVendings.Add(this);
    }

    void OnDisable()
    {
        AllVendings.Remove(this);
    }

    public static SmartEcoVendingDevice FindNearbyOnFloor(Vector3 studentPos, float radius)
    {
        SmartEcoVendingDevice best = null;
        float minDist = radius;
        foreach (var v in AllVendings)
        {
            if (v == null) continue;
            if (Mathf.Abs(v.transform.position.y - studentPos.y) > 2.6f) continue;

            float d = Vector3.Distance(studentPos, v.transform.position);
            if (d <= minDist)
            {
                minDist = d;
                best = v;
            }
        }
        return best;
    }

    public void DepositBottleForInstantReward(WasteType bottleType)
    {
        int money = SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract) ? 18 : 12;
        RecyclingBin.SchoolBudget += money;
        RecyclingBin.TotalRecyclingScore += 8;

        if (WasteStorageDepot.Instance != null)
        {
            WasteStorageDepot.Instance.cleanStockKg[(int)bottleType] += 1;
        }

        FloatingTextManager.Spawn(transform.position, $"+{money} TL • +8 P", new Color(0.76f, 0.96f, 0.80f), 1.5f);
    }

    void OnGUI()
    {
        if (Camera.main == null || SchoolSkillTree.IsTreeWindowOpen) return;
        Renderer r = GetComponentInChildren<Renderer>();
        if (r != null && !r.enabled) return;

        Vector3 sp = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2.0f);
        if (sp.z > 0f)
        {
            float guiY = Screen.height - sp.y;
            Rect rect = new Rect(sp.x - 58f, guiY - 10f, 116f, 20f);
            BinPlacementManager.DrawCleanPanel(rect, new Color(0.82f, 0.97f, 0.86f));
            GUI.Label(rect, "Eko-Otomat (+TL)", BinPlacementManager.GetSmallCenterStyle());
        }
    }
}
