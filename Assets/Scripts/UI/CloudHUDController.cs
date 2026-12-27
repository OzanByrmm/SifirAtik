using UnityEngine;
using UnityEngine.UI;

public class CloudHUDController : MonoBehaviour
{
    public static CloudHUDController Instance { get; private set; }

    private Canvas rootCanvas;

    // 1. Sağ Üst: Saat, Takvim & Hız Kartı
    private Text clockTitleText;
    private Text clockSubtitleText;
    private Text clockMetricsText;
    private CloudButtonRef pauseBtn;
    private CloudButtonRef speed1Btn;
    private CloudButtonRef speed2Btn;
    private CloudButtonRef speed3Btn;
    private CloudButtonRef muteBtn;

    // 2. Üst Orta: Bildirim Bandı
    private GameObject bannerPanel;
    private Text bannerText;

    // 3. Alt Orta: Ana Kontrol Barı
    private readonly CloudButtonRef[] floorQuickBtns = new CloudButtonRef[5];
    private readonly Image[] floorAlertDots = new Image[4];
    private Text summaryText;
    private CloudButtonRef binsTabBtn;
    private CloudButtonRef workshopsTabBtn;
    private CloudButtonRef managementTabBtn;
    private CloudButtonRef skillTreeBtn;
    private CloudButtonRef itirafBtn;
    private CloudButtonRef heatmapBtn;
    private Image itirafUnreadDot;

    // 4. Açılır Alt Çekmeceler
    private GameObject binsDrawerObj;
    private readonly CloudButtonRef[] binBuildBtns = new CloudButtonRef[4];
    private CloudButtonRef waterBtn;
    private CloudButtonRef vendingBtn;
    private CloudButtonRef removeBtn;

    private GameObject workshopsDrawerObj;
    private Text depotStockText;
    private CloudButtonRef rawSellBtn;
    private CloudButtonRef botOrCleanBtn;
    private readonly CloudButtonRef[] wsMainBtns = new CloudButtonRef[3];
    private readonly CloudButtonRef[] wsUpgradeBtns = new CloudButtonRef[3];

    private GameObject managementDrawerObj;
    private readonly CloudButtonRef[] mgmtSubTabBtns = new CloudButtonRef[4];
    private GameObject mgmtSubTab0;
    private GameObject mgmtSubTab1;
    private GameObject mgmtSubTab2;
    private GameObject mgmtSubTab3;

    // Yönetim Alt Sekme 0: Ekip & CV
    private CloudButtonRef hireJanitorBtn;
    private CloudButtonRef hireEcoBtn;
    private CloudButtonRef hireTechBtn;

    // Yönetim Alt Sekme 1: 4 Genel Okul Ayarı
    private CloudButtonRef settingCanteenBtn;
    private CloudButtonRef settingDisciplineBtn;
    private CloudButtonRef settingBellBtn;
    private CloudButtonRef settingBudgetBtn;

    // Yönetim Alt Sekme 2: Altyapı & Politikalar
    private CloudButtonRef policyPortionBtn;
    private CloudButtonRef policyChuteBtn;
    private CloudButtonRef policyBigBinsBtn;
    private CloudButtonRef policySeminarBtn;

    // Yönetim Alt Sekme 3: Megafon
    private CloudButtonRef megaEarlyBellBtn;
    private CloudButtonRef megaMobilizeBtn;
    private CloudButtonRef megaMusicBtn;

    // 5. Sağ Alt: Müdür Masası Bildirim Çapası
    private GameObject deskNotificationAnchor;
    private CloudButtonRef deskBadgeBtn;

    // 6. Canvas Birim Aksiyon Barı (Eski OnGUI yerine!)
    private GameObject unitActionBarObj;
    private Text unitBarHeaderText;
    private CloudButtonRef unitAutoBtn;
    private readonly CloudButtonRef[] unitFloorBtns = new CloudButtonRef[4];
    private CloudButtonRef unitAreaBtn;
    private CloudButtonRef unitCollectBtn;

    // 7. Canvas Kutu İnceleme Barı (Eski OnGUI yerine!)
    private GameObject binInspectBarObj;
    private Text binInspectText;
    private CloudButtonRef binAttachSensorBtn;

    private float refreshTimer = 0f;
    private const float REFRESH_INTERVAL = 0.08f;

