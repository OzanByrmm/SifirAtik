using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CloudOverlayPanels : MonoBehaviour
{
    public static CloudOverlayPanels Instance { get; private set; }

    private Canvas overlayCanvas;

    // 1. Olay Karar Penceresi (Müdür Masası)
    private GameObject eventModalObj;
    private Text eventSenderText;
    private Text eventTitleText;
    private Text eventBodyText;
    private readonly CloudButtonRef[] eventChoiceBtns = new CloudButtonRef[3];
    private CloudButtonRef eventCloseLaterBtn;

    // 2. Hademe CV Havuzu Penceresi
    public static bool HasOpenedCvModal = false;
    private GameObject cvModalObj;
    private bool cvModalOpen = false;
    private readonly Text[] cvCardTitle = new Text[3];
    private readonly Text[] cvCardBody = new Text[3];
    private readonly CloudButtonRef[] cvHireBtns = new CloudButtonRef[3];
    private readonly GameObject[] cvRosterRowObjs = new GameObject[5];
    private readonly Text[] cvRosterRowTexts = new Text[5];
    private readonly CloudButtonRef[] cvRosterFireBtns = new CloudButtonRef[5];
    private readonly SelectableUnit[] cvRosterRowUnits = new SelectableUnit[5];
    private Text cvRosterEmptyText;

    // 3. Sağ Yan Panel: @okul_itiraf | Müfettiş | Hocalar | Lig & Menü
    private GameObject sidePanelObj;
    private bool sidePanelOpen = false;
    private int sideTab = 0; // 0: @okul_itiraf, 1: Müfettiş, 2: Hocalar, 3: Lig & Menü
    private readonly CloudButtonRef[] sideTabBtns = new CloudButtonRef[4];
    private GameObject sideFeedContainer;
    private GameObject sideInspectorContainer;
    private GameObject sideTeacherContainer;
    private GameObject sideLeagueContainer;
    private readonly CloudButtonRef[] feedPostBtns = new CloudButtonRef[7];
    private Text inspectorScoreText;
    private Text inspectorTrait1Text;
    private Text inspectorTrait2Text;
    private Text inspectorMilestonesText;
    private readonly Text[] teacherRowTexts = new Text[4];
    private Text leagueMenuText;
    private Text leagueStandingsText;

    // 4. Yıl Sonu Müfettiş Karnesi Modalı
    private GameObject yearEndModalObj;
    private Text yearEndTitleText;
    private Text yearEndScoreText;
    private Text yearEndDetailsText;
    private Text yearEndVerdictText;

    private float refreshTimer = 0f;

    public bool IsAnyBlockingModalOpen =>
        (eventModalObj != null && eventModalObj.activeSelf)
        || (cvModalObj != null && cvModalObj.activeSelf)
        || (yearEndModalObj != null && yearEndModalObj.activeSelf);

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        CloudUIFactory.EnsureEventSystem();
        overlayCanvas = CloudUIFactory.CreateRootCanvas("SifirAtik_OverlayPanels", 20);
        Transform root = overlayCanvas.transform;

        BuildEventModal(root);
        BuildCvModal(root);
        BuildSideFeedPanel(root);
        BuildYearEndModal(root);
    }

    void Update()
    {
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer >= 0.15f)
        {
            refreshTimer = 0f;
            RefreshAllOverlays();
        }
    }

    public void ToggleCvModal()
    {
        cvModalOpen = !cvModalOpen;
        if (cvModalOpen)
        {
            HasOpenedCvModal = true;
            if (ProgressionTreeCanvasUI.Instance != null && ProgressionTreeCanvasUI.Instance.IsOpen)
                ProgressionTreeCanvasUI.Instance.SetOpen(false);
            else
                SchoolSkillTree.IsTreeWindowOpen = false;
        }
        RefreshAllOverlays();
    }

    public void ToggleSideFeedPanel()
    {
        sidePanelOpen = !sidePanelOpen;
        if (sidePanelOpen && sideTab == 0)
            PrincipalDeskAndSocial.Instance?.MarkFeedAsRead();
        RefreshAllOverlays();
    }

    public void SetSideTab(int tab)
    {
        sideTab = Mathf.Clamp(tab, 0, 3);
        if (sideTab == 0)
            PrincipalDeskAndSocial.Instance?.MarkFeedAsRead();
        RefreshAllOverlays();
    }

    public void ShowYearEndReportModal(YearEndReportData report)
    {
        if (yearEndModalObj == null || report == null) return;
        yearEndModalObj.SetActive(true);
        yearEndTitleText.text = $"YIL SONU DENETİM KARNESİ — {report.schoolTitle}";
        yearEndScoreText.text = $"{report.finalScore} / 100  {(report.passed ? "(BAŞARILI!)" : "(GELİŞTİRİLMELİ)")}";

        var cal = SchoolCalendarAndInspector.Instance;
        string t1Name = cal != null ? SchoolCalendarAndInspector.GetTraitInfo(cal.PrimaryTrait).displayName : "-";
        string t2Name = cal != null ? SchoolCalendarAndInspector.GetTraitInfo(cal.SecondaryTrait).displayName : "-";
        string t1Sign = report.trait1Bonus >= 0 ? "+" : "";
        string t2Sign = report.trait2Bonus >= 0 ? "+" : "";

        yearEndDetailsText.text =
            $"• Temizlik & Düzen: {report.baseCleanlinessScore} / 35\n" +
            $"• Bütçe & Verimlilik: {report.budgetAndEfficiencyScore} / 20\n" +
            $"• Bilinç, Moral & Akademik: {report.cultureAndMoraleScore} / 25\n" +
            $"• Müfettiş Özelliği 1 ({t1Name}): {t1Sign}{report.trait1Bonus}\n" +
            $"• Müfettiş Özelliği 2 ({t2Name}): {t2Sign}{report.trait2Bonus}";

        yearEndVerdictText.text = report.inspectorVerdict;
    }

    void BuildEventModal(Transform root)
    {
        RectTransform p = CloudUIFactory.CreatePanel(
            root, "EventDecisionModal", BinPlacementManager.CloudWhite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 30f), new Vector2(620f, 360f));

        eventSenderText = CloudUIFactory.CreateText(p, "Sender", "MÜDÜR MASASI", 13, TextAnchor.MiddleLeft, new Color(0.28f, 0.42f, 0.62f, 1f), FontStyle.Bold);
        CloudUIFactory.SetRect(eventSenderText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(-40f, 22f));

        eventTitleText = CloudUIFactory.CreateText(p, "Title", "", 20, TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(eventTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(-40f, 30f));

        eventBodyText = CloudUIFactory.CreateText(p, "Body", "", 15, TextAnchor.UpperLeft, new Color(0.22f, 0.26f, 0.32f, 1f));
        CloudUIFactory.SetRect(eventBodyText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(-40f, 92f));

        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            eventChoiceBtns[i] = CloudUIFactory.CreateButton(p, $"Choice_{i}", "", BinPlacementManager.SoftButtonBg, 14,
                new Vector2(20f, 118f - i * 48f), new Vector2(580f, 40f),
                () =>
                {
                    var desk = PrincipalDeskAndSocial.Instance;
                    if (desk != null && desk.CurrentlyOpenModal != null)
                        desk.ResolveNotification(desk.CurrentlyOpenModal, idx);
                },
                new Vector2(0f, 0f), new Vector2(0f, 0f));
        }

        eventCloseLaterBtn = CloudUIFactory.CreateButton(p, "CloseLater", "Sonra Bak", new Color(0.92f, 0.93f, 0.95f, 1f), 12,
            new Vector2(-18f, -14f), new Vector2(96f, 28f),
            () => PrincipalDeskAndSocial.Instance?.CloseNotificationModalWithoutResolving(),
            new Vector2(1f, 1f), new Vector2(1f, 1f));

        eventModalObj = p.gameObject;
        eventModalObj.SetActive(false);
    }

    void BuildCvModal(Transform root)
    {
        RectTransform p = CloudUIFactory.CreatePanel(
            root, "JanitorCvModal", BinPlacementManager.CloudWhite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 16f), new Vector2(840f, 520f));

        Text hdr = CloudUIFactory.CreateText(p, "Header", "HADEME BAŞVURU & KADRO YÖNETİMİ (İstediğin Hademeyi İşe Al veya Çıkar)", 16, TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(hdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(-50f, -14f), new Vector2(-140f, 28f));

        CloudUIFactory.CreateButton(p, "RefreshCvBtn", "Yeni İlan (20 TL)", new Color(0.84f, 0.92f, 0.99f, 1f), 13,
            new Vector2(-56f, -14f), new Vector2(142f, 30f),
            () => { SchoolTraitsAndStaff.Instance?.TryRefreshCandidatesForFee(20); RefreshAllOverlays(); },
            new Vector2(1f, 1f), new Vector2(1f, 1f));

        CloudUIFactory.CreateButton(p, "CloseCvBtn", "✕", BinPlacementManager.SoftButtonBg, 14,
            new Vector2(-16f, -14f), new Vector2(32f, 30f),
            () => { cvModalOpen = false; RefreshAllOverlays(); },
            new Vector2(1f, 1f), new Vector2(1f, 1f));

        for (int i = 0; i < 3; i++)
        {
            int cIdx = i;
            RectTransform card = CloudUIFactory.CreatePanel(p, $"CvCard_{i}", new Color(0.94f, 0.96f, 0.98f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f + i * 270f, -58f), new Vector2(258f, 200f));

            cvCardTitle[i] = CloudUIFactory.CreateText(card, "Title", "", 16, TextAnchor.MiddleCenter, BinPlacementManager.DarkSlateText, FontStyle.Bold);
            CloudUIFactory.SetRect(cvCardTitle[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(-16f, 28f));

            cvCardBody[i] = CloudUIFactory.CreateText(card, "Body", "", 13, TextAnchor.UpperCenter, new Color(0.26f, 0.30f, 0.36f, 1f));
            CloudUIFactory.SetRect(cvCardBody[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(-20f, 92f));

            cvHireBtns[i] = CloudUIFactory.CreateButton(card, "HireBtn", "İşe Al", new Color(0.76f, 0.93f, 0.80f, 1f), 14,
                new Vector2(0f, 12f), new Vector2(218f, 36f),
                () => { SchoolTraitsAndStaff.Instance?.TryHireCandidate(cIdx); RefreshAllOverlays(); },
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        }

        RectTransform rosterBox = CloudUIFactory.CreatePanel(p, "RosterBox", new Color(0.95f, 0.96f, 0.98f, 1f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 16f), new Vector2(800f, 232f));

        Text rosterHdr = CloudUIFactory.CreateText(rosterBox, "RosterHdr", "MEVCUT KADRO (Doğrudan istediğin hademeyi işten çıkarabilirsin)", 13, TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(rosterHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-28f, 22f));

        cvRosterEmptyText = CloudUIFactory.CreateText(rosterBox, "EmptyTxt", "Maaşlı hademe yok (Kulüp veya robotlarla çalışıyorsun).", 13, TextAnchor.MiddleCenter, new Color(0.40f, 0.44f, 0.50f, 1f));
        CloudUIFactory.SetRect(cvRosterEmptyText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(-24f, -40f));

        for (int i = 0; i < 5; i++)
        {
            int rIdx = i;
            RectTransform row = CloudUIFactory.CreatePanel(rosterBox, $"RosterRow_{i}", BinPlacementManager.CloudWhite,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -34f - i * 38f), new Vector2(776f, 34f));

            cvRosterRowTexts[i] = CloudUIFactory.CreateText(row, "Info", "", 13, TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText);
            CloudUIFactory.SetRect(cvRosterRowTexts[i].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(-190f, -4f));

            cvRosterFireBtns[i] = CloudUIFactory.CreateButton(row, "FireBtn", "Çıkar", new Color(0.98f, 0.84f, 0.84f, 1f), 12,
                new Vector2(-8f, 0f), new Vector2(168f, 26f),
                () =>
                {
                    SelectableUnit target = cvRosterRowUnits[rIdx];
                    if (target != null && SchoolTraitsAndStaff.Instance != null)
                    {
                        SchoolTraitsAndStaff.Instance.DismissSpecificJanitor(target);
                        RefreshAllOverlays();
                    }
                },
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));

            cvRosterRowObjs[i] = row.gameObject;
            cvRosterRowObjs[i].SetActive(false);
        }

        cvModalObj = p.gameObject;
        cvModalObj.SetActive(false);
    }

    void BuildSideFeedPanel(Transform root)
    {
        RectTransform p = CloudUIFactory.CreatePanel(
            root, "SideSocialInspectorPanel", BinPlacementManager.CloudWhite,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-18f, -18f), new Vector2(448f, 580f));

        string[] tabs = { "@itiraf", "Müfettiş", "Hocalar", "Lig & Menü" };
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            sideTabBtns[i] = CloudUIFactory.CreateButton(p, $"SideTab_{i}", tabs[i], BinPlacementManager.SoftButtonBg, 12,
                new Vector2(12f + i * 97f, -10f), new Vector2(92f, 34f), () => SetSideTab(idx),
                new Vector2(0f, 1f), new Vector2(0f, 1f));
        }

        CloudUIFactory.CreateButton(p, "CloseSideBtn", "✕", BinPlacementManager.SoftButtonBg, 14,
            new Vector2(-10f, -10f), new Vector2(30f, 34f),
            () => { sidePanelOpen = false; RefreshAllOverlays(); },
            new Vector2(1f, 1f), new Vector2(1f, 1f));

        // Tab 0: @okul_itiraf akışı
        RectTransform feedCont = CloudUIFactory.CreatePanel(p, "FeedContainer", Color.clear,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(-20f, -64f), false);
        for (int i = 0; i < 7; i++)
        {
            int postIdx = i;
            feedPostBtns[i] = CloudUIFactory.CreateButton(feedCont, $"Post_{i}", "", new Color(0.95f, 0.96f, 0.98f, 1f), 12,
                new Vector2(0f, -6f - i * 72f), new Vector2(418f, 66f),
                () => OnSocialPostClicked(postIdx),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            feedPostBtns[i].label.alignment = TextAnchor.MiddleLeft;
        }
        sideFeedContainer = feedCont.gameObject;

        // Tab 1: Müfettiş Dosyası & Yıllık Takvim
        RectTransform insCont = CloudUIFactory.CreatePanel(p, "InspectorContainer", Color.clear,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(-24f, -64f), false);

        inspectorScoreText = CloudUIFactory.CreateText(insCont, "InsScore", "", 18, TextAnchor.MiddleCenter, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(inspectorScoreText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(0f, 34f));

        inspectorTrait1Text = CloudUIFactory.CreateText(insCont, "InsT1", "", 13, TextAnchor.UpperLeft, new Color(0.20f, 0.28f, 0.36f, 1f));
        CloudUIFactory.SetRect(inspectorTrait1Text.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(0f, 92f));

        inspectorTrait2Text = CloudUIFactory.CreateText(insCont, "InsT2", "", 13, TextAnchor.UpperLeft, new Color(0.20f, 0.28f, 0.36f, 1f));
        CloudUIFactory.SetRect(inspectorTrait2Text.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -152f), new Vector2(0f, 92f));

        inspectorMilestonesText = CloudUIFactory.CreateText(insCont, "InsMs", "", 12, TextAnchor.UpperLeft, new Color(0.28f, 0.32f, 0.38f, 1f));
        CloudUIFactory.SetRect(inspectorMilestonesText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -252f), new Vector2(0f, 236f));

        sideInspectorContainer = insCont.gameObject;

        // Tab 2: Kat Öğretmenleri
        RectTransform teachCont = CloudUIFactory.CreatePanel(p, "TeacherContainer", Color.clear,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(-24f, -64f), false);
        for (int i = 0; i < 4; i++)
        {
            RectTransform row = CloudUIFactory.CreatePanel(teachCont, $"TeacherRow_{i}", new Color(0.94f, 0.96f, 0.98f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -10f - i * 118f), new Vector2(414f, 108f));

            teacherRowTexts[i] = CloudUIFactory.CreateText(row, "Txt", "", 13, TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText);
            CloudUIFactory.SetRect(teacherRowTexts[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20f, -12f));
        }
        sideTeacherContainer = teachCont.gameObject;

        // Tab 3: Temiz Sınıf Ligi & Günün Yemekhane Menüsü
        RectTransform leagueCont = CloudUIFactory.CreatePanel(p, "LeagueContainer", Color.clear,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(-24f, -64f), false);

        RectTransform menuCard = CloudUIFactory.CreatePanel(leagueCont, "MenuCard", new Color(0.99f, 0.95f, 0.84f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -8f), new Vector2(414f, 88f));
        leagueMenuText = CloudUIFactory.CreateText(menuCard, "MenuTxt", "", 14, TextAnchor.MiddleCenter, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(leagueMenuText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20f, -10f));

        RectTransform standCard = CloudUIFactory.CreatePanel(leagueCont, "StandCard", new Color(0.94f, 0.96f, 0.98f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -108f), new Vector2(414f, 380f));
        leagueStandingsText = CloudUIFactory.CreateText(standCard, "StandTxt", "", 14, TextAnchor.UpperLeft, BinPlacementManager.DarkSlateText);
        CloudUIFactory.SetRect(leagueStandingsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-28f, -24f));

        sideLeagueContainer = leagueCont.gameObject;

        sidePanelObj = p.gameObject;
        sidePanelObj.SetActive(false);
    }

    void BuildYearEndModal(Transform root)
    {
        RectTransform p = CloudUIFactory.CreatePanel(
            root, "YearEndReportModal", BinPlacementManager.CloudWhite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(620f, 410f));

        yearEndTitleText = CloudUIFactory.CreateText(p, "Title", "", 19, TextAnchor.MiddleCenter, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(yearEndTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(-36f, 32f));

        yearEndScoreText = CloudUIFactory.CreateText(p, "Score", "", 28, TextAnchor.MiddleCenter, new Color(0.16f, 0.56f, 0.34f, 1f), FontStyle.Bold);
        CloudUIFactory.SetRect(yearEndScoreText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(-36f, 42f));

        yearEndDetailsText = CloudUIFactory.CreateText(p, "Details", "", 15, TextAnchor.UpperLeft, BinPlacementManager.DarkSlateText);
        CloudUIFactory.SetRect(yearEndDetailsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -114f), new Vector2(-56f, 150f));

        yearEndVerdictText = CloudUIFactory.CreateText(p, "Verdict", "", 14, TextAnchor.MiddleCenter, new Color(0.28f, 0.32f, 0.40f, 1f), FontStyle.Italic);
        CloudUIFactory.SetRect(yearEndVerdictText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(-48f, 44f));

        CloudUIFactory.CreateButton(p, "RestartYearBtn", "Yeni Okul Yılına Başla", new Color(0.76f, 0.93f, 0.80f, 1f), 14,
            new Vector2(-130f, 18f), new Vector2(240f, 42f), GameStateManager.RestartCurrentScene,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        CloudUIFactory.CreateButton(p, "ContinueFreeBtn", "Serbest Devam Et", BinPlacementManager.SoftButtonBg, 14,
            new Vector2(130f, 18f), new Vector2(220f, 42f), () => { yearEndModalObj.SetActive(false); },
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        yearEndModalObj = p.gameObject;
        yearEndModalObj.SetActive(false);
    }

    void OnSocialPostClicked(int postIdx)
    {
        var desk = PrincipalDeskAndSocial.Instance;
        if (desk == null || postIdx < 0 || postIdx >= desk.feedPosts.Count) return;

        var post = desk.feedPosts[postIdx];
        if (post.targetFloor >= 0 && SchoolFloorFocus.Instance != null)
        {
            SchoolFloorFocus.Instance.SetActiveFloor(post.targetFloor);
        }
        else if (post.isInspectorLeak)
        {
            SetSideTab(1);
        }
    }

    public void RefreshAllOverlays()
    {
        // 1. Olay Modalı
        var desk = PrincipalDeskAndSocial.Instance;
        bool showEv = desk != null && desk.CurrentlyOpenModal != null;
        if (eventModalObj != null && eventModalObj.activeSelf != showEv)
            eventModalObj.SetActive(showEv);

        if (showEv)
        {
            var m = desk.CurrentlyOpenModal;
            eventSenderText.text = $"{m.senderName.ToUpper()}  •  Kalan Süre: {m.remainingDays} Gün";
            eventTitleText.text = m.title;
            eventBodyText.text = m.body;

            for (int i = 0; i < 3; i++)
            {
                bool hasChoice = m.choices != null && i < m.choices.Length;
                eventChoiceBtns[i].button.gameObject.SetActive(hasChoice);
                if (hasChoice)
                {
                    var ch = m.choices[i];
                    bool canAfford = desk.CanAffordChoice(ch, out string failReason);
                    eventChoiceBtns[i].SetText(canAfford ? ch.label : $"{ch.label} ({failReason})");
                    eventChoiceBtns[i].SetInteractable(canAfford);
                    eventChoiceBtns[i].SetColor(!canAfford
                        ? new Color(0.87f, 0.88f, 0.90f, 1f)
                        : (ch.isGreenwashing
                            ? new Color(0.99f, 0.90f, 0.72f, 1f)
                            : BinPlacementManager.SoftButtonBg));
                }
            }
            eventCloseLaterBtn.button.gameObject.SetActive(m.tier != NotificationTier.MajorModalAutoPause);
        }

        // 2. CV Havuzu Modalı
        bool showCv = cvModalOpen && !SchoolSkillTree.IsTreeWindowOpen;
        if (cvModalObj != null && cvModalObj.activeSelf != showCv)
            cvModalObj.SetActive(showCv);

        if (showCv && SchoolTraitsAndStaff.Instance != null)
        {
            var staff = SchoolTraitsAndStaff.Instance;
            for (int i = 0; i < 3; i++)
            {
                if (i >= staff.currentCandidates.Count) continue;
                var cand = staff.currentCandidates[i];
                var spec = SchoolTraitsAndStaff.GetTraitSpec(cand.profile.primaryTrait);

                cvCardTitle[i].text = cand.profile.fullName;
                cvCardBody[i].text =
                    $"Özellik: {spec.displayName}\n\n" +
                    $"{spec.shortEffect}\n\n" +
                    $"Günlük Maaş: {cand.profile.GetEffectiveDailyWage()} TL";

                if (cand.hired)
                {
                    cvHireBtns[i].SetText("✓ İşe Alındı");
                    cvHireBtns[i].SetColor(new Color(0.84f, 0.88f, 0.92f, 1f));
                    cvHireBtns[i].SetInteractable(false);
                }
                else
                {
                    bool canAfford = RecyclingBin.SchoolBudget >= cand.hireCost;
                    cvHireBtns[i].SetText($"İşe Al ({cand.hireCost} TL)");
                    cvHireBtns[i].SetColor(canAfford ? new Color(0.76f, 0.93f, 0.80f, 1f) : BinPlacementManager.SoftButtonBg);
                    cvHireBtns[i].SetInteractable(canAfford);
                }
            }

            List<SelectableUnit> janitors = new List<SelectableUnit>();
            for (int i = 0; i < SelectableUnit.AllUnits.Count; i++)
            {
                var u = SelectableUnit.AllUnits[i];
                if (u != null && u.unitRole == UnitRole.Janitor && u.janitorProfile != null)
                    janitors.Add(u);
            }

            cvRosterEmptyText.gameObject.SetActive(janitors.Count == 0);
            for (int i = 0; i < 5; i++)
            {
                bool has = i < janitors.Count;
                cvRosterRowObjs[i].SetActive(has);
                if (has)
                {
                    SelectableUnit ju = janitors[i];
                    cvRosterRowUnits[i] = ju;
                    var jp = ju.janitorProfile;
                    int sev = jp.GetSeveranceCost();
                    cvRosterRowTexts[i].text = $"{jp.fullName} (Sv.{jp.level}) • {jp.GetTraitsSummary()} • {jp.GetEffectiveDailyWage()}TL/gün • Kıdem: {jp.daysWorked}g";
                    cvRosterFireBtns[i].SetText(sev > 0 ? $"Çıkar (Tazm: {sev} TL)" : "Çıkar (Ücretsiz)");
                }
                else
                {
                    cvRosterRowUnits[i] = null;
                }
            }
        }

        // 3. Sağ Yan Panel (@okul_itiraf / Müfettiş / Öğretmenler)
        bool showSide = sidePanelOpen && !SchoolSkillTree.IsTreeWindowOpen;
        if (sidePanelObj != null && sidePanelObj.activeSelf != showSide)
            sidePanelObj.SetActive(showSide);

        if (showSide)
        {
            for (int i = 0; i < 4; i++)
                sideTabBtns[i].SetColor(sideTab == i ? BinPlacementManager.ActiveTabBg : BinPlacementManager.SoftButtonBg);

            sideFeedContainer.SetActive(sideTab == 0);
            sideInspectorContainer.SetActive(sideTab == 1);
            sideTeacherContainer.SetActive(sideTab == 2);
            sideLeagueContainer.SetActive(sideTab == 3);

            if (sideTab == 0 && desk != null)
            {
                for (int i = 0; i < 7; i++)
                {
                    bool has = i < desk.feedPosts.Count;
                    feedPostBtns[i].button.gameObject.SetActive(has);
                    if (has)
                    {
                        var post = desk.feedPosts[i];
                        string jumpTag = post.targetFloor >= 0 ? $" [K{(post.targetFloor == 0 ? "Z" : post.targetFloor.ToString())}'ye Git]" : "";
                        feedPostBtns[i].SetText($"{post.author} (G{post.dayPosted}){jumpTag}\n{post.message}");
                        Color bg = post.isInspectorLeak
                            ? new Color(0.84f, 0.92f, 0.99f, 1f)
                            : (post.isViralNegative ? new Color(1f, 0.89f, 0.88f, 1f) : new Color(0.95f, 0.96f, 0.98f, 1f));
                        feedPostBtns[i].SetColor(bg);
                    }
                }
            }
            else if (sideTab == 1 && SchoolCalendarAndInspector.Instance != null)
            {
                var cal = SchoolCalendarAndInspector.Instance;
                int est = cal.CalculateLiveEstimatedScore(out _);
                inspectorScoreText.text = $"Tahmini Denetim Notu: ~{est} / 100";

                inspectorTrait1Text.text = FormatInspectorTraitBlock(1, cal.PrimaryTrait, cal.PrimaryTraitRumored, cal.PrimaryTraitConfirmed, "1. Dönem sonunda (Gün 16) kesinleşir.");
                inspectorTrait2Text.text = FormatInspectorTraitBlock(2, cal.SecondaryTrait, cal.SecondaryTraitRumored, cal.SecondaryTraitConfirmed, "2. Dönemde kulislerle sızar (Gün 22–26).");

                List<string> msLines = new List<string> { "<b>Yıl Takvimi (32 Günlük Sıkıştırılmış Yıl):</b>" };
                for (int i = 0; i < cal.Milestones.Count; i++)
                {
                    var m = cal.Milestones[i];
                    string mark = m.resolved ? "✓" : "•";
                    msLines.Add($"{mark} G{m.day}: {m.title}");
                }
                inspectorMilestonesText.text = string.Join("\n", msLines);
            }
            else if (sideTab == 2 && SchoolTraitsAndStaff.Instance != null)
            {
                var teachers = SchoolTraitsAndStaff.Instance.floorTeachers;
                for (int i = 0; i < 4 && i < teachers.Length; i++)
                {
                    var ft = teachers[i];
                    string floorTxt = ft.floorIndex == 0 ? "Zemin Kat" : $"{ft.floorIndex}. Kat";
                    teacherRowTexts[i].text =
                        $"<b>{floorTxt} — {ft.teacherName} ({ft.subject})</b>\n" +
                        $"Huy: {ft.traitLabel}\n" +
                        $"{ft.effectSummary}";
                }
            }
            else if (sideTab == 3 && SchoolLifeAndLeague.Instance != null)
            {
                var ll = SchoolLifeAndLeague.Instance;
                ll.BindClassZonesIfNeeded();
                var menu = ll.CurrentMenu;
                leagueMenuText.text = menu != null
                    ? $"GÜNÜN YEMEKHANE MENÜSÜ\n{menu.dishName}\n({menu.effectSummary})"
                    : "Günün Menüsü yükleniyor...";

                List<string> lines = new List<string> { "<b>TEMİZ SINIF LİGİ (Her 4 günde bir ödül!)</b>\n" };
                for (int i = 0; i < ll.LeagueStandings.Count; i++)
                {
                    var e = ll.LeagueStandings[i];
                    string dSign = e.lastDayDelta >= 0 ? "+" : "";
                    lines.Add($"{i + 1}. <b>{e.className}</b> (K{e.floorIndex})  —  {e.seasonPoints} P  <i>({dSign}{e.lastDayDelta})</i>");
                }
                leagueStandingsText.text = string.Join("\n", lines);
            }
        }
    }

    string FormatInspectorTraitBlock(int slot, InspectorTraitId id, bool rumored, bool confirmed, string lockHint)
    {
        var info = SchoolCalendarAndInspector.GetTraitInfo(id);
        if (confirmed)
            return $"<b>{slot}. Özellik (KESİN): {info.displayName}</b>\n{info.confirmedDesc}\n<i>Panzehir: {info.counterplayTip}</i>";
        if (rumored)
            return $"<b>{slot}. Özellik (SÖYLENTİ ?):</b>\n{info.rumorHint}";
        return $"<b>{slot}. Özellik: ? ? ? (Gizli)</b>\n{lockHint}";
    }
}
