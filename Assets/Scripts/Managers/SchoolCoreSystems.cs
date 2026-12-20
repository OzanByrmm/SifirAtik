using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SchoolCoreSystems : MonoBehaviour
{
    public static SchoolCoreSystems Instance { get; private set; }

    [Header("Okul Makro Göstergeleri")]
    [Range(0f, 100f)] public float studentMorale = 78f;
    [Range(0f, 100f)] public float academicSuccess = 84f;

    [Header("Atölye Üretim Stokları")]
    public int freeProducedBins = 0;   // Plastik & 3D Atölyesinde üretilen bedava kutular
    public int smartSensorStock = 1;   // Robot Atölyesinde üretilen akıllı doluluk sensörleri

    [Header("Okul Altyapı ve Politika Durumları")]
    public bool greenCanteenUnlocked = false;
    public bool greenCanteenActive = false;   // Yeşil Kantin & Matara İstasyonu (%55 daha az kantin atığı)
    public bool portionPlanningActive = false; // Yemekhane Porsiyon Planı (%40 daha az organik israf + günlük tasarruf)
    public bool wasteChuteInstalled = false;  // Kat Atık Şutları (Üst katlardan zemin kattaki depoya doğrudan çuval borusu)
    public bool upgradedBinCapacity = false;  // Büyük Kapasiteli Kutular (5 -> 9 Kapasite)

    [Header("Ekonomi ve Birim Maliyetleri")]
    public int janitorHireCost = 90;
    public int janitorDailyWage = 35;
    public int ecoClubEquipCost = 50;
    public int techClubEquipCost = 70;

    // Müdür Megafonu (Anons) Zamanlayıcıları
    public float mobilizationTimer = 0f;
    public float mobilizationCooldown = 0f;
    public float earlyBellCooldown = 0f;
    public float musicBroadcastCooldown = 0f;

    // Gün Sonu / Takvim Bildirim Bandı
    public string lastFinanceReport = "";
    private float financeReportTimer = 0f;

    [HideInInspector] public WorkshopStation plasticLab;
    [HideInInspector] public WorkshopStation compostLab;
    [HideInInspector] public WorkshopStation roboticsLab;

    void Awake()
    {
        Instance = this;
        if (GetComponent<FloatingTextManager>() == null)
            gameObject.AddComponent<FloatingTextManager>();
        if (GetComponent<SchoolSkillTree>() == null)
            gameObject.AddComponent<SchoolSkillTree>();
    }

    void Start()
    {
        SetupDepotAndWorkshopsInScene();
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (mobilizationTimer > 0f) mobilizationTimer -= dt;
        if (mobilizationCooldown > 0f) mobilizationCooldown -= dt;
        if (earlyBellCooldown > 0f) earlyBellCooldown -= dt;
        if (musicBroadcastCooldown > 0f) musicBroadcastCooldown -= dt;
        if (financeReportTimer > 0f) financeReportTimer -= dt;

        // Ders saatinde kulüp öğrencileri çalıştırılmıyorsa Akademik Başarı yavaşça doğal dengesine toparlanır
        if (SchoolRTSManager.Instance != null && SchoolRTSManager.Instance.CurrentPeriod == SchoolPeriod.Lesson)
        {
            academicSuccess = Mathf.Clamp(academicSuccess + dt * 0.04f, 0f, 100f);
        }
    }

    // ========================================================================
    // 1. FİZİKSEL DEPO, 3 ATÖLYE VE KAT ŞUTLARININ KURULUMU
    // ========================================================================
    void SetupDepotAndWorkshopsInScene()
    {
        GameObject hubRoot = GameObject.Find("Okul_Atolye_Ve_Depo_Alani");
        if (hubRoot != null) Destroy(hubRoot);
        hubRoot = new GameObject("Okul_Atolye_Ve_Depo_Alani");

        // A) Atık Ayrıştırma Deposu (Zemin Kat Sağ Bahçe Çıkışı)
        GameObject depotObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        depotObj.name = "Atik_Ayristirma_Deposu";
        depotObj.transform.SetParent(hubRoot.transform);
        depotObj.transform.position = new Vector3(18f, 0.9f, -21f);
        depotObj.transform.localScale = new Vector3(3.8f, 1.8f, 2.4f);
        ApplyMatColor(depotObj, new Color(0.28f, 0.46f, 0.58f));
        NavMeshObstacle dObs = depotObj.AddComponent<NavMeshObstacle>();
        dObs.carving = true;
        depotObj.AddComponent<WasteStorageDepot>();

        // B) 3 Meslek Lisesi Üretim Atölyesi (Bahçe Atölye Kanadı)
        plasticLab = CreateWorkshopObject(hubRoot.transform, WorkshopType.Plastic3DLab,
            "Plastik & 3D Kutu Atölyesi", 120, new Vector3(-4f, 0.85f, -22.5f), new Color(0.95f, 0.78f, 0.22f));

        compostLab = CreateWorkshopObject(hubRoot.transform, WorkshopType.CompostGreenhouse,
            "Kompost & Sera Ünitesi", 110, new Vector3(3.5f, 0.85f, -22.5f), new Color(0.36f, 0.74f, 0.38f));

        roboticsLab = CreateWorkshopObject(hubRoot.transform, WorkshopType.RoboticsSensorLab,
            "Robot & Sensör Atölyesi", 160, new Vector3(11f, 0.85f, -22.5f), new Color(0.35f, 0.58f, 0.92f));
    }

    WorkshopStation CreateWorkshopObject(Transform parent, WorkshopType type, string title, int cost, Vector3 pos, Color activeCol)
    {
        GameObject wObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wObj.name = title;
        wObj.transform.SetParent(parent);
        wObj.transform.position = pos;
        wObj.transform.localScale = new Vector3(3.4f, 1.7f, 2.2f);

        // Kilitliyken açık gri taslak görünümünde durur
        ApplyMatColor(wObj, new Color(0.78f, 0.80f, 0.83f));

        NavMeshObstacle obs = wObj.AddComponent<NavMeshObstacle>();
        obs.carving = true;

        WorkshopStation ws = wObj.AddComponent<WorkshopStation>();
        ws.workshopType = type;
        ws.title = title;
        ws.buildCost = cost;
        ws.isUnlocked = false;
        return ws;
    }

    public bool TryUnlockWorkshop(WorkshopStation ws)
    {
        if (ws == null || ws.isUnlocked) return false;
        if (RecyclingBin.SchoolBudget < ws.buildCost) return false;

        RecyclingBin.SchoolBudget -= ws.buildCost;
        ws.isUnlocked = true;
        ws.stationLevel = 1;

        Color col = new Color(0.95f, 0.78f, 0.22f);
        if (ws.workshopType == WorkshopType.CompostGreenhouse) col = new Color(0.36f, 0.74f, 0.38f);
        else if (ws.workshopType == WorkshopType.RoboticsSensorLab) col = new Color(0.35f, 0.58f, 0.92f);

        ApplyMatColor(ws.gameObject, col);
        ShowBanner($"{ws.title} hizmete açıldı! Sağ tıkla Teknik Kulüp görevlendirebilirsiniz.");
        return true;
    }

    public bool TryInstallWasteChutes()
    {
        if (wasteChuteInstalled || RecyclingBin.SchoolBudget < 200) return false;

        RecyclingBin.SchoolBudget -= 200;
        ForceInstallFreeWasteChutes();
        return true;
    }

    public void ForceInstallFreeWasteChutes()
    {
        if (wasteChuteInstalled) return;
        wasteChuteInstalled = true;

        float stepH = 5.5f;
        for (int f = 1; f <= 3; f++)
        {
            GameObject flObj = GameObject.Find($"Kat_{f}_Siniflar");
            GameObject chuteObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            chuteObj.name = $"Kat_Atik_Sutu_{f}";
            if (flObj != null) chuteObj.transform.SetParent(flObj.transform);
            chuteObj.transform.position = new Vector3(19.5f, f * stepH + 0.75f, -6.5f);
            chuteObj.transform.localScale = new Vector3(1.3f, 0.75f, 1.3f);
            ApplyMatColor(chuteObj, new Color(0.30f, 0.70f, 0.78f));

            WasteChute wc = chuteObj.AddComponent<WasteChute>();
            wc.floorIndex = f;
        }

        ShowBanner("Kat Atık Şutları kuruldu! Üst kattaki çuvallar boruyla doğrudan depoya inecek.");
    }

    public bool TryBuildAdditionalCleanBot(int targetFloor)
    {
        if (!SchoolSkillTree.IsUnlocked(SkillId.CleanBotUnlock)) return false;
        int botCost = 140;
        if (RecyclingBin.SchoolBudget < botCost) return false;

        RecyclingBin.SchoolBudget -= botCost;
        CleanBotAgent bot = SchoolSkillTree.SpawnCleanBotOnFloor(targetFloor);
        FloatingTextManager.Spawn(bot.transform.position, "Yeni 7444-Bot Hazır!", new Color(0.78f, 0.96f, 0.98f));
        return true;
    }

    void ApplyMatColor(GameObject obj, Color col)
    {
        Renderer r = obj.GetComponent<Renderer>();
        if (r != null) r.material.color = col;
    }

    // ========================================================================
    // 2. İNSAN KAYNAĞI: PERSONEL İŞE ALMA & ÖĞRENCİ KULÜBÜ ATAMA
    // ========================================================================
    public int CountUnitsByRole(UnitRole role)
    {
        int c = 0;
        foreach (SelectableUnit u in SelectableUnit.AllUnits)
        {
            if (u != null && u.unitRole == role) c++;
        }
        return c;
    }

    public bool TrySpawnUnit(UnitRole role, int cost)
    {
        if (RecyclingBin.SchoolBudget < cost) return false;
        RecyclingBin.SchoolBudget -= cost;

        GameObject unitObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        int idx = SelectableUnit.AllUnits.Count + 1;
        unitObj.name = $"{role}_{idx}";
        unitObj.transform.position = new Vector3(Random.Range(-6f, 6f), 1.0f, -13f);

        // Seçim halkası oluştur
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "SelectionVisual";
        Destroy(ring.GetComponent<Collider>());
        ring.transform.SetParent(unitObj.transform);
        ring.transform.localPosition = new Vector3(0f, -0.95f, 0f);
        ring.transform.localScale = new Vector3(1.4f, 0.05f, 1.4f);
        ApplyMatColor(ring, new Color(0.25f, 0.92f, 0.45f));

        NavMeshAgent agent = unitObj.AddComponent<NavMeshAgent>();
        agent.speed = 5.8f;
        agent.acceleration = 16f;
        agent.angularSpeed = 360f;
        agent.radius = 0.35f;

        SelectableUnit su = unitObj.AddComponent<SelectableUnit>();
        su.selectionVisual = ring;
        su.SetRole(role);

        ShowBanner($"Yeni {su.GetRoleShortTurkish()} göreve başladı!");
        return true;
    }

    public bool DismissOneJanitor()
    {
        for (int i = SelectableUnit.AllUnits.Count - 1; i >= 0; i--)
        {
            SelectableUnit u = SelectableUnit.AllUnits[i];
            if (u != null && u.unitRole == UnitRole.Janitor)
            {
                u.DropCarriedWasteOnGround();
                Destroy(u.gameObject);
                ShowBanner($"1 Maaşlı Hademe işten ayrıldı (Günlük -{janitorDailyWage} TL maaş yükü azaldı).");
                return true;
            }
        }
        return false;
    }

    public void ApplyClubLessonPenalty(float dt)
    {
        // Kulüp öğrencisi ders saatinde çalıştırılıyorsa Akademik Başarı yavaşça aşınır
        academicSuccess = Mathf.Clamp(academicSuccess - dt * 0.14f, 0f, 100f);
    }

    public void ApplyEcoClubPeerEducation(float dt)
    {
        if (SchoolRTSManager.Instance == null) return;
        float mult = SchoolSkillTree.IsUnlocked(SkillId.GreenCurriculum) ? 2.5f : 1.0f;
        SchoolRTSManager.Instance.studentEcoAwareness = Mathf.Clamp(
            SchoolRTSManager.Instance.studentEcoAwareness + dt * 0.06f * mult, 0f, 100f);
    }

    public void ModifyMorale(float delta)
    {
        studentMorale = Mathf.Clamp(studentMorale + delta, 0f, 100f);
    }

    public bool ConsumeSmartSensor()
    {
        if (smartSensorStock <= 0) return false;
        smartSensorStock--;
        return true;
    }

    // ========================================================================
    // 3. POLİTİKALAR, ALTYAPI VE MÜDÜR MEGAFONU ANONSLARI
    // ========================================================================
    public void ToggleOrUnlockGreenCanteen()
    {
        if (!greenCanteenUnlocked)
        {
            if (RecyclingBin.SchoolBudget < 140) return;
            RecyclingBin.SchoolBudget -= 140;
            greenCanteenUnlocked = true;
            greenCanteenActive = true;
            ModifyMorale(-5f);
            if (SchoolRTSManager.Instance != null)
                SchoolRTSManager.Instance.studentEcoAwareness = Mathf.Clamp(SchoolRTSManager.Instance.studentEcoAwareness + 8f, 0f, 100f);
            ShowBanner("Yeşil Kantin & Su Sebilleri açıldı! Kantin plastik atığı %55 azaldı.");
        }
        else
        {
            greenCanteenActive = !greenCanteenActive;
            ShowBanner(greenCanteenActive ? "Politika: Yeşil Kantin Aktif (%55 Az Atık)" : "Politika: Serbest Kantin Aktif (+120 TL Kira)");
        }
    }

    public bool TryUnlockPortionPlanning()
    {
        if (portionPlanningActive || RecyclingBin.SchoolBudget < 120) return false;
        RecyclingBin.SchoolBudget -= 120;
        portionPlanningActive = true;
        ShowBanner("Yemekhane Porsiyon Planlaması başladı! Organik israf %40 azaldı, günlük +45 TL tasarruf.");
        return true;
    }

    public bool TryUnlockBigBins()
    {
        if (upgradedBinCapacity || RecyclingBin.SchoolBudget < 170) return false;
        RecyclingBin.SchoolBudget -= 170;
        upgradedBinCapacity = true;
        ShowBanner("Büyük Kapasiteli Kutulara geçildi! Tüm kutuların kapasitesi 5 -> 9 oldu.");
        return true;
    }

    public bool TryHoldEcoSeminar()
    {
        if (RecyclingBin.SchoolBudget < 100 || SchoolRTSManager.Instance == null) return false;
        RecyclingBin.SchoolBudget -= 100;
        SchoolRTSManager.Instance.studentEcoAwareness = Mathf.Clamp(SchoolRTSManager.Instance.studentEcoAwareness + 12f, 0f, 100f);
        academicSuccess = Mathf.Clamp(academicSuccess + 3f, 0f, 100f);
        ShowBanner("Sıfır Atık Semineri düzenlendi! Öğrenci Çevre Bilinci +%12 yükseldi.");
        return true;
    }

    // Müdür Megafonu 1: Teneffüsü Erken Bitir!
    public void TriggerEarlyBellAnnouncement()
    {
        if (earlyBellCooldown > 0f || SchoolRTSManager.Instance == null) return;
        if (SchoolRTSManager.Instance.CurrentPeriod == SchoolPeriod.Lesson) return;

        earlyBellCooldown = 55f;
        ModifyMorale(-12f);
        SchoolRTSManager.Instance.SkipBreakAndStartNextLesson();
        ShowBanner("ANONS: Teneffüs erken bitirildi! Öğrenciler sınıflara döndü (Moral -%12).");
    }

    // Müdür Megafonu 2: Temizlik Seferberliği!
    public void TriggerMobilizationAnnouncement()
    {
        if (mobilizationCooldown > 0f) return;
        mobilizationTimer = 20f;
        mobilizationCooldown = 70f;
        ShowBanner("ANONS: Temizlik Seferberliği! 20 saniye tüm birimler 1.85x hızda!");
    }

    // Müdür Megafonu 3: Teneffüste Müzik Yayını
    public void TriggerMusicBroadcast()
    {
        if (musicBroadcastCooldown > 0f || RecyclingBin.SchoolBudget < 40) return;
        RecyclingBin.SchoolBudget -= 40;
        musicBroadcastCooldown = 60f;
        ModifyMorale(14f);
        ShowBanner("ANONS: Teneffüs Müzik Yayını başladı! Öğrenci Morali +%14 yükseldi.");
    }

    public float GetWorkerActionSpeedMultiplier()
    {
        float mult = (mobilizationTimer > 0f) ? 1.85f : 1.0f;
        if (studentMorale < 35f) mult *= 0.82f;
        else if (studentMorale > 85f) mult *= 1.12f;
        return mult;
    }

    // ========================================================================
    // 4. HAFTALIK TAKVİM (PAZARTESİ - CUMA) VE KRİZ/FIRSAT ETKİNLİKLERİ
    // ========================================================================
    public int GetDayOfWeekIndex()
    {
        int d = (SchoolRTSManager.Instance != null) ? SchoolRTSManager.Instance.currentDay : 1;
        return (d - 1) % 5; // 0:Pzt, 1:Sal, 2:Çar, 3:Per, 4:Cum
    }

    public string GetDayOfWeekShortTurkish()
    {
        string[] names = { "Pzt", "Sal", "Çar", "Per", "Cum" };
        return names[GetDayOfWeekIndex()];
    }

    public string GetCalendarStatusLine()
    {
        switch (GetDayOfWeekIndex())
        {
            case 0: return "Yarın: Meyve Günü (Yemekhane Organik x2.3)";
            case 1: return "Aktif: Meyve Günü! (Yarın: Turnuva!)";
            case 2: return "Aktif: Basketbol Turnuvası! (Plastik/Cam x2.6)";
            case 3: return "Aktif: Proje Sergisi! (Atölye x1.8, Kağıt x2.2)";
            case 4: return "Bugün 16:30: Haftalık Belediye Teşvik Bilançosu";
            default: return "";
        }
    }

    public float GetWorkshopSpeedEventMultiplier()
    {
        // Perşembe (Proje & Atölye Sergisi) gününde tüm atölyeler 1.8x hızlı üretir!
        return (GetDayOfWeekIndex() == 3) ? 1.8f : 1.0f;
    }

    public float GetZoneWasteIntervalMultiplier(WasteSourceZone zone)
    {
        // Değer küçüldükçe atık DAHA HIZLI çıkar, büyüdükçe DAHA AZ atık çıkar!
        float intervalMult = 1.0f;
        int dow = GetDayOfWeekIndex();

        if (zone != null)
        {
            if (WaterDispenserDevice.HasDispenserOnFloor(zone.transform.position.y))
                intervalMult *= 1.8f;

            if (SchoolSkillTree.IsUnlocked(SkillId.ZeroWasteFlag))
                intervalMult *= 1.85f; // Eko-Kültür Zirvesi: Kaynağında toplam atık yarıya yakın azalır!

            // Politikalar (Kaynağında Azaltma):
            if (greenCanteenActive && zone.zoneName.Contains("Kantin"))
                intervalMult *= 2.2f; // %55 daha az kantin atığı!

            if (portionPlanningActive && zone.zoneName.Contains("Yemekhane"))
                intervalMult *= 1.65f; // %40 daha az yemekhane israfı!

            // Haftalık Takvim Krizleri:
            if (dow == 1 && zone.zoneName.Contains("Yemekhane"))
                intervalMult *= 0.43f; // Salı Meyve Günü -> Organik atık 2.3x hızlı!
            else if (dow == 2 && (zone.zoneName.Contains("Kantin") || zone.zoneName.Contains("Bahce")))
                intervalMult *= 0.38f; // Çarşamba Basketbol Turnuvası -> Bahçe & Kantin 2.6x hızlı!
            else if (dow == 3 && zone.zoneName.Contains("Sinif"))
                intervalMult *= 0.45f; // Perşembe Proje Sergisi -> Sınıflarda kağıt 2.2x hızlı!
        }

        // Öğrenci morali çok düşükse kuralları umursamazlar ve daha sık çöp çıkarırlar
        if (studentMorale < 40f)
            intervalMult *= 0.75f;

        return Mathf.Max(0.25f, intervalMult);
    }

    // Gün Sonu (16:30) Finansal ve Ekolojik Kapanış
    public void OnSchoolDayCompleted(int completedDay)
    {
        int canteenIncome = greenCanteenActive ? 55 : 120;
        int portionSaving = portionPlanningActive ? 45 : 0;
        int academicGrant = (academicSuccess >= 75f) ? 60 : (academicSuccess < 50f ? -40 : 0);

        int janitorCount = CountUnitsByRole(UnitRole.Janitor);
        int totalWages = janitorCount * janitorDailyWage;
        int botMaintenance = CleanBotAgent.AllBots.Count * 8; // Robotlar hademe maaşına (35 TL) kıyasla sadece 8 TL şarj/bakım harcar!

        int weeklyBonus = 0;
        if (((completedDay - 1) % 5) == 4 && SchoolRTSManager.Instance != null)
        {
            weeklyBonus = Mathf.RoundToInt(80f + SchoolRTSManager.Instance.studentEcoAwareness * 1.8f + Mathf.Max(0, RecyclingBin.TotalRecyclingScore) * 0.25f);
            weeklyBonus = Mathf.Clamp(weeklyBonus, 80, 420);
        }

        int greenFlagGrant = SchoolSkillTree.IsUnlocked(SkillId.ZeroWasteFlag) ? 180 : 0;
        int netChange = canteenIncome + portionSaving + academicGrant + weeklyBonus + greenFlagGrant - totalWages - botMaintenance;
        RecyclingBin.SchoolBudget += netChange;

        // Kırık Camlar Etkisi: Gün sonunda yerde çok fazla temizlenmemiş çöp bırakıldıysa moral ve bilinç düşer!
        int uncollectedGroundWaste = 0;
        foreach (WasteItem w in FindObjectsByType<WasteItem>())
        {
            if (w != null && !w.isPickedUp) uncollectedGroundWaste++;
        }

        if (uncollectedGroundWaste > 15)
        {
            ModifyMorale(-6f);
            if (SchoolRTSManager.Instance != null)
                SchoolRTSManager.Instance.studentEcoAwareness = Mathf.Clamp(SchoolRTSManager.Instance.studentEcoAwareness - 4f, 0f, 100f);
        }
        else if (uncollectedGroundWaste <= 4)
        {
            ModifyMorale(4f);
        }

        // Çarşamba Turnuva günü moral bonusu
        if (((completedDay - 1) % 5) == 2)
            ModifyMorale(6f);

        string sign = netChange >= 0 ? "+" : "";
        string fridayTag = weeklyBonus > 0 ? $" (Cuma Teşviki: +{weeklyBonus} TL!)" : "";
        ShowBanner($"Gün {completedDay} Bilançosu: {sign}{netChange} TL (Gelir/Hibe: +{canteenIncome + portionSaving + greenFlagGrant + Mathf.Max(0, academicGrant)}, Maaş/Bakım: -{totalWages + botMaintenance}){fridayTag}");
    }

    public void ShowBanner(string msg)
    {
        lastFinanceReport = msg;
        financeReportTimer = 6.5f;
        Debug.Log($"[OKUL YÖNETİMİ] {msg}");
    }

    void OnGUI()
    {
        if (SchoolSkillTree.IsTreeWindowOpen) return;
        if (financeReportTimer <= 0f || string.IsNullOrEmpty(lastFinanceReport)) return;

        BinPlacementManager.EnsureCleanStyles();
        float w = 620f;
        float h = 28f;
        float x = (Screen.width - w) * 0.5f;
        float y = 14f;

        BinPlacementManager.DrawCleanPanel(new Rect(x, y, w, h), new Color(0.95f, 0.98f, 0.95f, 0.97f));
        GUI.Label(new Rect(x + 10f, y + 3f, w - 20f, 22f), lastFinanceReport, BinPlacementManager.GetCenterLabelStyle());
    }
}