    private static readonly Color ActiveGreen = new Color(0.76f, 0.93f, 0.80f, 1f);
    private static readonly Color PauseAmber = new Color(0.99f, 0.88f, 0.62f, 1f);
    private static readonly Color AlertNormalDot = new Color(0.32f, 0.78f, 0.48f, 1f);
    private static readonly Color AlertWarnDot = new Color(0.96f, 0.72f, 0.18f, 1f);
    private static readonly Color AlertCritDot = new Color(0.92f, 0.28f, 0.28f, 1f);

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        CloudUIFactory.EnsureEventSystem();
        BuildHUD();
        RefreshHUD();
    }

    void Update()
    {
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer >= REFRESH_INTERVAL)
        {
            refreshTimer = 0f;
            RefreshHUD();
        }
    }

    public void PushDeskPreview(string title, string body)
    {
        if (deskNotificationAnchor == null) return;
        deskNotificationAnchor.SetActive(true);
        deskBadgeBtn.SetText($"{title}\n{body}");
    }

    public void HideDeskPreview()
    {
        if (deskNotificationAnchor != null)
            deskNotificationAnchor.SetActive(false);
    }

    public void SetHudVisible(bool visible)
    {
        if (rootCanvas != null && rootCanvas.gameObject.activeSelf != visible)
            rootCanvas.gameObject.SetActive(visible);
    }

    void BuildHUD()
    {
        rootCanvas = CloudUIFactory.CreateRootCanvas("SifirAtik_CloudHUD", 10);
        Transform root = rootCanvas.transform;

        BuildTopRightClockCard(root);
        BuildTopCenterBanner(root);
        BuildMainBottomDock(root);
        BuildBinsDrawer(root);
        BuildWorkshopsDrawer(root);
        BuildManagementDrawer(root);
        BuildDeskNotificationAnchor(root);
        BuildUnitActionBar(root);
        BuildBinInspectBar(root);

        if (MainMenuAndTutorialUI.IsMainMenuOpen)
            SetHudVisible(false);
    }

    void BuildTopRightClockCard(Transform root)
    {
        RectTransform card = CloudUIFactory.CreatePanel(
            root, "ClockCard", BinPlacementManager.CloudWhite,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-18f, -16f), new Vector2(368f, 178f));

        CloudUIFactory.CreateHeaderStrip(card, "OKUL TAKVİMİ & HIZ", new Color(0.16f, 0.22f, 0.30f, 1f), Color.white, 26f);

        clockTitleText = CloudUIFactory.CreateText(card, "ClockTitle", "Eyl-Ekm • G1/32 • 08:30 (1. Ders)", 14, TextAnchor.MiddleCenter, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(clockTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -31f), new Vector2(-16f, 22f));

        clockSubtitleText = CloudUIFactory.CreateText(card, "ClockSubtitle", "", 12, TextAnchor.MiddleCenter, new Color(0.28f, 0.34f, 0.42f, 1f));
        CloudUIFactory.SetRect(clockSubtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(-16f, 18f));

        clockMetricsText = CloudUIFactory.CreateText(card, "ClockMetrics", "İdari Güç: 25 İG  •  Gerilim: %10", 12, TextAnchor.MiddleCenter, new Color(0.20f, 0.38f, 0.56f, 1f), FontStyle.Bold);
        CloudUIFactory.SetRect(clockMetricsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(-16f, 18f));

        float btnY = 44f;
        float btnH = 30f;
        float w = 59f;
        float gap = 6f;
        float startX = 18f;

        pauseBtn = CloudUIFactory.CreateButton(card, "PauseBtn", "||", BinPlacementManager.SoftButtonBg, 14,
            new Vector2(startX, btnY), new Vector2(w, btnH), () => { if (SchoolRTSManager.Instance != null) SchoolRTSManager.Instance.SetGameSpeed(0f); },
            new Vector2(0f, 0f), new Vector2(0f, 0f));

        speed1Btn = CloudUIFactory.CreateButton(card, "Speed1Btn", "1x", ActiveGreen, 14,
            new Vector2(startX + (w + gap), btnY), new Vector2(w, btnH), () => { if (SchoolRTSManager.Instance != null) SchoolRTSManager.Instance.SetGameSpeed(1f); },
            new Vector2(0f, 0f), new Vector2(0f, 0f));

        speed2Btn = CloudUIFactory.CreateButton(card, "Speed2Btn", "2x", BinPlacementManager.SoftButtonBg, 14,
            new Vector2(startX + 2 * (w + gap), btnY), new Vector2(w, btnH), () => { if (SchoolRTSManager.Instance != null) SchoolRTSManager.Instance.SetGameSpeed(2f); },
            new Vector2(0f, 0f), new Vector2(0f, 0f));

        speed3Btn = CloudUIFactory.CreateButton(card, "Speed3Btn", "3x", BinPlacementManager.SoftButtonBg, 14,
            new Vector2(startX + 3 * (w + gap), btnY), new Vector2(w, btnH), () => { if (SchoolRTSManager.Instance != null) SchoolRTSManager.Instance.SetGameSpeed(3f); },
            new Vector2(0f, 0f), new Vector2(0f, 0f));

        CloudUIFactory.CreateButton(card, "RestartBtn", "↻", new Color(0.95f, 0.90f, 0.90f, 1f), 16,
            new Vector2(startX + 4 * (w + gap) + 6f, btnY), new Vector2(64f, btnH), GameStateManager.RestartCurrentScene,
            new Vector2(0f, 0f), new Vector2(0f, 0f));

        CloudUIFactory.CreateButton(card, "SaveBtn", "Kaydet", new Color(0.84f, 0.94f, 0.88f, 1f), 12,
            new Vector2(18f, 10f), new Vector2(124f, 26f), () => SchoolDataHub.Instance?.SaveToJsonFile(),
            new Vector2(0f, 0f), new Vector2(0f, 0f));

        CloudUIFactory.CreateButton(card, "LoadBtn", "Yükle", new Color(0.86f, 0.91f, 0.99f, 1f), 12,
            new Vector2(148f, 10f), new Vector2(124f, 26f), () => SchoolDataHub.Instance?.LoadFromJsonFile(),
            new Vector2(0f, 0f), new Vector2(0f, 0f));

        muteBtn = CloudUIFactory.CreateButton(card, "MuteBtn", "Ses Aç", BinPlacementManager.SoftButtonBg, 11,
            new Vector2(278f, 10f), new Vector2(72f, 26f), () => SchoolAudioAndJuice.Instance?.ToggleMute(),
            new Vector2(0f, 0f), new Vector2(0f, 0f));
    }

    void BuildTopCenterBanner(Transform root)
    {
        RectTransform bp = CloudUIFactory.CreatePanel(
            root, "TopBanner", new Color(0.95f, 0.98f, 0.95f, 0.97f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -18f), new Vector2(780f, 40f));

        bannerText = CloudUIFactory.CreateText(bp, "BannerText", "", 14, TextAnchor.MiddleCenter, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(bannerText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20f, -6f));

        bannerPanel = bp.gameObject;
        bannerPanel.SetActive(false);
    }

    void BuildMainBottomDock(Transform root)
    {
        RectTransform dock = CloudUIFactory.CreatePanel(
            root, "MainBottomDock", BinPlacementManager.CloudWhite,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 14f), new Vector2(1432f, 54f));

        // Sol: 5 Etiketli Kat Hapı (Zemin / 1.Kat / 2.Kat / 3.Kat / Dış) + Canlı Kriz Noktaları
        string[] flTags = { "Zemin", "1.Kat", "2.Kat", "3.Kat", "Dış" };
        for (int i = 0; i < 5; i++)
        {
            int floorIdx = i;
            floorQuickBtns[i] = CloudUIFactory.CreateButton(dock, $"FloorQuick_{i}", flTags[i], BinPlacementManager.SoftButtonBg, 13,
                new Vector2(12f + i * 64f, 0f), new Vector2(58f, 38f),
                () => { if (SchoolFloorFocus.Instance != null) SchoolFloorFocus.Instance.SetActiveFloor(floorIdx); });

            if (i < 4)
            {
                floorAlertDots[i] = CloudUIFactory.CreateDot(floorQuickBtns[i].button.transform, $"AlertDot_{i}", new Vector2(-4f, -4f), 8f, AlertNormalDot);
            }
        }

        // Orta: Makro Kaynak Özeti
        summaryText = CloudUIFactory.CreateText(dock, "SummaryText", "300 TL • 0 P • Bilinç %50 • Moral %78 • Akad. %84", 14, TextAnchor.MiddleCenter, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(summaryText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(336f, 0f), new Vector2(436f, 36f));

        // Sağ: 5 Menü Butonu
        binsTabBtn = CloudUIFactory.CreateButton(dock, "BinsTabBtn", "İnşa ▼", BinPlacementManager.SoftButtonBg, 14,
            new Vector2(780f, 0f), new Vector2(98f, 38f), () => { if (BinPlacementManager.Instance != null) BinPlacementManager.Instance.ToggleDrawer(BottomDrawerType.Bins); });

        workshopsTabBtn = CloudUIFactory.CreateButton(dock, "WorkshopsTabBtn", "Atölyeler ▼", BinPlacementManager.SoftButtonBg, 14,
            new Vector2(884f, 0f), new Vector2(110f, 38f), () => { if (BinPlacementManager.Instance != null) BinPlacementManager.Instance.ToggleDrawer(BottomDrawerType.Workshops); });

        managementTabBtn = CloudUIFactory.CreateButton(dock, "ManagementTabBtn", "Yönetim ▼", BinPlacementManager.SoftButtonBg, 14,
            new Vector2(1000f, 0f), new Vector2(106f, 38f), () => { if (BinPlacementManager.Instance != null) BinPlacementManager.Instance.ToggleDrawer(BottomDrawerType.Management); });

        skillTreeBtn = CloudUIFactory.CreateButton(dock, "SkillTreeBtn", "Ar-Ge [K]", new Color(0.84f, 0.94f, 0.88f, 1f), 14,
            new Vector2(1112f, 0f), new Vector2(106f, 38f), SchoolSkillTree.ToggleWindow);

        itirafBtn = CloudUIFactory.CreateButton(dock, "ItirafBtn", "@itiraf", new Color(0.86f, 0.91f, 0.99f, 1f), 13,
            new Vector2(1224f, 0f), new Vector2(102f, 38f), () => CloudOverlayPanels.Instance?.ToggleSideFeedPanel());
        itirafUnreadDot = CloudUIFactory.CreateDot(itirafBtn.button.transform, "UnreadDot", new Vector2(-4f, -4f), 9f, AlertCritDot);
        itirafUnreadDot.gameObject.SetActive(false);

        heatmapBtn = CloudUIFactory.CreateButton(dock, "HeatmapBtn", "Isı [H]", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(1332f, 0f), new Vector2(88f, 38f), () => SchoolAtmosphereAndHeatmap.Instance?.ToggleHeatmap());
    }

    void BuildBinsDrawer(Transform root)
    {
        RectTransform drawer = CloudUIFactory.CreatePanel(
            root, "BinsDrawer", BinPlacementManager.CloudWhite,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 76f), new Vector2(940f, 58f));

        string[] names = { "Plastik", "Kağıt", "Cam", "Organik" };
        float bW = 122f;
        float gap = 8f;
        float sx = 12f;

        for (int i = 0; i < 4; i++)
        {
            int buildIdx = i;
            binBuildBtns[i] = CloudUIFactory.CreateButton(drawer, $"BuildBin_{i}", names[i], BinPlacementManager.SoftButtonBg, 13,
                new Vector2(sx + i * (bW + gap), 0f), new Vector2(bW, 40f),
                () => { if (BinPlacementManager.Instance != null) BinPlacementManager.Instance.StartPlacement(buildIdx); });
        }

        waterBtn = CloudUIFactory.CreateButton(drawer, "BuildWaterBtn", "Su Sebili [K]", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(sx + 4 * (bW + gap), 0f), new Vector2(138f, 40f),
            () =>
            {
                if (SchoolSkillTree.IsUnlocked(SkillId.WaterDispenserUnlock))
                {
                    if (BinPlacementManager.Instance != null) BinPlacementManager.Instance.StartPlacement(4);
                }
                else
                {
                    SchoolSkillTree.ToggleWindow();
                }
            });

        vendingBtn = CloudUIFactory.CreateButton(drawer, "BuildVendingBtn", "Eko-Otomat [K]", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(sx + 4 * (bW + gap) + 146f, 0f), new Vector2(146f, 40f),
            () =>
            {
                if (SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract))
                {
                    if (BinPlacementManager.Instance != null) BinPlacementManager.Instance.StartPlacement(5);
                }
                else
                {
                    SchoolSkillTree.ToggleWindow();
                }
            });

        removeBtn = CloudUIFactory.CreateButton(drawer, "RemoveModeBtn", "Sil [X]", new Color(0.96f, 0.88f, 0.88f, 1f), 13,
            new Vector2(sx + 4 * (bW + gap) + 300f, 0f), new Vector2(96f, 40f),
            () => { if (BinPlacementManager.Instance != null) BinPlacementManager.Instance.StartRemoveMode(); });

        binsDrawerObj = drawer.gameObject;
        binsDrawerObj.SetActive(false);
    }

    void BuildWorkshopsDrawer(Transform root)
    {
        RectTransform drawer = CloudUIFactory.CreatePanel(
            root, "WorkshopsDrawer", BinPlacementManager.CloudWhite,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 76f), new Vector2(1020f, 110f));

        depotStockText = CloudUIFactory.CreateText(drawer, "DepotStockText", "", 14, TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(depotStockText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(670f, 32f));

        rawSellBtn = CloudUIFactory.CreateButton(drawer, "RawSellBtn", "Ham Sat", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(692f, -10f), new Vector2(140f, 34f),
            () => { if (WasteStorageDepot.Instance != null) WasteStorageDepot.Instance.SellAllRawMaterialsToMunicipality(); },
            new Vector2(0f, 1f), new Vector2(0f, 1f));

        botOrCleanBtn = CloudUIFactory.CreateButton(drawer, "BotOrCleanBtn", "+ 7444-Bot (140)", new Color(0.80f, 0.95f, 0.98f, 1f), 13,
            new Vector2(840f, -10f), new Vector2(166f, 34f), OnBotOrCleanClicked,
            new Vector2(0f, 1f), new Vector2(0f, 1f));

        for (int i = 0; i < 3; i++)
        {
            int wsIdx = i;
            float baseX = 14f + i * 334f;
            wsMainBtns[i] = CloudUIFactory.CreateButton(drawer, $"WsMain_{i}", "", BinPlacementManager.SoftButtonBg, 13,
                new Vector2(baseX, 12f), new Vector2(234f, 44f), () => OnWorkshopMainClicked(wsIdx),
                new Vector2(0f, 0f), new Vector2(0f, 0f));

            wsUpgradeBtns[i] = CloudUIFactory.CreateButton(drawer, $"WsUpg_{i}", "", new Color(0.82f, 0.91f, 0.99f, 1f), 12,
                new Vector2(baseX + 238f, 12f), new Vector2(86f, 44f), () => OnWorkshopUpgradeClicked(wsIdx),
                new Vector2(0f, 0f), new Vector2(0f, 0f));
        }

        workshopsDrawerObj = drawer.gameObject;
        workshopsDrawerObj.SetActive(false);
    }

    void BuildManagementDrawer(Transform root)
    {
        RectTransform drawer = CloudUIFactory.CreatePanel(
            root, "ManagementDrawer", BinPlacementManager.CloudWhite,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 76f), new Vector2(1020f, 110f));

        string[] tabTitles = { "Ekip & CV", "Okul Ayarları (6 İG)", "Altyapı & Seminer", "Müdür Megafonu" };
        for (int i = 0; i < 4; i++)
        {
            int t = i;
            mgmtSubTabBtns[i] = CloudUIFactory.CreateButton(drawer, $"MgmtTab_{i}", tabTitles[i], BinPlacementManager.SoftButtonBg, 13,
                new Vector2(14f + i * 250f, -10f), new Vector2(242f, 34f),
                () => { if (BinPlacementManager.Instance != null) BinPlacementManager.Instance.SetManagementSubTab(t); },
                new Vector2(0f, 1f), new Vector2(0f, 1f));
        }

        // Alt Sekme 0: Ekip & CV Havuzu (Tekli kör kovma kaldırıldı; tüm işe alım & tekil çıkarma CV penceresinde!)
        RectTransform t0 = CloudUIFactory.CreatePanel(drawer, "MgmtSubTab0", Color.clear, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-28f, 46f), false);
        hireJanitorBtn = CloudUIFactory.CreateButton(t0, "HireJanitor", "Hademe CV & Kadro Yönetimi", new Color(0.84f, 0.92f, 0.99f, 1f), 13,
            new Vector2(0f, 0f), new Vector2(330f, 42f), () => CloudOverlayPanels.Instance?.ToggleCvModal());
        hireEcoBtn = CloudUIFactory.CreateButton(t0, "HireEco", "+ Çevre Kulübü", new Color(0.86f, 0.95f, 0.88f, 1f), 13,
            new Vector2(338f, 0f), new Vector2(322f, 42f), () => { if (SchoolCoreSystems.Instance != null) SchoolCoreSystems.Instance.TrySpawnUnit(UnitRole.EcoClubStudent, SchoolCoreSystems.Instance.ecoClubEquipCost); });
        hireTechBtn = CloudUIFactory.CreateButton(t0, "HireTech", "+ Teknik Kulüp", new Color(0.98f, 0.91f, 0.82f, 1f), 13,
            new Vector2(668f, 0f), new Vector2(322f, 42f), () => { if (SchoolCoreSystems.Instance != null) SchoolCoreSystems.Instance.TrySpawnUnit(UnitRole.TechClubStudent, SchoolCoreSystems.Instance.techClubEquipCost); });
        mgmtSubTab0 = t0.gameObject;

        // Alt Sekme 1: 4 Genel Okul Ayarı (Tek gerçek kantin politikası burada!)
        RectTransform t1 = CloudUIFactory.CreatePanel(drawer, "MgmtSubTab1", Color.clear, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-28f, 46f), false);
        float sw = 240f;
        float sg = 10f;
        settingCanteenBtn = CloudUIFactory.CreateButton(t1, "SetCanteen", "", new Color(0.92f, 0.95f, 0.99f, 1f), 13,
            new Vector2(0f, 0f), new Vector2(sw, 42f), () => SchoolCoreSystems.Instance?.CycleCanteenPolicy());
        settingDisciplineBtn = CloudUIFactory.CreateButton(t1, "SetDiscipline", "", new Color(0.92f, 0.95f, 0.99f, 1f), 13,
            new Vector2(sw + sg, 0f), new Vector2(sw, 42f), () => SchoolCoreSystems.Instance?.CycleDisciplineLevel());
        settingBellBtn = CloudUIFactory.CreateButton(t1, "SetBell", "", new Color(0.92f, 0.95f, 0.99f, 1f), 13,
            new Vector2(2 * (sw + sg), 0f), new Vector2(sw, 42f), () => SchoolCoreSystems.Instance?.CycleBellRhythm());
        settingBudgetBtn = CloudUIFactory.CreateButton(t1, "SetBudget", "", new Color(0.92f, 0.95f, 0.99f, 1f), 13,
            new Vector2(3 * (sw + sg), 0f), new Vector2(sw, 42f), () => SchoolCoreSystems.Instance?.CycleBudgetProfile());
        mgmtSubTab1 = t1.gameObject;

        // Alt Sekme 2: Altyapı & Seminer (Çift kantin butonu temizlendi!)
        RectTransform t2 = CloudUIFactory.CreatePanel(drawer, "MgmtSubTab2", Color.clear, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-28f, 46f), false);
        float pw = 240f;
        float pg = 10f;
        policyPortionBtn = CloudUIFactory.CreateButton(t2, "PolicyPortion", "", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(0f, 0f), new Vector2(pw, 42f), () => { if (SchoolCoreSystems.Instance != null) SchoolCoreSystems.Instance.TryUnlockPortionPlanning(); });
        policyChuteBtn = CloudUIFactory.CreateButton(t2, "PolicyChute", "", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(pw + pg, 0f), new Vector2(pw, 42f), () => { if (SchoolCoreSystems.Instance != null) SchoolCoreSystems.Instance.TryInstallWasteChutes(); });
        policyBigBinsBtn = CloudUIFactory.CreateButton(t2, "PolicyBigBins", "", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(2 * (pw + pg), 0f), new Vector2(pw, 42f), () => { if (SchoolCoreSystems.Instance != null) SchoolCoreSystems.Instance.TryUnlockBigBins(); });
        policySeminarBtn = CloudUIFactory.CreateButton(t2, "PolicySeminar", "Seminer Ver (100 TL)", new Color(0.85f, 0.92f, 0.99f, 1f), 13,
            new Vector2(3 * (pw + pg), 0f), new Vector2(pw, 42f), () => { if (SchoolCoreSystems.Instance != null) SchoolCoreSystems.Instance.TryHoldEcoSeminar(); });
        mgmtSubTab2 = t2.gameObject;

        // Alt Sekme 3: Megafon
        RectTransform t3 = CloudUIFactory.CreatePanel(drawer, "MgmtSubTab3", Color.clear, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-28f, 46f), false);
        megaEarlyBellBtn = CloudUIFactory.CreateButton(t3, "MegaEarlyBell", "", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(0f, 0f), new Vector2(324f, 42f), () => { if (SchoolCoreSystems.Instance != null) SchoolCoreSystems.Instance.TriggerEarlyBellAnnouncement(); });
        megaMobilizeBtn = CloudUIFactory.CreateButton(t3, "MegaMobilize", "", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(333f, 0f), new Vector2(324f, 42f), () => { if (SchoolCoreSystems.Instance != null) SchoolCoreSystems.Instance.TriggerMobilizationAnnouncement(); });
        megaMusicBtn = CloudUIFactory.CreateButton(t3, "MegaMusic", "", new Color(0.86f, 0.92f, 0.99f, 1f), 13,
            new Vector2(666f, 0f), new Vector2(324f, 42f), () => { if (SchoolCoreSystems.Instance != null) SchoolCoreSystems.Instance.TriggerMusicBroadcast(); });
        mgmtSubTab3 = t3.gameObject;

        managementDrawerObj = drawer.gameObject;
        managementDrawerObj.SetActive(false);
    }

    void BuildDeskNotificationAnchor(Transform root)
    {
        // Alt dock'un üstünde (y = 82) durur: hiçbir ekran oranında dock'la çakışmaz!
        RectTransform desk = CloudUIFactory.CreatePanel(
            root, "DeskNotificationAnchor", new Color(1f, 0.96f, 0.86f, 0.98f),
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-18f, 82f), new Vector2(296f, 62f), false);

        deskBadgeBtn = CloudUIFactory.CreateButton(desk, "DeskBadgeBtn", "Müdür Masası", new Color(1f, 0.95f, 0.80f, 1f), 12,
            Vector2.zero, new Vector2(296f, 62f),
            () =>
            {
                var d = PrincipalDeskAndSocial.Instance;
                if (d != null && d.activeNotifications.Count > 0)
                    d.OpenNotificationModal(d.activeNotifications[0]);
            },
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        deskNotificationAnchor = desk.gameObject;
        deskNotificationAnchor.SetActive(false);
    }

    void BuildUnitActionBar(Transform root)
    {
        RectTransform bar = CloudUIFactory.CreatePanel(
            root, "UnitActionBar", BinPlacementManager.CloudWhite,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 76f), new Vector2(760f, 54f));

        unitBarHeaderText = CloudUIFactory.CreateText(bar, "Header", "", 14, TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(unitBarHeaderText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(150f, 34f));

        unitAutoBtn = CloudUIFactory.CreateButton(bar, "UnitAutoBtn", "Otonom ✓", ActiveGreen, 13,
            new Vector2(170f, 0f), new Vector2(110f, 38f), () => RTSUnitController.Instance?.ToggleSelectedAutonomous());

        Text shiftLbl = CloudUIFactory.CreateText(bar, "ShiftLbl", "Vardiya:", 13, TextAnchor.MiddleRight, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(shiftLbl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(286f, 0f), new Vector2(60f, 32f));

        string[] fls = { "Z", "1", "2", "3" };
        for (int i = 0; i < 4; i++)
        {
            int fi = i;
            unitFloorBtns[i] = CloudUIFactory.CreateButton(bar, $"UnitFloor_{i}", fls[i], BinPlacementManager.SoftButtonBg, 13,
                new Vector2(354f + i * 40f, 0f), new Vector2(36f, 38f), () => RTSUnitController.Instance?.AssignSelectedToFloor(fi));
        }

        unitAreaBtn = CloudUIFactory.CreateButton(bar, "UnitAreaBtn", "Alan", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(522f, 0f), new Vector2(104f, 38f), () => RTSUnitController.Instance?.ToggleAreaPlaceMode());

        unitCollectBtn = CloudUIFactory.CreateButton(bar, "UnitCollectBtn", "Topla", BinPlacementManager.SoftButtonBg, 13,
            new Vector2(632f, 0f), new Vector2(78f, 38f), () => RTSUnitController.Instance?.ToggleCollectMode());

        CloudUIFactory.CreateButton(bar, "UnitCloseBtn", "✕", BinPlacementManager.SoftButtonBg, 14,
            new Vector2(716f, 0f), new Vector2(34f, 38f), () => RTSUnitController.Instance?.CloseUnitPanel());

        unitActionBarObj = bar.gameObject;
        unitActionBarObj.SetActive(false);
    }

    void BuildBinInspectBar(Transform root)
    {
        RectTransform bar = CloudUIFactory.CreatePanel(
            root, "BinInspectBar", BinPlacementManager.CloudWhite,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 76f), new Vector2(520f, 48f));

        binInspectText = CloudUIFactory.CreateText(bar, "InspectText", "", 14, TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(binInspectText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(-168f, 34f));

        binAttachSensorBtn = CloudUIFactory.CreateButton(bar, "AttachSensorBtn", "Sensör Tak (1)", new Color(0.78f, 0.92f, 0.99f, 1f), 13,
            new Vector2(-12f, 0f), new Vector2(138f, 34f),
            () =>
            {
                RecyclingBin b = RecyclingBin.SelectedBinForInspection;
                if (b != null && SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.ConsumeSmartSensor())
                    b.InstallSmartSensor();
            },
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));

        binInspectBarObj = bar.gameObject;
        binInspectBarObj.SetActive(false);
    }

    WorkshopStation GetWorkshopByIndex(int idx)
    {
        SchoolCoreSystems core = SchoolCoreSystems.Instance;
        if (core == null) return null;
        if (idx == 0) return core.plasticLab;
        if (idx == 1) return core.compostLab;
        return core.roboticsLab;
    }

    void OnWorkshopMainClicked(int idx)
    {
        WorkshopStation ws = GetWorkshopByIndex(idx);
        if (ws == null || SchoolCoreSystems.Instance == null) return;
        if (!ws.isUnlocked)
            SchoolCoreSystems.Instance.TryUnlockWorkshop(ws);
    }

    void OnWorkshopUpgradeClicked(int idx)
    {
        WorkshopStation ws = GetWorkshopByIndex(idx);
        if (ws == null || !ws.isUnlocked) return;
        ws.TryUpgradeLevel();
    }

    void OnBotOrCleanClicked()
    {
        SchoolCoreSystems core = SchoolCoreSystems.Instance;
        WasteStorageDepot depot = WasteStorageDepot.Instance;
        if (core == null || depot == null) return;

        if (SchoolSkillTree.IsUnlocked(SkillId.CleanBotUnlock))
        {
            int curFl = (SchoolFloorFocus.Instance != null && SchoolFloorFocus.Instance.CurrentFloorIndex < 4)
                ? SchoolFloorFocus.Instance.CurrentFloorIndex : 0;
            core.TryBuildAdditionalCleanBot(curFl);
        }
        else if (depot.contaminatedStockKg > 0)
        {
            depot.DisposeContaminatedWasteByFee();
        }
    }

    void RefreshHUD()
    {
        SchoolRTSManager rts = SchoolRTSManager.Instance;
        SchoolCoreSystems core = SchoolCoreSystems.Instance;
        SchoolFloorFocus ff = SchoolFloorFocus.Instance;
        BinPlacementManager bpm = BinPlacementManager.Instance;

        string tutHighlight = (MainMenuAndTutorialUI.Instance != null && MainMenuAndTutorialUI.Instance.IsTutorialActive)
            ? MainMenuAndTutorialUI.Instance.CurrentHighlightKey : "";
        float pulseT = (Mathf.Sin(Time.unscaledTime * 6f) + 1f) * 0.5f;
        Color pulseAmber = new Color(1f, 0.88f, 0.42f, 1f);

        // 1. Saat Kartı
        if (rts != null)
        {
            int hours = Mathf.FloorToInt(rts.CurrentTotalMinutes / 60f);
            int mins = Mathf.FloorToInt(rts.CurrentTotalMinutes % 60f);
            string seasonTag = (SchoolCalendarAndInspector.Instance != null)
                ? SchoolCalendarAndInspector.Instance.GetSeasonShortTurkish()
                : "Yıl";
            clockTitleText.text = $"{seasonTag} • G{rts.currentDay}/{SchoolCalendarAndInspector.TotalYearDays} • {hours:00}:{mins:00} ({rts.CurrentPeriodLabel})";

            if (SchoolProgressionTree.Instance != null && SchoolProgressionTree.Instance.activeResearch != null)
                clockSubtitleText.text = SchoolProgressionTree.Instance.GetActiveResearchShortStatus();
            else if (core != null)
                clockSubtitleText.text = core.GetCalendarStatusLine();
            else
                clockSubtitleText.text = "";

            float ap = (SchoolDataHub.Instance != null) ? SchoolDataHub.Instance.State.adminPower : 25f;
            float tension = (SchoolDataHub.Instance != null) ? SchoolDataHub.Instance.State.campusTension : 10f;
            clockMetricsText.text = $"İdari Güç: {ap:F0} İG   •   Gerilim: %{tension:F0}";
            clockMetricsText.color = tension >= 70f ? AlertCritDot : new Color(0.20f, 0.38f, 0.56f, 1f);

            pauseBtn.SetColor(rts.IsPaused ? PauseAmber : BinPlacementManager.SoftButtonBg);
            speed1Btn.SetColor((!rts.IsPaused && Mathf.Approximately(rts.CurrentTimeScale, 1f)) ? ActiveGreen : BinPlacementManager.SoftButtonBg);
            Color s2Base = (!rts.IsPaused && Mathf.Approximately(rts.CurrentTimeScale, 2f)) ? ActiveGreen : BinPlacementManager.SoftButtonBg;
            Color s3Base = (!rts.IsPaused && Mathf.Approximately(rts.CurrentTimeScale, 3f)) ? ActiveGreen : BinPlacementManager.SoftButtonBg;
            speed2Btn.SetColor(tutHighlight == "speed" ? Color.Lerp(s2Base, pulseAmber, pulseT) : s2Base);
            speed3Btn.SetColor(tutHighlight == "speed" ? Color.Lerp(s3Base, pulseAmber, pulseT) : s3Base);
        }

        if (muteBtn.button != null && SchoolAudioAndJuice.Instance != null)
        {
            bool muted = SchoolAudioAndJuice.Instance.IsMuted;
            muteBtn.SetText(muted ? "Sessiz" : "Ses ✓");
            muteBtn.SetColor(muted ? new Color(0.96f, 0.86f, 0.86f, 1f) : ActiveGreen);
        }

        if (heatmapBtn.button != null && SchoolAtmosphereAndHeatmap.Instance != null)
        {
            bool hm = SchoolAtmosphereAndHeatmap.Instance.IsHeatmapActive;
            heatmapBtn.SetColor(hm ? new Color(0.99f, 0.85f, 0.62f, 1f) : BinPlacementManager.SoftButtonBg);
        }

        // @itiraf okunmamış noktası
        if (itirafUnreadDot != null)
        {
            bool hasUnread = PrincipalDeskAndSocial.Instance != null && PrincipalDeskAndSocial.Instance.UnreadFeedCount > 0;
            if (itirafUnreadDot.gameObject.activeSelf != hasUnread)
                itirafUnreadDot.gameObject.SetActive(hasUnread);
        }

        // Sağ alt Müdür Masası bekleyen rozet
        if (deskNotificationAnchor != null && PrincipalDeskAndSocial.Instance != null)
        {
            var desk = PrincipalDeskAndSocial.Instance;
            bool hasPending = !SchoolSkillTree.IsTreeWindowOpen && desk.activeNotifications.Count > 0;
            if (deskNotificationAnchor.activeSelf != hasPending)
                deskNotificationAnchor.SetActive(hasPending);

            if (hasPending)
            {
                var top = desk.activeNotifications[0];
                deskBadgeBtn.SetText($"Müdür Masası ({desk.activeNotifications.Count})\n{top.title} ({top.remainingDays}g)");
            }
        }

        // 2. Üst Bildirim Bandı
        bool showBanner = !SchoolSkillTree.IsTreeWindowOpen && core != null && core.FinanceReportTimer > 0f && !string.IsNullOrEmpty(core.lastFinanceReport);
        if (bannerPanel.activeSelf != showBanner) bannerPanel.SetActive(showBanner);
        if (showBanner) bannerText.text = core.lastFinanceReport;

        // 3. Kat Seçici & Canlı Uyarı Noktaları
        if (ff != null)
        {
            for (int i = 0; i < 5; i++)
            {
                floorQuickBtns[i].SetColor(ff.CurrentFloorIndex == i ? BinPlacementManager.ActiveTabBg : BinPlacementManager.SoftButtonBg);
                if (i < 4 && floorAlertDots[i] != null)
                {
                    int alert = ff.GetFloorAlertLevel(i);
                    Color dotCol = alert == 2 ? AlertCritDot : (alert == 1 ? AlertWarnDot : AlertNormalDot);
                    if (floorAlertDots[i].color != dotCol) floorAlertDots[i].color = dotCol;
                }
            }
        }

        // 4. Özet Satırı
        float aware = (rts != null) ? rts.studentEcoAwareness : 50f;
        float morale = (core != null) ? core.studentMorale : 78f;
        float acad = (core != null) ? core.academicSuccess : 84f;
        summaryText.text = $"{RecyclingBin.SchoolBudget} TL  •  {RecyclingBin.TotalRecyclingScore} P  •  Bilinç %{aware:F0}  •  Moral %{morale:F0}  •  Akad. %{acad:F0}";

        // 5. Ana Alt Butonlar (Rehber vurgusu dahil)
        binsTabBtn.SetText(BinPlacementManager.ActiveDrawer == BottomDrawerType.Bins ? "İnşa ▲" : "İnşa ▼");
        Color binsBase = (BinPlacementManager.ActiveDrawer == BottomDrawerType.Bins || BinPlacementManager.IsPlacing) ? BinPlacementManager.ActiveTabBg : BinPlacementManager.SoftButtonBg;
        binsTabBtn.SetColor(tutHighlight == "bins" ? Color.Lerp(binsBase, pulseAmber, pulseT) : binsBase);

        workshopsTabBtn.SetText(BinPlacementManager.ActiveDrawer == BottomDrawerType.Workshops ? "Atölyeler ▲" : "Atölyeler ▼");
        workshopsTabBtn.SetColor(BinPlacementManager.ActiveDrawer == BottomDrawerType.Workshops ? BinPlacementManager.ActiveTabBg : BinPlacementManager.SoftButtonBg);

        managementTabBtn.SetText(BinPlacementManager.ActiveDrawer == BottomDrawerType.Management ? "Yönetim ▲" : "Yönetim ▼");
        Color mgmtBase = BinPlacementManager.ActiveDrawer == BottomDrawerType.Management ? BinPlacementManager.ActiveTabBg : BinPlacementManager.SoftButtonBg;
        managementTabBtn.SetColor(tutHighlight == "mgmt" ? Color.Lerp(mgmtBase, pulseAmber, pulseT) : mgmtBase);

        bool hasActiveRd = SchoolProgressionTree.Instance != null && SchoolProgressionTree.Instance.activeResearch != null;
        if (hasActiveRd)
        {
            int rdPct = Mathf.Clamp(Mathf.RoundToInt((SchoolProgressionTree.Instance.activeResearchProgress / SchoolProgressionTree.Instance.activeResearch.researchSeconds) * 100f), 0, 100);
            skillTreeBtn.SetText($"Ar-Ge %{rdPct}");
        }
        else
        {
            skillTreeBtn.SetText("Ar-Ge [K]");
        }
        Color treeBase = SchoolSkillTree.IsTreeWindowOpen
            ? BinPlacementManager.ActiveTabBg
            : (hasActiveRd ? new Color(0.99f, 0.90f, 0.68f, 1f) : new Color(0.84f, 0.94f, 0.88f, 1f));
        skillTreeBtn.SetColor(tutHighlight == "tree" ? Color.Lerp(treeBase, pulseAmber, pulseT) : treeBase);

        bool hideDrawers = SchoolSkillTree.IsTreeWindowOpen;
        bool showBins = !hideDrawers && BinPlacementManager.ActiveDrawer == BottomDrawerType.Bins;
        bool showWs = !hideDrawers && BinPlacementManager.ActiveDrawer == BottomDrawerType.Workshops;
        bool showMgmt = !hideDrawers && BinPlacementManager.ActiveDrawer == BottomDrawerType.Management;

        if (binsDrawerObj.activeSelf != showBins) binsDrawerObj.SetActive(showBins);
        if (workshopsDrawerObj.activeSelf != showWs) workshopsDrawerObj.SetActive(showWs);
        if (managementDrawerObj.activeSelf != showMgmt) managementDrawerObj.SetActive(showMgmt);

        if (showBins && bpm != null) RefreshBinsDrawer(bpm, core);
        if (showWs) RefreshWorkshopsDrawer(core);
        if (showMgmt && bpm != null && core != null) RefreshManagementDrawer(bpm, core);

        // 6. Canvas Birim Aksiyon Barı
        bool showUnitBar = !GameStateManager.IsAnyFullscreenModalOpen && RTSUnitController.IsUnitDrawerOpen && RTSUnitController.Instance != null;
        if (unitActionBarObj != null && unitActionBarObj.activeSelf != showUnitBar)
            unitActionBarObj.SetActive(showUnitBar);
        if (showUnitBar)
        {
            var uc = RTSUnitController.Instance;
            unitBarHeaderText.text = uc.GetSelectionHeaderLabelPublic();
            bool autoOn = uc.IsFirstSelectedAutonomous();
            unitAutoBtn.SetText(autoOn ? "Otonom ✓" : "Otonom ✕");
            unitAutoBtn.SetColor(autoOn ? ActiveGreen : BinPlacementManager.SoftButtonBg);

            int curAssigned = uc.GetFirstSelectedAssignedFloor();
            for (int f = 0; f < 4; f++)
                unitFloorBtns[f].SetColor(curAssigned == f ? BinPlacementManager.ActiveTabBg : BinPlacementManager.SoftButtonBg);

            bool hasArea = uc.AnySelectedUnitHasActiveAreaPublic();
            unitAreaBtn.SetText(hasArea ? "Alan Dolu" : $"Alan ({uc.GetCurrentAreaSizePublic():F0}m)");
            unitAreaBtn.SetColor(uc.CurrentTaskMode == UnitTaskMode.AreaPlace ? BinPlacementManager.ActiveTabBg : BinPlacementManager.SoftButtonBg);
            unitAreaBtn.SetInteractable(!hasArea);

            unitCollectBtn.SetColor(uc.CurrentTaskMode == UnitTaskMode.Collect ? ActiveGreen : BinPlacementManager.SoftButtonBg);
        }

        // 7. Canvas Kutu İnceleme Barı
        RecyclingBin selBin = RecyclingBin.SelectedBinForInspection;
        bool showBinBar = !GameStateManager.IsAnyFullscreenModalOpen
            && !BinPlacementManager.IsAnyManagementDrawerOpen()
            && !RTSUnitController.IsUnitDrawerOpen
            && selBin != null && !selBin.isGeneralDumpster;
        if (binInspectBarObj != null && binInspectBarObj.activeSelf != showBinBar)
            binInspectBarObj.SetActive(showBinBar);
        if (showBinBar)
        {
            float shownPct = selBin.hasSmartSensor ? selBin.ActualPercentage : selBin.lastReportedPercentage;
            string sensorTag = selBin.hasSmartSensor ? "[Sensörlü Canlı]" : "[Son Bilinen]";
            string contamTag = (selBin.hasSmartSensor && selBin.isContaminated) ? " • KİRLİ!" : "";
            binInspectText.text = $"{selBin.name}  •  {sensorTag} %{shownPct:F0}{contamTag}";

            bool canAttach = !selBin.hasSmartSensor && core != null && core.smartSensorStock > 0;
            binAttachSensorBtn.button.gameObject.SetActive(canAttach);
        }
    }

    void RefreshBinsDrawer(BinPlacementManager bpm, SchoolCoreSystems core)
    {
        int freeStock = (core != null) ? core.freeProducedBins : 0;
        int effBinCost = bpm.GetEffectiveBuildCost(0);
        string priceTag = (freeStock > 0) ? $"0TL[{freeStock}]" : $"{effBinCost}TL";

        for (int i = 0; i < 4; i++)
        {
            Color c = (bpm.SelectedBuildIndex == i)
                ? Color.Lerp(bpm.BinColors[i], Color.white, 0.35f)
                : Color.Lerp(bpm.BinColors[i], Color.white, 0.75f);
            binBuildBtns[i].SetText($"{bpm.BinNames[i]} ({priceTag})");
            binBuildBtns[i].SetColor(c);
        }

        bool waterUnlocked = SchoolSkillTree.IsUnlocked(SkillId.WaterDispenserUnlock);
        waterBtn.SetText(waterUnlocked ? $"Su Sebili ({bpm.waterDispenserCost})" : "Su Sebili [K]");
        waterBtn.SetColor(!waterUnlocked ? new Color(0.90f, 0.91f, 0.93f, 1f) : (bpm.SelectedBuildIndex == 4 ? BinPlacementManager.ActiveTabBg : new Color(0.84f, 0.95f, 1f, 1f)));

        bool vendUnlocked = SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract);
        vendingBtn.SetText(vendUnlocked ? $"Eko-Otomat ({bpm.ecoVendingCost})" : "Eko-Otomat [K]");
        vendingBtn.SetColor(!vendUnlocked ? new Color(0.90f, 0.91f, 0.93f, 1f) : (bpm.SelectedBuildIndex == 5 ? BinPlacementManager.ActiveTabBg : new Color(0.82f, 0.96f, 0.86f, 1f)));

        removeBtn.SetColor(bpm.IsRemoveMode ? new Color(0.98f, 0.72f, 0.72f, 1f) : new Color(0.96f, 0.88f, 0.88f, 1f));
    }

    void RefreshWorkshopsDrawer(SchoolCoreSystems core)
    {
        WasteStorageDepot depot = WasteStorageDepot.Instance;
        if (depot == null || core == null) return;

        depotStockText.text = $"Depo: Plst {depot.GetStock(WasteType.Plastic)}Kg • Kğt {depot.GetStock(WasteType.Paper)}Kg • Cam {depot.GetStock(WasteType.Glass)}Kg • Org {depot.GetStock(WasteType.Organic)}Kg  |  Sensör: {core.smartSensorStock} • Kutu: {core.freeProducedBins} • Bot: {CleanBotAgent.AllBots.Count}";

        int rawRate = WasteStorageDepot.GetRawSaleRatePerKg();
        bool hasCleanStock = depot.TotalCleanStock > 0;
        rawSellBtn.button.gameObject.SetActive(hasCleanStock);
        if (hasCleanStock)
            rawSellBtn.SetText($"Ham Sat (+{depot.TotalCleanStock * rawRate})");

        if (SchoolSkillTree.IsUnlocked(SkillId.CleanBotUnlock))
        {
            botOrCleanBtn.button.gameObject.SetActive(true);
            botOrCleanBtn.SetText("+ 7444-Bot (140 TL)");
            botOrCleanBtn.SetColor(new Color(0.80f, 0.95f, 0.98f, 1f));
        }
        else if (depot.contaminatedStockKg > 0)
        {
            botOrCleanBtn.button.gameObject.SetActive(true);
            botOrCleanBtn.SetText($"Kirli Sil ({depot.contaminatedStockKg}Kg)");
            botOrCleanBtn.SetColor(new Color(0.98f, 0.80f, 0.80f, 1f));
        }
        else
        {
            botOrCleanBtn.button.gameObject.SetActive(false);
        }

        string[] shortNames = { "Plastik 3D", "Kompost", "Robot Lab" };
        for (int i = 0; i < 3; i++)
        {
            WorkshopStation ws = GetWorkshopByIndex(i);
            if (ws == null) continue;

            if (!ws.isUnlocked)
            {
                wsMainBtns[i].SetText($"{shortNames[i]} Kur ({ws.buildCost} TL)");
                wsMainBtns[i].SetColor(BinPlacementManager.SoftButtonBg);
                wsUpgradeBtns[i].button.gameObject.SetActive(false);
                continue;
            }

            if (ws.isBroken)
            {
                wsMainBtns[i].SetText($"{shortNames[i]} Sv.{ws.stationLevel}: ARIZALI!");
                wsMainBtns[i].SetColor(new Color(0.99f, 0.76f, 0.76f, 1f));
            }
            else
            {
                int pct = Mathf.Clamp(Mathf.RoundToInt((ws.currentProgress / ws.cycleDuration) * 100f), 0, 100);
                string state = ws.HasRequiredInputs() ? $"%{pct}" : "Stok Yok";
                wsMainBtns[i].SetText($"{shortNames[i]} Sv.{ws.stationLevel} • {state}");
                wsMainBtns[i].SetColor(new Color(0.84f, 0.94f, 0.86f, 1f));
            }

            bool canUpg = ws.stationLevel < 3;
            wsUpgradeBtns[i].button.gameObject.SetActive(canUpg);
            if (canUpg)
            {
                int upgCost = ws.GetNextUpgradeCost();
                wsUpgradeBtns[i].SetText($"Sv.{ws.stationLevel + 1}\n({upgCost})");
                wsUpgradeBtns[i].SetColor(RecyclingBin.SchoolBudget >= upgCost ? new Color(0.82f, 0.91f, 0.99f, 1f) : BinPlacementManager.SoftButtonBg);
            }
        }
    }

    void RefreshManagementDrawer(BinPlacementManager bpm, SchoolCoreSystems core)
    {
        int sub = bpm.ManagementSubTab;
        for (int i = 0; i < 4; i++)
            mgmtSubTabBtns[i].SetColor(sub == i ? BinPlacementManager.ActiveTabBg : BinPlacementManager.SoftButtonBg);

        mgmtSubTab0.SetActive(sub == 0);
        mgmtSubTab1.SetActive(sub == 1);
        mgmtSubTab2.SetActive(sub == 2);
        mgmtSubTab3.SetActive(sub == 3);

        if (sub == 0)
        {
            int jCount = core.CountUnitsByRole(UnitRole.Janitor);
            int eCount = core.CountUnitsByRole(UnitRole.EcoClubStudent);
            int tCount = core.CountUnitsByRole(UnitRole.TechClubStudent);

            hireJanitorBtn.SetText($"Hademe CV & Kadro Yönetimi [{jCount}]");
            hireEcoBtn.SetText($"+ Çevre Kulübü ({core.ecoClubEquipCost} TL | 0 Maaş) [{eCount}]");
            hireTechBtn.SetText($"+ Teknik Kulüp ({core.techClubEquipCost} TL | Ar-Ge+) [{tCount}]");
        }
        else if (sub == 1)
        {
            settingCanteenBtn.SetText($"Kantin: {core.GetCanteenPolicyLabel()}");
            settingDisciplineBtn.SetText($"Disiplin: {core.GetDisciplineLabel()}");
            settingBellBtn.SetText($"Zil: {core.GetBellRhythmLabel()}");
            settingBudgetBtn.SetText($"Bütçe: {core.GetBudgetProfileLabel()}");
        }
        else if (sub == 2)
        {
            policyPortionBtn.SetText(core.portionPlanningActive ? "Porsiyon Planı ✓" : "Porsiyon Planı (120)");
            policyPortionBtn.SetColor(core.portionPlanningActive ? new Color(0.80f, 0.94f, 0.83f, 1f) : BinPlacementManager.SoftButtonBg);

            policyChuteBtn.SetText(core.wasteChuteInstalled ? "Kat Şutları ✓" : "Kat Şutu Kur (200)");
            policyChuteBtn.SetColor(core.wasteChuteInstalled ? new Color(0.80f, 0.94f, 0.83f, 1f) : BinPlacementManager.SoftButtonBg);

            policyBigBinsBtn.SetText(core.upgradedBinCapacity ? "Büyük Kutular ✓" : "Büyük Kutu (170)");
            policyBigBinsBtn.SetColor(core.upgradedBinCapacity ? new Color(0.80f, 0.94f, 0.83f, 1f) : BinPlacementManager.SoftButtonBg);
        }
        else
        {
            megaEarlyBellBtn.SetText(core.earlyBellCooldown > 0f ? $"Erken Zil ({Mathf.CeilToInt(core.earlyBellCooldown)}sn)" : "Erken Ders Zili (Teneffüs Bitir)");
            megaEarlyBellBtn.SetColor(core.earlyBellCooldown > 0f ? BinPlacementManager.SoftButtonBg : new Color(0.99f, 0.87f, 0.78f, 1f));

            megaMobilizeBtn.SetText(core.mobilizationTimer > 0f
                ? $"Seferberlik Aktif! ({Mathf.CeilToInt(core.mobilizationTimer)}sn)"
                : (core.mobilizationCooldown > 0f ? $"Seferberlik ({Mathf.CeilToInt(core.mobilizationCooldown)}sn)" : "Temizlik Seferberliği (1.85x Hız)"));
            megaMobilizeBtn.SetColor(core.mobilizationTimer > 0f ? new Color(0.78f, 0.94f, 0.82f, 1f) : BinPlacementManager.SoftButtonBg);

            megaMusicBtn.SetText(core.musicBroadcastCooldown > 0f
                ? $"Müzik Yayını ({Mathf.CeilToInt(core.musicBroadcastCooldown)}sn)"
                : "Teneffüs Müziği (40 TL | +14 Moral)");
        }
    }
}
