using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ProgressionTreeCanvasUI : MonoBehaviour
{
    public static ProgressionTreeCanvasUI Instance { get; private set; }

    public bool IsOpen { get; private set; }

    private Canvas treeCanvas;
    private GameObject windowRoot;
    private Text headerResText;
    private Text headerPartsText;

    private readonly Dictionary<string, CloudButtonRef> nodeButtons = new Dictionary<string, CloudButtonRef>();
    private readonly Dictionary<string, Outline> nodeOutlines = new Dictionary<string, Outline>();
    private readonly List<LineRef> lineRefs = new List<LineRef>();

    private struct LineRef
    {
        public string fromId;
        public string toId;
        public Image image;
    }

    private string selectedNodeId = "M1";
    private Text detailTitleText;
    private Text detailBodyText;
    private Text detailChecklistText;
    private CloudButtonRef detailActionBtn;

    private float refreshTimer = 0f;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        CloudUIFactory.EnsureEventSystem();
        BuildCanvasTree();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.K))
        {
            ToggleWindow();
        }
        else if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            SetOpen(false);
        }

        if (!IsOpen) return;
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer >= 0.12f)
        {
            refreshTimer = 0f;
            RefreshTreeUI();
        }
    }

    public void ToggleWindow()
    {
        SetOpen(!IsOpen);
    }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        SchoolSkillTree.IsTreeWindowOpen = open;

        if (open)
        {
            BinPlacementManager.CloseAllBottomDrawers();
            if (BinPlacementManager.IsPlacing)
                BinPlacementManager.Instance?.CancelPlacement();
        }

        if (windowRoot != null)
            windowRoot.SetActive(open);

        if (open) RefreshTreeUI();
    }

    void BuildCanvasTree()
    {
        treeCanvas = CloudUIFactory.CreateRootCanvas("SifirAtik_ProgressionTreeCanvas", 25);
        Transform root = treeCanvas.transform;

        // Hafif karartmalı arka plan
        RectTransform backdrop = CloudUIFactory.CreatePanel(root, "Backdrop", new Color(0.08f, 0.10f, 0.14f, 0.48f),
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);

        RectTransform win = CloudUIFactory.CreatePanel(backdrop, "Window", BinPlacementManager.CloudWhite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1660f, 920f));

        // Üst Başlık Çubuğu
        Text title = CloudUIFactory.CreateText(win, "Title",
            "OKUL GELİŞİM AĞACI — Merkezden Dışa Açılan (PoE) & Dış Halkada Çelişen Yollar (HOI4)",
            18, TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -14f), new Vector2(860f, 32f));

        headerResText = CloudUIFactory.CreateText(win, "Resources", "", 15, TextAnchor.MiddleRight, new Color(0.18f, 0.34f, 0.50f, 1f), FontStyle.Bold);
        CloudUIFactory.SetRect(headerResText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-74f, -14f), new Vector2(660f, 32f));

        CloudUIFactory.CreateButton(win, "CloseBtn", "✕", BinPlacementManager.SoftButtonBg, 16,
            new Vector2(-20f, -14f), new Vector2(38f, 34f), () => SetOpen(false),
            new Vector2(1f, 1f), new Vector2(1f, 1f));

        headerPartsText = CloudUIFactory.CreateText(win, "Parts", "Araştırılmış Robot Parçaları: Yok", 13, TextAnchor.MiddleCenter, new Color(0.30f, 0.36f, 0.44f, 1f));
        CloudUIFactory.SetRect(headerPartsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(1500f, 22f));

        // Grafik Alanı (1580x640)
        RectTransform graph = CloudUIFactory.CreatePanel(win, "GraphArea", new Color(0.95f, 0.96f, 0.985f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -76f), new Vector2(1580f, 640f));

        // Bölge köşe etiketleri
        AddBranchWatermark(graph, "KADRO & USTA-ÇIRAK", new Vector2(-620f, 286f), new Color(0.52f, 0.42f, 0.30f, 0.72f));
        AddBranchWatermark(graph, "ROBOTİK & OTONOM", new Vector2(620f, 286f), new Color(0.18f, 0.48f, 0.62f, 0.72f));
        AddBranchWatermark(graph, "OKUL FABRİKASI", new Vector2(-620f, -286f), new Color(0.68f, 0.46f, 0.14f, 0.72f));
        AddBranchWatermark(graph, "EKO-KÜLTÜR", new Vector2(620f, -286f), new Color(0.18f, 0.56f, 0.34f, 0.72f));

        var tree = SchoolProgressionTree.Instance;
        if (tree != null)
        {
            // Önce bağlantı çizgilerini çiz (düğümlerin arkasında kalsın!)
            for (int i = 0; i < tree.allNodes.Count; i++)
            {
                var node = tree.allNodes[i];
                if (node.prereqIds == null) continue;
                for (int j = 0; j < node.prereqIds.Length; j++)
                {
                    string pid = node.prereqIds[j];
                    if (tree.nodeMap.TryGetValue(pid, out var pNode))
                    {
                        Image lineImg = CreateConnectionLine(graph, pNode.graphPos, node.graphPos);
                        lineRefs.Add(new LineRef { fromId = pid, toId = node.id, image = lineImg });
                    }
                }
            }

            // Sonra 17 düğümü radial koordinatlarına yerleştir
            for (int i = 0; i < tree.allNodes.Count; i++)
            {
                var node = tree.allNodes[i];
                string nId = node.id;
                Vector2 sz = node.isKeystone ? new Vector2(184f, 68f) : (node.isCenterCore ? new Vector2(166f, 58f) : new Vector2(174f, 60f));
                var bRef = CloudUIFactory.CreateButton(graph, $"Node_{nId}", "", BinPlacementManager.SoftButtonBg, 12,
                    node.graphPos, sz, () => OnNodeClicked(nId),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

                Outline outline = bRef.button.GetComponent<Outline>();
                nodeButtons[nId] = bRef;
                nodeOutlines[nId] = outline;
            }
        }

        // Alt Detay, Şart Listesi & Aksiyon Barı (1580x168)
        RectTransform detail = CloudUIFactory.CreatePanel(win, "DetailBar", new Color(0.94f, 0.96f, 0.985f, 1f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 18f), new Vector2(1580f, 168f));

        detailTitleText = CloudUIFactory.CreateText(detail, "DetailTitle", "", 18, TextAnchor.MiddleLeft, BinPlacementManager.DarkSlateText, FontStyle.Bold);
        CloudUIFactory.SetRect(detailTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -14f), new Vector2(680f, 28f));

        detailBodyText = CloudUIFactory.CreateText(detail, "DetailBody", "", 14, TextAnchor.UpperLeft, new Color(0.22f, 0.27f, 0.34f, 1f));
        CloudUIFactory.SetRect(detailBodyText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -50f), new Vector2(680f, 102f));

        detailChecklistText = CloudUIFactory.CreateText(detail, "DetailChecklist", "", 13, TextAnchor.UpperLeft, BinPlacementManager.DarkSlateText);
        CloudUIFactory.SetRect(detailChecklistText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(-60f, -18f), new Vector2(540f, 134f));

        detailActionBtn = CloudUIFactory.CreateButton(detail, "DetailActionBtn", "AR-GE BAŞLAT", new Color(0.68f, 0.90f, 0.74f, 1f), 15,
            new Vector2(-24f, 0f), new Vector2(260f, 64f), OnDetailActionClicked,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));

        windowRoot = backdrop.gameObject;
        windowRoot.SetActive(false);
    }

    void AddBranchWatermark(Transform parent, string label, Vector2 pos, Color col)
    {
        Text t = CloudUIFactory.CreateText(parent, $"WM_{label}", label, 15, TextAnchor.MiddleCenter, col, FontStyle.Bold);
        CloudUIFactory.SetRect(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(280f, 30f));
    }

    Image CreateConnectionLine(Transform parent, Vector2 a, Vector2 b)
    {
        GameObject obj = new GameObject("Line", typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image img = obj.GetComponent<Image>();
        img.color = new Color(0.76f, 0.80f, 0.86f, 1f);
        img.raycastTarget = false;

        RectTransform rt = obj.GetComponent<RectTransform>();
        Vector2 diff = b - a;
        float dist = diff.magnitude;
        float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = (a + b) * 0.5f;
        rt.sizeDelta = new Vector2(dist, 5f);
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        return img;
    }

    void OnNodeClicked(string id)
    {
        selectedNodeId = id;
        RefreshTreeUI();
    }

    void OnDetailActionClicked()
    {
        var tree = SchoolProgressionTree.Instance;
        if (tree == null || !tree.nodeMap.TryGetValue(selectedNodeId, out var sel)) return;
        tree.TryStartResearch(sel);
        RefreshTreeUI();
    }

    Color GetBranchBaseTint(string branch)
    {
        switch (branch)
        {
            case "Staff":    return new Color(0.96f, 0.91f, 0.83f, 1f);
            case "Robotics": return new Color(0.84f, 0.93f, 0.99f, 1f);
            case "Factory":  return new Color(0.99f, 0.92f, 0.78f, 1f);
            case "Culture":  return new Color(0.84f, 0.96f, 0.87f, 1f);
            default:         return new Color(0.92f, 0.94f, 0.97f, 1f);
        }
    }

    void RefreshTreeUI()
    {
        var tree = SchoolProgressionTree.Instance;
        if (tree == null || windowRoot == null) return;

        float ap = (SchoolDataHub.Instance != null) ? SchoolDataHub.Instance.State.adminPower : 0f;
        headerResText.text = $"Bütçe: {RecyclingBin.SchoolBudget} TL   •   Puan: {RecyclingBin.TotalRecyclingScore} P   •   İdari Güç: {ap:F0} İG";
        headerPartsText.text = tree.researchedParts.Count > 0
            ? "Araştırılmış Robot Parçaları: " + string.Join(", ", tree.researchedParts)
            : "Araştırılmış Robot Parçaları: Henüz yok";

        tree.nodeMap.TryGetValue(selectedNodeId, out var sel);
        HashSet<string> previewLockedBySel = new HashSet<string>();
        if (sel != null && !sel.unlocked && sel.mutuallyExclusiveIds != null)
        {
            for (int i = 0; i < sel.mutuallyExclusiveIds.Length; i++)
                previewLockedBySel.Add(sel.mutuallyExclusiveIds[i]);
        }

        // Bağlantı çizgilerini renklendir
        for (int i = 0; i < lineRefs.Count; i++)
        {
            var lr = lineRefs[i];
            bool fromDone = SchoolProgressionTree.IsNodeUnlocked(lr.fromId);
            bool toDone = SchoolProgressionTree.IsNodeUnlocked(lr.toId);
            if (fromDone && toDone) lr.image.color = new Color(0.24f, 0.72f, 0.44f, 1f);
            else if (fromDone) lr.image.color = new Color(0.32f, 0.62f, 0.92f, 1f);
            else lr.image.color = new Color(0.76f, 0.80f, 0.86f, 1f);
        }

        // Düğümleri güncelle
        for (int i = 0; i < tree.allNodes.Count; i++)
        {
            var n = tree.allNodes[i];
            if (!nodeButtons.TryGetValue(n.id, out var bRef)) continue;

            bool isResThis = (tree.activeResearch == n);
            bool isLockedConflict = tree.IsLockedOutByConflict(n, out _);
            bool canStart = tree.CanStartResearch(n, out _);
            bool isSel = (n.id == selectedNodeId);
            bool isPreviewLock = previewLockedBySel.Contains(n.id);

            string star = n.isKeystone ? "★ " : "";
            Color bg;
            string sub;

            if (n.unlocked)
            {
                bg = new Color(0.72f, 0.92f, 0.78f, 1f);
                sub = "✓ AKTİF";
            }
            else if (isLockedConflict)
            {
                bg = new Color(0.86f, 0.78f, 0.78f, 1f);
                sub = "✕ KİLİTLİ";
            }
            else if (isResThis)
            {
                int pct = Mathf.Clamp(Mathf.RoundToInt((tree.activeResearchProgress / n.researchSeconds) * 100f), 0, 100);
                bg = new Color(0.99f, 0.89f, 0.62f, 1f);
                sub = $"Ar-Ge %{pct}";
            }
            else if (isPreviewLock)
            {
                bg = new Color(0.99f, 0.80f, 0.80f, 1f);
                sub = "✕ KİLİTLENECEK";
            }
            else if (canStart)
            {
                bg = GetBranchBaseTint(n.branch);
                sub = "HAZIR • Tıkla";
            }
            else
            {
                bg = Color.Lerp(GetBranchBaseTint(n.branch), new Color(0.88f, 0.90f, 0.92f, 1f), 0.55f);
                sub = $"{n.costTL}TL{(n.costGP > 0 ? $" • {n.costGP}P" : "")}{(n.costAdminPower > 0 ? $" • {n.costAdminPower}İG" : "")}";
            }

            bRef.SetText($"{star}{n.id}: {n.title}\n{sub}");
            bRef.SetColor(bg);

            if (nodeOutlines.TryGetValue(n.id, out var outl) && outl != null)
            {
                if (isSel)
                {
                    outl.effectColor = new Color(0.16f, 0.48f, 0.92f, 1f);
                    outl.effectDistance = new Vector2(3f, -3f);
                }
                else if (isPreviewLock)
                {
                    outl.effectColor = new Color(0.86f, 0.22f, 0.22f, 1f);
                    outl.effectDistance = new Vector2(2.5f, -2.5f);
                }
                else if (n.isKeystone)
                {
                    outl.effectColor = new Color(0.78f, 0.56f, 0.16f, 1f);
                    outl.effectDistance = new Vector2(2f, -2f);
                }
                else
                {
                    outl.effectColor = BinPlacementManager.CloudBorder;
                    outl.effectDistance = new Vector2(1.2f, -1.2f);
                }
            }
        }

        // Alt Detay Alanı
        if (sel != null)
        {
            detailTitleText.text = $"{(sel.isKeystone ? "★ KİLİT TAŞI: " : "")}{sel.id} — {sel.title}  ({sel.researchSeconds:F0} sn)";
            detailBodyText.text = $"<b>Artı / Etki:</b> {sel.effectSummary}\n<b>Eksi / Çatışma:</b> {sel.tradeOffSummary}";

            var checks = tree.GetRequirementChecklist(sel);
            List<string> lines = new List<string> { "<b>Açılım Şartları:</b>" };
            for (int i = 0; i < checks.Count; i++)
            {
                string cMark = checks[i].met ? "<color=#1d7a42>✓</color>" : "<color=#b32626>✕</color>";
                lines.Add($"{cMark} {checks[i].label}");
            }
            detailChecklistText.text = string.Join("\n", lines);

            if (sel.unlocked)
            {
                detailActionBtn.SetText("✓ TAMAMLANDI");
                detailActionBtn.SetColor(new Color(0.74f, 0.92f, 0.78f, 1f));
                detailActionBtn.SetInteractable(false);
            }
            else if (tree.activeResearch == sel)
            {
                int pct = Mathf.Clamp(Mathf.RoundToInt((tree.activeResearchProgress / sel.researchSeconds) * 100f), 0, 100);
                detailActionBtn.SetText($"Araştırılıyor %{pct}");
                detailActionBtn.SetColor(new Color(0.99f, 0.89f, 0.62f, 1f));
                detailActionBtn.SetInteractable(false);
            }
            else if (tree.CanStartResearch(sel, out string reason))
            {
                detailActionBtn.SetText("AR-GE BAŞLAT!");
                detailActionBtn.SetColor(new Color(0.65f, 0.90f, 0.72f, 1f));
                detailActionBtn.SetInteractable(true);
            }
            else
            {
                detailActionBtn.SetText(reason);
                detailActionBtn.SetColor(new Color(0.88f, 0.89f, 0.91f, 1f));
                detailActionBtn.SetInteractable(false);
            }
        }
    }
}
