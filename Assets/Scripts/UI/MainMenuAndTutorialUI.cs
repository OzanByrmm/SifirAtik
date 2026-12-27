using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuAndTutorialUI : MonoBehaviour
{
    public static MainMenuAndTutorialUI Instance { get; private set; }
    public static bool IsMainMenuOpen { get; private set; } = true;

    public bool IsTutorialActive { get; private set; } = false;
    public string CurrentHighlightKey { get; private set; } = "";

    private Canvas menuCanvas;
    private GameObject menuOverlayObj;
    private GameObject helpPanelObj;
    private CloudButtonRef continueBtn;

    private Canvas tutorialCanvas;
    private GameObject tutorialCardObj;
    private Text tutProgressText;
    private Text tutTitleText;
    private Text tutBodyText;
    private Image tutProgressFill;
    private CloudButtonRef tutNextBtn;

    private int tutorialStep = 0;
    private int startFloorIndex = 0;
    private const int TOTAL_STEPS = 6;
    private float pollTimer = 0f;

    public static void ResetStaticState()
    {
        IsMainMenuOpen = true;
    }

    void Awake()
    {
        Instance = this;
        IsMainMenuOpen = true;
    }

    void Start()
    {
        CloudUIFactory.EnsureEventSystem();
        BuildMainMenuCanvas();
        BuildTutorialCanvas();
        EnterMainMenuState();
    }

    void Update()
    {
        if (!IsTutorialActive) return;

        pollTimer += Time.unscaledDeltaTime;
        if (pollTimer < 0.15f) return;
        pollTimer = 0f;

        EvaluateTutorialStepCompletion();
        RefreshTutorialCard();
    }

    bool SaveFileExists()
    {
        if (SchoolDataHub.Instance != null)
            return File.Exists(SchoolDataHub.Instance.SaveFilePath);
        string fallback = Path.Combine(Application.persistentDataPath, "sifir_atik_save.json");
        return File.Exists(fallback);
    }

    void EnterMainMenuState()
    {
        IsMainMenuOpen = true;
        IsTutorialActive = false;
        CurrentHighlightKey = "";

        if (SchoolRTSManager.Instance != null)
            SchoolRTSManager.Instance.SetGameSpeed(0f);
        else
            Time.timeScale = 0f;

        if (SchoolFloorFocus.Instance != null)
            SchoolFloorFocus.Instance.SetActiveFloor(4);

        RTSCameraController camCtrl = FindAnyObjectByType<RTSCameraController>();
        if (camCtrl != null)
            camCtrl.isMenuOrbitMode = true;

        CloudHUDController.Instance?.SetHudVisible(false);

        if (menuOverlayObj != null) menuOverlayObj.SetActive(true);
        if (helpPanelObj != null) helpPanelObj.SetActive(false);
        if (tutorialCardObj != null) tutorialCardObj.SetActive(false);

        bool hasSave = SaveFileExists();
        continueBtn.SetInteractable(hasSave);
        continueBtn.SetText(hasSave ? "KAYITTAN DEVAM ET" : "KAYIT BULUNAMADI");
        continueBtn.SetColor(hasSave ? new Color(0.99f, 0.93f, 0.78f, 1f) : new Color(0.90f, 0.91f, 0.93f, 1f));
    }

    void BeginGameplay(bool startTutorial, bool loadSave)
    {
        SchoolAudioAndJuice.Instance?.PlayUIClick();

        IsMainMenuOpen = false;
        if (menuOverlayObj != null) menuOverlayObj.SetActive(false);
        if (helpPanelObj != null) helpPanelObj.SetActive(false);

        RTSCameraController camCtrl = FindAnyObjectByType<RTSCameraController>();
        if (camCtrl != null)
            camCtrl.isMenuOrbitMode = false;

        if (SchoolFloorFocus.Instance != null)
            SchoolFloorFocus.Instance.SetActiveFloor(0);

        CloudHUDController.Instance?.SetHudVisible(true);

        if (loadSave && SchoolDataHub.Instance != null)
        {
            SchoolDataHub.Instance.LoadFromJsonFile();
        }

        if (SchoolRTSManager.Instance != null)
            SchoolRTSManager.Instance.SetGameSpeed(1f);
        else
            Time.timeScale = 1f;

        if (startTutorial)
        {
            tutorialStep = 0;
            startFloorIndex = (SchoolFloorFocus.Instance != null) ? SchoolFloorFocus.Instance.CurrentFloorIndex : 0;
            IsTutorialActive = true;
            if (tutorialCardObj != null) tutorialCardObj.SetActive(true);
            RefreshTutorialCard();
        }
        else
        {
            IsTutorialActive = false;
            CurrentHighlightKey = "";
            if (tutorialCardObj != null) tutorialCardObj.SetActive(false);
        }
    }

    void BuildMainMenuCanvas()
    {
        menuCanvas = CloudUIFactory.CreateRootCanvas("SifirAtik_MainMenu", 40);
        Transform root = menuCanvas.transform;

        // Hafif yarı-saydam arka plan (3D dönen okul net görünsün!)
        RectTransform dim = CloudUIFactory.CreatePanel(
            root, "MenuBackdrop", new Color(0.08f, 0.12f, 0.18f, 0.34f),
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);
        menuOverlayObj = dim.gameObject;

        // Ortadaki Ana Menü Kartı (480x560)
        RectTransform card = CloudUIFactory.CreatePanel(
            dim, "MainMenuCard", new Color(0.976f, 0.980f, 0.988f, 0.95f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(480f, 560f), true);

        // Üst Rozet (Pill)
        RectTransform pill = CloudUIFactory.CreatePanel(
            card, "ProjectPill", new Color(0.84f, 0.94f, 0.88f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -34f), new Vector2(360f, 30f), false);
        Text pillTxt = CloudUIFactory.CreateText(pill, "PillTxt", "TÜBİTAK 2204-A • SÜRDÜRÜLEBİLİR KAMPÜS", 12,
            TextAnchor.MiddleCenter, new Color(0.11f, 0.38f, 0.22f, 1f), FontStyle.Bold);
        CloudUIFactory.SetRect(pillTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // Büyük Başlık
        Text title = CloudUIFactory.CreateText(card, "GameTitle", "SIFIR ATIK OKULU", 34,
            TextAnchor.MiddleCenter, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -84f), new Vector2(-40f, 48f));

        Text sub = CloudUIFactory.CreateText(card, "Subtitle", "4 Katlı Okul Yönetimi • Geri Dönüşüm • Ar-Ge", 14,
            TextAnchor.MiddleCenter, new Color(0.32f, 0.38f, 0.46f, 1f));
        CloudUIFactory.SetRect(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -132f), new Vector2(-48f, 24f));

        // 5 Buton
        float btnW = 392f;
        float btnH = 54f;
        float startY = -190f;
        float stepY = 66f;

        CloudUIFactory.CreateButton(card, "StartTutorialBtn", "YENİ OKUL YILI (REHBERLİ)",
            new Color(0.76f, 0.93f, 0.80f, 1f), 15, new Vector2(0f, startY), new Vector2(btnW, btnH),
            () => BeginGameplay(true, false), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

        CloudUIFactory.CreateButton(card, "QuickStartBtn", "HIZLI BAŞLA (REHBERSİZ)",
            new Color(0.84f, 0.91f, 0.99f, 1f), 15, new Vector2(0f, startY - stepY), new Vector2(btnW, btnH),
            () => BeginGameplay(false, false), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

        continueBtn = CloudUIFactory.CreateButton(card, "ContinueSaveBtn", "KAYITTAN DEVAM ET",
            new Color(0.99f, 0.93f, 0.78f, 1f), 15, new Vector2(0f, startY - stepY * 2f), new Vector2(btnW, btnH),
            () => BeginGameplay(false, true), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

        CloudUIFactory.CreateButton(card, "HelpBtn", "KONTROLLER & İPUÇLARI",
            BinPlacementManager.SoftButtonBg, 14, new Vector2(0f, startY - stepY * 3f), new Vector2(btnW, 48f),
            () =>
            {
                SchoolAudioAndJuice.Instance?.PlayUIClick();
                if (helpPanelObj != null) helpPanelObj.SetActive(!helpPanelObj.activeSelf);
            }, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

        CloudUIFactory.CreateButton(card, "QuitBtn", "OYUNDAN ÇIK",
            new Color(0.97f, 0.87f, 0.87f, 1f), 14, new Vector2(0f, startY - stepY * 4f + 6f), new Vector2(btnW, 46f),
            () =>
            {
                SchoolAudioAndJuice.Instance?.PlayUIClick();
                Application.Quit();
            }, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

        // Satır İçi Kontroller & İpuçları Kartı
        RectTransform help = CloudUIFactory.CreatePanel(
            dim, "HelpCard", new Color(0.985f, 0.988f, 0.995f, 0.98f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 0f), new Vector2(520f, 380f), true);

        CloudUIFactory.CreateHeaderStrip(help, "KONTROLLER & İPUÇLARI",
            new Color(0.16f, 0.22f, 0.30f, 1f), Color.white, 34f);

        Text helpTxt = CloudUIFactory.CreateText(help, "HelpBody",
            "• Kamera Hareketi: WASD veya Ok tuşları (Shift hızlı)\n" +
            "• Döndürme / Yakınlaşma: Q / E veya Orta Fare • Scroll\n" +
            "• Zaman Duraklat / Başlat: Space • Sağ üstten 1x / 2x / 3x\n" +
            "• Kutu Yerleştirme: İnşa ▼ veya 1 / 2 / 3 / 4 • Döndür: R • Sil: X\n" +
            "• Birim Yönetimi: Birime sol tıkla, vardiya katı veya görev ver\n" +
            "• Ar-Ge Ağacı: [K]  •  Isı Haritası: [H]  •  Kat Geçişi: Alt bar\n\n" +
            "İpucu: 32 günlük eğitim yılı sonunda Müfettiş denetimi yapılır.\n" +
            "Kutu doluluklarını takip edin, atölyeleri açıp geliri artırın!",
            14, TextAnchor.UpperLeft, BinPlacementManager.DarkSlateText);
        CloudUIFactory.SetRect(helpTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -52f), new Vector2(-44f, 250f));

        CloudUIFactory.CreateButton(help, "CloseHelpBtn", "Anladım, Kapat",
            new Color(0.84f, 0.94f, 0.88f, 1f), 14, new Vector2(0f, 24f), new Vector2(180f, 40f),
            () => helpPanelObj.SetActive(false), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        helpPanelObj = help.gameObject;
        helpPanelObj.SetActive(false);
    }

    void BuildTutorialCanvas()
    {
        tutorialCanvas = CloudUIFactory.CreateRootCanvas("SifirAtik_TutorialUI", 15);
        Transform root = tutorialCanvas.transform;

        RectTransform card = CloudUIFactory.CreatePanel(
            root, "TutorialCard", BinPlacementManager.CloudWhite,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -16f), new Vector2(360f, 218f), true);

        CloudUIFactory.CreateHeaderStrip(card, "İLK GÜN REHBERİ",
            new Color(0.16f, 0.42f, 0.28f, 1f), Color.white, 28f);

        tutProgressText = CloudUIFactory.CreateText(card, "TutProgress", "Adım 1 / 6", 12,
            TextAnchor.MiddleLeft, new Color(0.24f, 0.44f, 0.32f, 1f), FontStyle.Bold);
        CloudUIFactory.SetRect(tutProgressText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(16f, -34f), new Vector2(110f, 20f));

        // İlerleme çubuğu
        RectTransform barBg = CloudUIFactory.CreatePanel(
            card, "ProgressBg", new Color(0.86f, 0.90f, 0.88f, 1f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(110f, -39f), new Vector2(-126f, 10f), false);

        GameObject fillObj = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(barBg, false);
        tutProgressFill = fillObj.GetComponent<Image>();
        tutProgressFill.sprite = CloudUIFactory.GetRoundedSprite();
        tutProgressFill.type = Image.Type.Sliced;
        tutProgressFill.color = new Color(0.22f, 0.72f, 0.40f, 1f);
        RectTransform frt = tutProgressFill.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = new Vector2(0.16f, 1f);
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;

        tutTitleText = CloudUIFactory.CreateText(card, "TutTitle", "", 15,
            TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(tutTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -60f), new Vector2(-32f, 24f));

        tutBodyText = CloudUIFactory.CreateText(card, "TutBody", "", 13,
            TextAnchor.UpperLeft, new Color(0.24f, 0.28f, 0.34f, 1f));
        CloudUIFactory.SetRect(tutBodyText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -88f), new Vector2(-32f, 70f));

        CloudUIFactory.CreateButton(card, "SkipTutBtn", "Rehberi Atla",
            BinPlacementManager.SoftButtonBg, 12, new Vector2(16f, 12f), new Vector2(118f, 34f),
            SkipTutorial, new Vector2(0f, 0f), new Vector2(0f, 0f));

        tutNextBtn = CloudUIFactory.CreateButton(card, "NextTutBtn", "Devam ▶",
            new Color(0.76f, 0.93f, 0.80f, 1f), 13, new Vector2(-16f, 12f), new Vector2(196f, 34f),
            OnTutorialNextClicked, new Vector2(1f, 0f), new Vector2(1f, 0f));

        tutorialCardObj = card.gameObject;
        tutorialCardObj.SetActive(false);
    }

    int CountPlacedNonDumpsterBins()
    {
        int count = 0;
        for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
        {
            if (RecyclingBin.AllBins[i] != null && !RecyclingBin.AllBins[i].isGeneralDumpster)
                count++;
        }
        return count;
    }

    void EvaluateTutorialStepCompletion()
    {
        switch (tutorialStep)
        {
            case 0:
                if (SchoolFloorFocus.Instance != null && SchoolFloorFocus.Instance.CurrentFloorIndex != startFloorIndex)
                    AdvanceTutorialStep();
                break;
            case 1:
                if (CountPlacedNonDumpsterBins() >= 2)
                    AdvanceTutorialStep();
                break;
            case 2:
                if (RTSUnitController.HasEverSelectedUnit || CloudOverlayPanels.HasOpenedCvModal)
                    AdvanceTutorialStep();
                break;
            case 3:
                if (SchoolRTSManager.Instance != null && !SchoolRTSManager.Instance.IsPaused && SchoolRTSManager.Instance.CurrentTimeScale >= 1.9f)
                    AdvanceTutorialStep();
                break;
            case 4:
                bool treeOpen = SchoolSkillTree.IsTreeWindowOpen
                    || (ProgressionTreeCanvasUI.Instance != null && ProgressionTreeCanvasUI.Instance.IsOpen);
                bool hasRd = SchoolProgressionTree.Instance != null
                    && (SchoolProgressionTree.Instance.activeResearch != null || SchoolProgressionTree.Instance.GetUnlockedNodeIds().Count > 0);
                if (treeOpen || hasRd)
                    AdvanceTutorialStep();
                break;
        }
    }

    void AdvanceTutorialStep()
    {
        if (tutorialStep >= TOTAL_STEPS - 1) return;
        tutorialStep++;
        SchoolAudioAndJuice.Instance?.PlayNotificationPing();
        RefreshTutorialCard();
    }

    void OnTutorialNextClicked()
    {
        if (tutorialStep < TOTAL_STEPS - 1)
        {
            SchoolAudioAndJuice.Instance?.PlayUIClick();
            AdvanceTutorialStep();
        }
        else
        {
            RecyclingBin.SchoolBudget += 50;
            SchoolAudioAndJuice.Instance?.PlayCashRegister();
            SchoolCoreSystems.Instance?.ShowBanner("İlk Gün Rehberi tamamlandı! Başlangıç bonusu: +50 TL");
            IsTutorialActive = false;
            CurrentHighlightKey = "";
            if (tutorialCardObj != null) tutorialCardObj.SetActive(false);
        }
    }

    void SkipTutorial()
    {
        SchoolAudioAndJuice.Instance?.PlayUIClick();
        IsTutorialActive = false;
        CurrentHighlightKey = "";
        if (tutorialCardObj != null) tutorialCardObj.SetActive(false);
    }

    void RefreshTutorialCard()
    {
        if (!IsTutorialActive || tutorialCardObj == null) return;

        bool hideTemp = GameStateManager.IsAnyFullscreenModalOpen && tutorialStep != 4;
        if (tutorialCardObj.activeSelf == hideTemp)
            tutorialCardObj.SetActive(!hideTemp);

        tutProgressText.text = $"Adım {tutorialStep + 1} / {TOTAL_STEPS}";
        float fill = (float)(tutorialStep + 1) / TOTAL_STEPS;
        tutProgressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);

        switch (tutorialStep)
        {
            case 0:
                CurrentHighlightKey = "";
                tutTitleText.text = "1. Katları Keşfet";
                tutBodyText.text = "Alt bardan farklı bir kata (1.Kat, 2.Kat, Dış) tıklayarak okulu incele.\nİstersen 'Devam ▶' ile sonraki adıma geç.";
                tutNextBtn.SetText("Devam ▶");
                break;
            case 1:
                CurrentHighlightKey = "bins";
                int bins = CountPlacedNonDumpsterBins();
                tutTitleText.text = $"2. Geri Dönüşüm Kutusu Kur ({bins}/2)";
                tutBodyText.text = "Aşağıdaki sarı parlayan 'İnşa ▼' butonundan Plastik, Kağıt, Cam veya Organik kutusu seçip yere bırak.";
                tutNextBtn.SetText("Devam ▶");
                break;
            case 2:
                CurrentHighlightKey = "mgmt";
                tutTitleText.text = "3. Ekibini Tanı";
                tutBodyText.text = "Sahnedeki bir hademe/öğrenciye tıkla ya da 'Yönetim ▼ → Ekip & CV' menüsünden kadroyu gör.";
                tutNextBtn.SetText("Devam ▶");
                break;
            case 3:
                CurrentHighlightKey = "speed";
                tutTitleText.text = "4. Zamanı Hızlandır";
                tutBodyText.text = "Sağ üst saat kartındaki '2x' veya '3x' tuşlarıyla ders ve teneffüs akışını hızlandır.";
                tutNextBtn.SetText("Devam ▶");
                break;
            case 4:
                CurrentHighlightKey = "tree";
                tutTitleText.text = "5. Ar-Ge Ağacını Aç [K]";
                tutBodyText.text = "Alt bardan 'Ar-Ge [K]' butonuna veya klavyeden K tuşuna basarak teknoloji dallarına göz at.";
                tutNextBtn.SetText("Devam ▶");
                break;
            default:
                CurrentHighlightKey = "";
                tutTitleText.text = "6. İlk Gün Hazır!";
                tutBodyText.text = "Harika! Temel kontrolleri öğrendin.\n32 günlük okul yılını başarıyla tamamla ve +50 TL bonusunu kap!";
                tutNextBtn.SetText("Başla! (+50 TL)");
                break;
        }
    }
}
