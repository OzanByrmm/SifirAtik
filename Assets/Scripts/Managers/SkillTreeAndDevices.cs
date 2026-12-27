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

    public static void ClearAll()
    {
        entries.Clear();
    }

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
        if (GameStateManager.IsAnyFullscreenModalOpen) return;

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

    void OnDestroy()
    {
        if (lineTex != null)
        {
            Destroy(lineTex);
            lineTex = null;
        }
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
        // K tuşu ve Esc tuşu artık ProgressionTreeCanvasUI tarafından yönetilir.
        if (SchoolProgressionTree.Instance != null) return;

        // Gerçek Zamanlı Ar-Ge Araştırma İlerlemesi (Yedek)
        if (activeResearch != null)
        {
            float clubBonus = 1.0f;
            if (SchoolCoreSystems.Instance != null)
            {
                int techCount = SchoolCoreSystems.Instance.CountUnitsByRole(UnitRole.TechClubStudent);
                int ecoCount = SchoolCoreSystems.Instance.CountUnitsByRole(UnitRole.EcoClubStudent);
                clubBonus += (techCount * 0.22f) + (ecoCount * 0.12f);
            }
            if (SchoolTraitsAndStaff.Instance != null)
                clubBonus *= SchoolTraitsAndStaff.Instance.GetTeacherRdSpeedMultiplier();
            if (SchoolDataHub.Instance != null && SchoolDataHub.Instance.State.budgetProfile == BudgetAllocationProfile.RoboticsFocused)
                clubBonus *= 1.2f;

            activeResearchProgress += Time.deltaTime * clubBonus;
            if (activeResearchProgress >= activeResearch.researchSeconds)
            {
                CompleteResearch(activeResearch);
            }
        }
    }

    public static void ToggleWindow()
    {
        if (ProgressionTreeCanvasUI.Instance != null)
        {
            ProgressionTreeCanvasUI.Instance.ToggleWindow();
            return;
        }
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
        if (SchoolProgressionTree.Instance != null)
            return SchoolProgressionTree.Instance.IsLegacySkillUnlocked(id);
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

    [Header("Gerçekçi Robot Lojistiği")]
    public int maxHopperCapacity = 5;
    public float maxBattery = 100f;
    public float currentBattery = 100f;

    private const float FLOOR_STEP_Y = 5.5f;
    private readonly int[] hopperCounts = new int[4];
    public int HopperTotal => hopperCounts[0] + hopperCounts[1] + hopperCounts[2] + hopperCounts[3];

    private NavMeshAgent agent;
    private WasteItem targetWaste;
    private RecyclingBin targetFullBin;
    private WasteChute targetChute;
    private WasteStorageDepot targetDepot;
    private bool isDeliveringToUnload = false;
    private bool isRecharging = false;

    private bool isUsingStairPortal = false;
    private int stairTargetFloor = 0;
    private Vector3 finalBotDest;
    private float patrolTimer = 0f;

    public int CurrentFloor => Mathf.Clamp(Mathf.RoundToInt(transform.position.y / FLOOR_STEP_Y), 0, 3);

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
        isDeliveringToUnload = false;
        isRecharging = false;
        isUsingStairPortal = false;
        targetChute = null;
        targetDepot = null;

        float y = assignedFloor * FLOOR_STEP_Y + 0.35f;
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

    void SetBotDestination(Vector3 worldDest)
    {
        if (agent == null || !agent.isOnNavMesh) return;

        finalBotDest = worldDest;
        int curFloor = CurrentFloor;
        int dstFloor = Mathf.Clamp(Mathf.RoundToInt(worldDest.y / FLOOR_STEP_Y), 0, 3);

        if (curFloor != dstFloor)
        {
            isUsingStairPortal = true;
            stairTargetFloor = dstFloor;
            float portalX = (curFloor == 0 && transform.position.z < -16f) ? 8f : 18f;
            float portalZ = (curFloor == 0 && transform.position.z < -16f) ? -14f : -7.5f;
            agent.SetDestination(new Vector3(portalX, curFloor * FLOOR_STEP_Y + 0.35f, portalZ));
        }
        else
        {
            isUsingStairPortal = false;
            agent.SetDestination(worldDest);
        }
    }

    bool UpdateBotStairPortal()
    {
        if (!isUsingStairPortal || agent == null || !agent.isOnNavMesh) return false;

        int curFloor = CurrentFloor;
        float portalX = (curFloor == 0 && transform.position.z < -16f) ? 8f : 18f;
        float portalZ = (curFloor == 0 && transform.position.z < -16f) ? -14f : -7.5f;
        float planarDist = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(portalX, portalZ));

        if (planarDist <= 3.8f)
        {
            Vector3 exitPos = new Vector3(
                Mathf.Clamp(finalBotDest.x, -16f, 18f),
                stairTargetFloor * FLOOR_STEP_Y + 0.35f,
                -6.5f);
            agent.Warp(exitPos);
            isUsingStairPortal = false;
            agent.SetDestination(finalBotDest);
        }
        return true;
    }

    void BeginUnloadTrip()
    {
        isDeliveringToUnload = true;
        targetWaste = null;
        targetFullBin = null;

        WasteChute floorChute = WasteChute.FindChuteOnFloor(transform.position);
        if (floorChute != null)
        {
            targetChute = floorChute;
            targetDepot = null;
            SetBotDestination(floorChute.transform.position);
        }
        else if (WasteStorageDepot.Instance != null)
        {
            targetChute = null;
            targetDepot = WasteStorageDepot.Instance;
            SetBotDestination(targetDepot.transform.position);
        }
        else
        {
            FlushHopperToDepot(null);
            isDeliveringToUnload = false;
        }
    }

    void BeginRechargeTrip()
    {
        isRecharging = true;
        isDeliveringToUnload = false;
        targetWaste = null;
        targetFullBin = null;
        targetChute = null;
        targetDepot = WasteStorageDepot.Instance;

        if (targetDepot != null)
        {
            SetBotDestination(targetDepot.transform.position);
        }
        else
        {
            currentBattery = maxBattery;
            isRecharging = false;
        }
    }

    void FlushHopperToDepot(WasteChute viaChute)
    {
        int totalDelivered = HopperTotal;
        for (int i = 0; i < 4; i++)
        {
            int amt = hopperCounts[i];
            if (amt <= 0) continue;
            hopperCounts[i] = 0;

            if (viaChute != null)
                viaChute.DropSackIntoChute((WasteType)i, amt, false);
            else if (WasteStorageDepot.Instance != null)
                WasteStorageDepot.Instance.DeliverSack((WasteType)i, amt, false);
            else
                RecyclingBin.TotalRecyclingScore += amt * 5;
        }

        if (totalDelivered > 0)
        {
            FloatingTextManager.Spawn(transform.position, $"+{totalDelivered} Kg (Bot Teslim)", new Color(0.78f, 0.96f, 0.98f), 1.3f);
        }
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh) return;

        bool isSwarmMax = SchoolSkillTree.IsUnlocked(SkillId.SwarmAutomation);
        agent.speed = isSwarmMax ? 15f : 9.0f;

        if (UpdateBotStairPortal())
            return;

        // 1. Şarj İstasyonu (Depo) Süreci
        if (isRecharging)
        {
            if (targetDepot == null)
            {
                isRecharging = false;
                return;
            }

            if (Vector3.Distance(transform.position, targetDepot.transform.position) <= 2.8f)
            {
                agent.ResetPath();
                if (HopperTotal > 0)
                    FlushHopperToDepot(null);

                currentBattery = Mathf.Min(maxBattery, currentBattery + Time.deltaTime * 20f);
                if (currentBattery >= 98f)
                {
                    isRecharging = false;
                    targetDepot = null;
                    SetBotDestination(new Vector3(Random.Range(-8f, 8f), assignedFloor * FLOOR_STEP_Y + 0.35f, -3f));
                }
            }
            return;
        }

        // Aktif çalışma sırasında batarya tüketimi
        currentBattery = Mathf.Max(0f, currentBattery - Time.deltaTime * 2.0f);
        if (currentBattery <= 18f)
        {
            BeginRechargeTrip();
            return;
        }

        // 2. Hazne Boşaltma Yolculuğu (Şut veya Depo)
        if (isDeliveringToUnload)
        {
            if (targetChute != null)
            {
                if (Vector3.Distance(transform.position, targetChute.transform.position) <= 2.3f)
                {
                    FlushHopperToDepot(targetChute);
                    targetChute = null;
                    isDeliveringToUnload = false;
                }
            }
            else if (targetDepot != null)
            {
                if (Vector3.Distance(transform.position, targetDepot.transform.position) <= 2.8f)
                {
                    FlushHopperToDepot(null);
                    targetDepot = null;
                    isDeliveringToUnload = false;
                }
            }
            else
            {
                isDeliveringToUnload = false;
            }
            return;
        }

        // 3. Görev bitiminde kendi vardiya katına geri dön
        if (CurrentFloor != assignedFloor)
        {
            SetBotDestination(new Vector3(Random.Range(-8f, 8f), assignedFloor * FLOOR_STEP_Y + 0.35f, -3f));
            return;
        }

        // 4. Kademe 4 'Tam İnsansız Sürü Kampüsü': Bildirilmiş/sensörlü dolu kutuyu hazneye alıp depoya/şuta taşı!
        if (isSwarmMax && targetFullBin != null)
        {
            if (targetFullBin.currentCount <= 0)
            {
                targetFullBin = null;
                return;
            }

            if (Vector3.Distance(transform.position, targetFullBin.transform.position) <= 2.2f)
            {
                if (targetFullBin.ExtractWasteSack(out WasteType st, out int amt, out bool contam))
                {
                    hopperCounts[(int)st] += amt;
                    FloatingTextManager.Spawn(targetFullBin.transform.position, $"+{amt} Kg Yüklendi (Bot)", new Color(0.78f, 0.96f, 0.98f), 1.2f);
                    BeginUnloadTrip();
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
                VacuumWasteIntoHopper(targetWaste);
                targetWaste = null;
                if (HopperTotal >= maxHopperCapacity)
                {
                    BeginUnloadTrip();
                }
            }
            return;
        }

        if (isSwarmMax)
        {
            targetFullBin = FindFullBinOnAssignedFloor();
            if (targetFullBin != null)
            {
                SetBotDestination(targetFullBin.transform.position);
                return;
            }
        }

        targetWaste = FindNearestWasteOnAssignedFloor();
        if (targetWaste != null)
        {
            targetWaste.isBeingCollected = true;
            SetBotDestination(targetWaste.transform.position);
        }
        else
        {
            patrolTimer -= Time.deltaTime;
            if (patrolTimer <= 0f)
            {
                patrolTimer = Random.Range(3f, 6f);
                float y = assignedFloor * FLOOR_STEP_Y + 0.35f;
                Vector3 patrolPos = new Vector3(Random.Range(-18f, 16f), y, Random.Range(-8f, 8f));
                SetBotDestination(patrolPos);
            }
        }
    }

    RecyclingBin FindFullBinOnAssignedFloor()
    {
        float floorY = assignedFloor * FLOOR_STEP_Y;
        for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
        {
            RecyclingBin b = RecyclingBin.AllBins[i];
            if (b == null || b.isGeneralDumpster) continue;
            if (Mathf.Abs(b.transform.position.y - floorY) > 2.6f) continue;
            if (!b.isReportedFull && !(b.hasSmartSensor && b.ActualPercentage >= 80f)) continue;
            return b;
        }
        return null;
    }

    WasteItem FindNearestWasteOnAssignedFloor()
    {
        float floorY = assignedFloor * FLOOR_STEP_Y;
        WasteItem best = null;
        float minDist = Mathf.Infinity;

        for (int i = 0; i < WasteItem.AllItems.Count; i++)
        {
            WasteItem w = WasteItem.AllItems[i];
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

    void VacuumWasteIntoHopper(WasteItem w)
    {
        if (w == null) return;
        WasteType t = w.wasteType;
        Vector3 fxPos = w.transform.position;

        hopperCounts[(int)t]++;
        SchoolAudioAndJuice.Instance?.PlayWastePop();
        SchoolAudioAndJuice.Instance?.SpawnPickupBurst(fxPos, WasteItem.GetWasteColor(t));
        WasteItem.Despawn(w);
        FloatingTextManager.Spawn(fxPos, $"+1 {WasteItem.GetTurkishName(t)} (Hazne {HopperTotal}/{maxHopperCapacity})", new Color(0.78f, 0.96f, 0.98f), 1.2f);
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
        if (Camera.main == null || GameStateManager.IsAnyFullscreenModalOpen) return;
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
        int money = SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract) ? 12 : 8;
        RecyclingBin.SchoolBudget += money;
        RecyclingBin.TotalRecyclingScore += 6;
        SchoolAudioAndJuice.Instance?.PlayCashRegister();

        FloatingTextManager.Spawn(transform.position, $"+{money} TL • +6 P", new Color(0.76f, 0.96f, 0.80f), 1.5f);
    }

    void OnGUI()
    {
        if (Camera.main == null || GameStateManager.IsAnyFullscreenModalOpen) return;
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
