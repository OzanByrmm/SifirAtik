using UnityEngine;
using UnityEngine.AI;

public class PlacedBinMarker : MonoBehaviour
{
    public Color originalColor;
    public int refundAmount = 25;
}

public enum BottomDrawerType
{
    None = 0,
    Bins = 1,
    Workshops = 2,
    Management = 3
}

public class BinPlacementManager : MonoBehaviour
{
    public static bool IsPlacing { get; private set; } = false;
    public static bool BlockUnitInputThisFrame { get; private set; } = false;

    public static bool IsBinDrawerOpen = false;
    public static BottomDrawerType ActiveDrawer { get; private set; } = BottomDrawerType.None;
    private int managementSubTab = 0;

    [Header("Referanslar")]
    public Camera mainCamera;
    public GameObject binPrefab;
    public LayerMask groundLayer = ~0;

    [Header("Ekonomi / Kutu ve Cihaz Maliyetleri")]
    public int binCost = 50;
    public int binRefund = 25;
    public int waterDispenserCost = 65;
    public int ecoVendingCost = 110;

    [Header("Grid (Izgara) Ayarları")]
    public bool useGridSnap = true;
    public float gridSize = 1f;
    public float checkRadius = 0.45f;

    private GameObject previewObject;
    private Renderer previewRenderer;
    // 0..3: Geri Dönüşüm Kutuları | 4: Arıtmalı Su Sebili | 5: Akıllı Eko-Otomat
    private int selectedBuildIndex = -1;
    private bool isRemoveMode = false;
    private PlacedBinMarker hoveredBin = null;

    private float currentRotationY = 0f;
    private bool canPlaceHere = false;

    private readonly string[] binNames = { "Plastik", "Kağıt", "Cam", "Organik" };
    private readonly Color[] binColors = {
        new Color(0.98f, 0.82f, 0.20f),
        new Color(0.25f, 0.55f, 0.95f),
        new Color(0.25f, 0.78f, 0.42f),
        new Color(0.68f, 0.48f, 0.28f)
    };

    private static Texture2D whiteTex;
    private static GUIStyle textStyle;
    private static GUIStyle textCenterStyle;
    private static GUIStyle smallCenterStyle;

    public static readonly Color CloudWhite = new Color(0.976f, 0.980f, 0.988f, 0.97f);
    public static readonly Color CloudBorder = new Color(0.84f, 0.86f, 0.90f, 1f);
    public static readonly Color SoftButtonBg = new Color(0.93f, 0.94f, 0.96f, 1f);
    public static readonly Color ActiveTabBg = new Color(0.83f, 0.90f, 0.98f, 1f);
    public static readonly Color DarkSlateText = new Color(0.15f, 0.18f, 0.24f, 1f);

    public static bool IsAnyManagementDrawerOpen()
    {
        return ActiveDrawer != BottomDrawerType.None;
    }

    public static void CloseAllBottomDrawers()
    {
        ActiveDrawer = BottomDrawerType.None;
        IsBinDrawerOpen = false;
    }

    void ToggleDrawer(BottomDrawerType target)
    {
        SchoolSkillTree.IsTreeWindowOpen = false;
        if (ActiveDrawer == target)
        {
            CloseAllBottomDrawers();
            if (IsPlacing) CancelPlacement();
        }
        else
        {
            if (IsPlacing) CancelPlacement();
            ActiveDrawer = target;
            IsBinDrawerOpen = (target == BottomDrawerType.Bins);
            RecyclingBin.SelectedBinForInspection = null;
        }
    }

    int GetEffectiveBuildCost(int buildIdx)
    {
        if (buildIdx >= 0 && buildIdx < 4)
        {
            if (SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.freeProducedBins > 0)
                return 0;
            return SchoolSkillTree.IsUnlocked(SkillId.WaterDispenserUnlock) ? Mathf.RoundToInt(binCost * 0.7f) : binCost;
        }
        if (buildIdx == 4) return waterDispenserCost;
        if (buildIdx == 5) return ecoVendingCost;
        return binCost;
    }

    public static void EnsureCleanStyles()
    {
        if (whiteTex == null)
        {
            whiteTex = new Texture2D(1, 1);
            whiteTex.SetPixel(0, 0, Color.white);
            whiteTex.Apply();
        }

        if (textStyle == null)
        {
            textStyle = new GUIStyle();
            textStyle.normal.textColor = DarkSlateText;
            textStyle.fontSize = 12;
            textStyle.fontStyle = FontStyle.Bold;
            textStyle.alignment = TextAnchor.MiddleLeft;
        }

        if (textCenterStyle == null)
        {
            textCenterStyle = new GUIStyle();
            textCenterStyle.normal.textColor = DarkSlateText;
            textCenterStyle.fontSize = 12;
            textCenterStyle.fontStyle = FontStyle.Bold;
            textCenterStyle.alignment = TextAnchor.MiddleCenter;
        }

        if (smallCenterStyle == null)
        {
            smallCenterStyle = new GUIStyle();
            smallCenterStyle.normal.textColor = new Color(0.30f, 0.34f, 0.40f);
            smallCenterStyle.fontSize = 11;
            smallCenterStyle.fontStyle = FontStyle.Normal;
            smallCenterStyle.alignment = TextAnchor.MiddleCenter;
        }
    }

    public static void DrawCleanPanel(Rect rect, Color bgColor)
    {
        EnsureCleanStyles();
        GUI.color = CloudBorder;
        GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), whiteTex);
        GUI.color = bgColor;
        GUI.DrawTexture(rect, whiteTex);
        GUI.color = Color.white;
    }

    public static bool DrawCleanButton(Rect rect, string text, Color bgColor)
    {
        EnsureCleanStyles();
        GUI.color = CloudBorder;
        GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), whiteTex);
        GUI.color = bgColor;
        GUI.DrawTexture(rect, whiteTex);
        GUI.color = Color.white;
        return GUI.Button(rect, text, textCenterStyle);
    }

    public static GUIStyle GetBoldLabelStyle()
    {
        EnsureCleanStyles();
        return textStyle;
    }

    public static GUIStyle GetCenterLabelStyle()
    {
        EnsureCleanStyles();
        return textCenterStyle;
    }

    public static GUIStyle GetSmallCenterStyle()
    {
        EnsureCleanStyles();
        return smallCenterStyle;
    }

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    void LateUpdate()
    {
        if (BlockUnitInputThisFrame && !Input.GetMouseButton(0))
        {
            BlockUnitInputThisFrame = false;
        }
    }

    void Update()
    {
        if (SchoolSkillTree.IsTreeWindowOpen) return;

        if (Input.GetKeyDown(KeyCode.Alpha1)) StartPlacement(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) StartPlacement(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) StartPlacement(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) StartPlacement(3);
        if (Input.GetKeyDown(KeyCode.X)) StartRemoveMode();
        if (Input.GetKeyDown(KeyCode.T)) SpawnRandomWaste();

        if (!IsPlacing) return;

        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
        {
            CancelPlacement();
            return;
        }

        if (isRemoveMode)
        {
            HandleRemoveMode();
            return;
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            currentRotationY = (currentRotationY + 90f) % 360f;
        }

        UpdatePreviewPosition();

        if (Input.GetMouseButtonDown(0) && canPlaceHere && !IsMouseOverAnyHUD())
        {
            PlaceSelectedObject();
        }
    }

    public void SpawnRandomWaste()
    {
        GameObject wasteObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        wasteObj.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
        wasteObj.transform.position = new Vector3(Random.Range(-15f, 15f), 0.25f, Random.Range(-10f, 10f));

        WasteItem item = wasteObj.AddComponent<WasteItem>();
        item.wasteType = (WasteType)Random.Range(0, 4);
        wasteObj.name = $"Atik_{item.wasteType}";
        item.ApplyColor();
    }

    public void StartPlacement(int buildIndex)
    {
        if (buildIndex == 4 && !SchoolSkillTree.IsUnlocked(SkillId.WaterDispenserUnlock)) return;
        if (buildIndex == 5 && !SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract)) return;
        if (buildIndex < 4 && binPrefab == null) return;

        int costNow = GetEffectiveBuildCost(buildIndex);
        if (RecyclingBin.SchoolBudget < costNow)
        {
            Debug.LogWarning($"Bütçe yetersiz! ({costNow} TL gerekli)");
            return;
        }

        CancelPlacement();

        selectedBuildIndex = buildIndex;
        isRemoveMode = false;
        IsPlacing = true;
        BlockUnitInputThisFrame = true;

        if (buildIndex < 4)
        {
            previewObject = Instantiate(binPrefab);
        }
        else if (buildIndex == 4)
        {
            previewObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            previewObject.transform.localScale = new Vector3(0.85f, 0.9f, 0.85f);
        }
        else
        {
            previewObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            previewObject.transform.localScale = new Vector3(1.4f, 1.9f, 1.0f);
        }

        previewObject.name = "Preview_Build";

        foreach (Collider col in previewObject.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        previewRenderer = previewObject.GetComponentInChildren<Renderer>();
    }

    public void StartRemoveMode()
    {
        CancelPlacement();
        isRemoveMode = true;
        IsPlacing = true;
        BlockUnitInputThisFrame = true;
    }

    void HandleRemoveMode()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 300f))
        {
            PlacedBinMarker bin = hit.collider.GetComponentInParent<PlacedBinMarker>();

            if (hoveredBin != null && hoveredBin != bin)
            {
                RestoreHoveredBinColor();
            }

            if (bin != null)
            {
                hoveredBin = bin;
                Renderer rend = hoveredBin.GetComponentInChildren<Renderer>();
                if (rend != null)
                {
                    rend.material.color = new Color(1f, 0.25f, 0.25f);
                }

                if (Input.GetMouseButtonDown(0) && !IsMouseOverAnyHUD())
                {
                    BlockUnitInputThisFrame = true;
                    int refAmt = hoveredBin.refundAmount > 0 ? hoveredBin.refundAmount : binRefund;
                    RecyclingBin.SchoolBudget += refAmt;
                    FloatingTextManager.Spawn(hoveredBin.transform.position, $"+{refAmt} TL İade", BinPlacementManager.CloudWhite);
                    Destroy(hoveredBin.gameObject);
                    hoveredBin = null;
                }
            }
        }
        else
        {
            RestoreHoveredBinColor();
        }
    }

    void RestoreHoveredBinColor()
    {
        if (hoveredBin != null)
        {
            Renderer rend = hoveredBin.GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                rend.material.color = hoveredBin.originalColor;
            }
            hoveredBin = null;
        }
    }

    void UpdatePreviewPosition()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, 300f, groundLayer);
        bool foundGround = false;
        Vector3 groundPoint = Vector3.zero;
        float bestY = -999f;

        foreach (RaycastHit h in hits)
        {
            if (h.collider.gameObject.name.Contains("Ground") && h.point.y > bestY)
            {
                bestY = h.point.y;
                groundPoint = h.point;
                foundGround = true;
            }
        }

        if (foundGround)
        {
            Vector3 pos = groundPoint;

            if (useGridSnap && gridSize > 0f)
            {
                pos.x = Mathf.Round(pos.x / gridSize) * gridSize;
                pos.z = Mathf.Round(pos.z / gridSize) * gridSize;
            }

            float halfHeight = (selectedBuildIndex == 4)
                ? previewObject.transform.localScale.y
                : previewObject.transform.localScale.y * 0.5f;
            pos.y = groundPoint.y + halfHeight;

            previewObject.transform.position = pos;
            previewObject.transform.rotation = Quaternion.Euler(0f, currentRotationY, 0f);

            Collider[] overlaps = Physics.OverlapSphere(pos, checkRadius);
            canPlaceHere = (RecyclingBin.SchoolBudget >= GetEffectiveBuildCost(selectedBuildIndex));

            if (canPlaceHere)
            {
                foreach (Collider col in overlaps)
                {
                    if (!col.gameObject.name.Contains("Ground"))
                    {
                        canPlaceHere = false;
                        break;
                    }
                }
            }

            if (previewRenderer != null)
            {
                previewRenderer.material.color = canPlaceHere 
                    ? new Color(0.2f, 0.9f, 0.2f, 0.7f) 
                    : new Color(0.9f, 0.2f, 0.2f, 0.7f);
            }
        }
    }

    void PlaceSelectedObject()
    {
        int costNow = GetEffectiveBuildCost(selectedBuildIndex);
        if (RecyclingBin.SchoolBudget < costNow)
        {
            CancelPlacement();
            return;
        }

        BlockUnitInputThisFrame = true;

        if (selectedBuildIndex < 4 && SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.freeProducedBins > 0)
        {
            SchoolCoreSystems.Instance.freeProducedBins--;
        }
        else
        {
            RecyclingBin.SchoolBudget -= costNow;
        }

        if (selectedBuildIndex < 4)
        {
            GameObject newBin = Instantiate(binPrefab, previewObject.transform.position, previewObject.transform.rotation);
            newBin.name = $"{binNames[selectedBuildIndex]} Kutusu";

            Color targetColor = binColors[selectedBuildIndex];
            Renderer rend = newBin.GetComponentInChildren<Renderer>();
            if (rend != null) rend.material.color = targetColor;

            PlacedBinMarker marker = newBin.AddComponent<PlacedBinMarker>();
            marker.originalColor = targetColor;
            marker.refundAmount = binRefund;

            RecyclingBin binComp = newBin.GetComponent<RecyclingBin>();
            if (binComp == null) binComp = newBin.AddComponent<RecyclingBin>();
            binComp.acceptedType = (WasteType)selectedBuildIndex;
        }
        else if (selectedBuildIndex == 4)
        {
            // ARITMALI SU SEBİLİ
            GameObject disp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disp.name = "Aritmali_Su_Sebili";
            disp.transform.position = previewObject.transform.position;
            disp.transform.rotation = previewObject.transform.rotation;
            disp.transform.localScale = new Vector3(0.85f, 0.9f, 0.85f);

            Color col = new Color(0.35f, 0.82f, 0.96f);
            disp.GetComponent<Renderer>().material.color = col;

            PlacedBinMarker marker = disp.AddComponent<PlacedBinMarker>();
            marker.originalColor = col;
            marker.refundAmount = 35;

            NavMeshObstacle obs = disp.AddComponent<NavMeshObstacle>();
            obs.carving = true;
            disp.AddComponent<WaterDispenserDevice>();
            FloatingTextManager.Spawn(disp.transform.position, "Su Sebili Kuruldu!", new Color(0.84f, 0.96f, 1f));
        }
        else if (selectedBuildIndex == 5)
        {
            // DEPOZİTOLU AKILLI EKO-OTOMAT
            GameObject vend = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vend.name = "Akilli_Eko_Otomat";
            vend.transform.position = previewObject.transform.position;
            vend.transform.rotation = previewObject.transform.rotation;
            vend.transform.localScale = new Vector3(1.4f, 1.9f, 1.0f);

            Color col = new Color(0.24f, 0.82f, 0.50f);
            vend.GetComponent<Renderer>().material.color = col;

            PlacedBinMarker marker = vend.AddComponent<PlacedBinMarker>();
            marker.originalColor = col;
            marker.refundAmount = 55;

            NavMeshObstacle obs = vend.AddComponent<NavMeshObstacle>();
            obs.carving = true;
            vend.AddComponent<SmartEcoVendingDevice>();
            FloatingTextManager.Spawn(vend.transform.position, "Eko-Otomat Aktif!", new Color(0.80f, 0.97f, 0.85f));
        }

        if (!Input.GetKey(KeyCode.LeftShift) || RecyclingBin.SchoolBudget < GetEffectiveBuildCost(selectedBuildIndex))
        {
            CancelPlacement();
            CloseAllBottomDrawers();
        }
    }

    public void CancelPlacement()
    {
        RestoreHoveredBinColor();
        IsPlacing = false;
        isRemoveMode = false;
        selectedBuildIndex = -1;
        BlockUnitInputThisFrame = true;

        if (previewObject != null)
        {
            Destroy(previewObject);
        }
    }

    public static bool IsMouseOverAnyHUD()
    {
        if (SchoolSkillTree.IsTreeWindowOpen) return true;

        float guiY = Screen.height - Input.mousePosition.y;
        float guiX = Input.mousePosition.x;

        if (guiX > Screen.width - 300f && guiY < 105f) return true;

        if (guiY > Screen.height - 58f && Mathf.Abs(guiX - Screen.width * 0.5f) < 470f)
            return true;

        if (ActiveDrawer == BottomDrawerType.Bins && guiY > Screen.height - 115f && Mathf.Abs(guiX - Screen.width * 0.5f) < 375f)
            return true;

        if ((ActiveDrawer == BottomDrawerType.Workshops || ActiveDrawer == BottomDrawerType.Management)
            && guiY > Screen.height - 155f && Mathf.Abs(guiX - Screen.width * 0.5f) < 410f)
            return true;

        if (RTSUnitController.IsUnitDrawerOpen && guiY > Screen.height - 115f && Mathf.Abs(guiX - Screen.width * 0.5f) < 325f)
            return true;

        if (RecyclingBin.SelectedBinForInspection != null && guiY > Screen.height - 110f && Mathf.Abs(guiX - Screen.width * 0.5f) < 225f)
            return true;

        return false;
    }

    public static bool IsMouseOverTopUI()
    {
        return IsMouseOverAnyHUD();
    }

    void OnGUI()
    {
        EnsureCleanStyles();

        // 1. SAĞ ÜST: Gerçek Zamanlı Saat, Haftalık Takvim ve Hız Kartı
        if (SchoolRTSManager.Instance != null)
        {
            SchoolRTSManager.Instance.DrawTopRightClockCard();
        }

        // 2. ALT ORTA: Tek Minimalist Cloud White Ana Kontrol Barı
        float dockW = 910f;
        float dockH = 42f;
        float dockX = (Screen.width - dockW) * 0.5f;
        float dockY = Screen.height - dockH - 12f;

        DrawCleanPanel(new Rect(dockX, dockY, dockW, dockH), CloudWhite);

        // Sol: The Sims Tarzı Kat Seçici
        if (SchoolFloorFocus.Instance != null)
        {
            if (DrawCleanButton(new Rect(dockX + 8f, dockY + 6f, 26f, 30f), "▼", SoftButtonBg))
                SchoolFloorFocus.Instance.StepFloorDown();

            GUI.Label(new Rect(dockX + 36f, dockY + 9f, 74f, 24f), SchoolFloorFocus.Instance.GetCurrentFloorLabel(), textCenterStyle);

            if (DrawCleanButton(new Rect(dockX + 112f, dockY + 6f, 26f, 30f), "▲", SoftButtonBg))
                SchoolFloorFocus.Instance.StepFloorUp();
        }

        // Orta: Bütçe, Gelişim Puanı (P), Bilinç, Moral ve Akademik Başarı
        float aware = (SchoolRTSManager.Instance != null) ? SchoolRTSManager.Instance.studentEcoAwareness : 50f;
        float morale = (SchoolCoreSystems.Instance != null) ? SchoolCoreSystems.Instance.studentMorale : 78f;
        float acad = (SchoolCoreSystems.Instance != null) ? SchoolCoreSystems.Instance.academicSuccess : 84f;

        string summary = $"{RecyclingBin.SchoolBudget} TL  •  {RecyclingBin.TotalRecyclingScore} P  •  Bilinç %{aware:F0}  •  Moral %{morale:F0}  •  Akad. %{acad:F0}";
        GUI.Label(new Rect(dockX + 148f, dockY + 9f, 360f, 24f), summary, textStyle);

        // Sağ: 4 Minimalist Menü Butonu (İnşa & Kutu | Atölyeler | Yönetim | Gelişim Ağacı [K])
        float bY = dockY + 6f;

        if (DrawCleanButton(new Rect(dockX + 512f, bY, 88f, 30f),
            ActiveDrawer == BottomDrawerType.Bins ? "İnşa ▲" : "İnşa ▼",
            (ActiveDrawer == BottomDrawerType.Bins || IsPlacing) ? ActiveTabBg : SoftButtonBg))
        {
            ToggleDrawer(BottomDrawerType.Bins);
        }

        if (DrawCleanButton(new Rect(dockX + 606f, bY, 96f, 30f),
            ActiveDrawer == BottomDrawerType.Workshops ? "Atölyeler ▲" : "Atölyeler ▼",
            ActiveDrawer == BottomDrawerType.Workshops ? ActiveTabBg : SoftButtonBg))
        {
            ToggleDrawer(BottomDrawerType.Workshops);
        }

        if (DrawCleanButton(new Rect(dockX + 708f, bY, 90f, 30f),
            ActiveDrawer == BottomDrawerType.Management ? "Yönetim ▲" : "Yönetim ▼",
            ActiveDrawer == BottomDrawerType.Management ? ActiveTabBg : SoftButtonBg))
        {
            ToggleDrawer(BottomDrawerType.Management);
        }

        bool hasActiveRd = SchoolSkillTree.Instance != null && SchoolSkillTree.Instance.activeResearch != null;
        string treeBtnTxt = "Ar-Ge [K]";
        if (hasActiveRd)
        {
            int rdPct = Mathf.Clamp(Mathf.RoundToInt((SchoolSkillTree.Instance.activeResearchProgress / SchoolSkillTree.Instance.activeResearch.researchSeconds) * 100f), 0, 100);
            treeBtnTxt = $"Ar-Ge %{rdPct}";
        }

        Color treeCol = SchoolSkillTree.IsTreeWindowOpen
            ? ActiveTabBg
            : (hasActiveRd ? new Color(0.99f, 0.90f, 0.68f) : new Color(0.84f, 0.94f, 0.88f));
        if (DrawCleanButton(new Rect(dockX + 804f, bY, 98f, 30f), treeBtnTxt, treeCol))
        {
            SchoolSkillTree.ToggleWindow();
        }

        if (SchoolSkillTree.IsTreeWindowOpen) return;

        if (ActiveDrawer == BottomDrawerType.Bins)
        {
            DrawBinsAndDevicesDrawer(dockY);
        }
        else if (ActiveDrawer == BottomDrawerType.Workshops)
        {
            DrawWorkshopsAndDepotDrawer(dockY);
        }
        else if (ActiveDrawer == BottomDrawerType.Management)
        {
            DrawManagementDrawer(dockY);
        }
    }

    void DrawBinsAndDevicesDrawer(float dockY)
    {
        float popW = 730f;
        float popH = 46f;
        float popX = (Screen.width - popW) * 0.5f;
        float popY = dockY - popH - 6f;

        DrawCleanPanel(new Rect(popX, popY, popW, popH), CloudWhite);

        int freeStock = (SchoolCoreSystems.Instance != null) ? SchoolCoreSystems.Instance.freeProducedBins : 0;
        int effBinCost = GetEffectiveBuildCost(0);
        string priceTag = (freeStock > 0) ? $"0TL[{freeStock}]" : $"{effBinCost}TL";

        float bW = 94f;
        float bH = 32f;
        float sp = 6f;
        float sx = popX + 10f;

        // 4 Geri Dönüşüm Kutusu
        for (int i = 0; i < 4; i++)
        {
            Color c = (selectedBuildIndex == i)
                ? Color.Lerp(binColors[i], Color.white, 0.35f)
                : Color.Lerp(binColors[i], Color.white, 0.75f);

            if (DrawCleanButton(new Rect(sx + i * (bW + sp), popY + 7f, bW, bH), $"{binNames[i]} ({priceTag})", c))
            {
                StartPlacement(i);
            }
        }

        // 5. Su Sebili (Skill Tree'den açılınca aktif!)
        bool waterUnlocked = SchoolSkillTree.IsUnlocked(SkillId.WaterDispenserUnlock);
        Color wCol = !waterUnlocked ? new Color(0.90f, 0.91f, 0.93f) : (selectedBuildIndex == 4 ? ActiveTabBg : new Color(0.84f, 0.95f, 1f));
        string wTxt = waterUnlocked ? $"Su Sebili ({waterDispenserCost})" : "Su Sebili [K]";
        if (DrawCleanButton(new Rect(sx + 4 * (bW + sp), popY + 7f, 108f, bH), wTxt, wCol))
        {
            if (waterUnlocked) StartPlacement(4);
            else SchoolSkillTree.ToggleWindow();
        }

        // 6. Eko-Otomat (Sanayi Doktrini Kademe 3'ten açılınca aktif!)
        bool vendUnlocked = SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract);
        Color vCol = !vendUnlocked ? new Color(0.90f, 0.91f, 0.93f) : (selectedBuildIndex == 5 ? ActiveTabBg : new Color(0.82f, 0.96f, 0.86f));
        string vTxt = vendUnlocked ? $"Eko-Otomat ({ecoVendingCost})" : "Eko-Otomat [K]";
        if (DrawCleanButton(new Rect(sx + 4 * (bW + sp) + 114f, popY + 7f, 114f, bH), vTxt, vCol))
        {
            if (vendUnlocked) StartPlacement(5);
            else SchoolSkillTree.ToggleWindow();
        }

        // 7. Sil (Kaldır)
        Color remCol = isRemoveMode ? new Color(0.98f, 0.72f, 0.72f) : new Color(0.96f, 0.88f, 0.88f);
        if (DrawCleanButton(new Rect(sx + 4 * (bW + sp) + 234f, popY + 7f, 76f, bH), "Sil [X]", remCol))
        {
            StartRemoveMode();
        }
    }

    void DrawWorkshopsAndDepotDrawer(float dockY)
    {
        float popW = 790f;
        float popH = 86f;
        float popX = (Screen.width - popW) * 0.5f;
        float popY = dockY - popH - 6f;

        DrawCleanPanel(new Rect(popX, popY, popW, popH), CloudWhite);

        WasteStorageDepot depot = WasteStorageDepot.Instance;
        SchoolCoreSystems core = SchoolCoreSystems.Instance;
        if (depot == null || core == null) return;

        string stockLine = $"Depo: Plst {depot.GetStock(WasteType.Plastic)}Kg • Kğt {depot.GetStock(WasteType.Paper)}Kg • Cam {depot.GetStock(WasteType.Glass)}Kg • Org {depot.GetStock(WasteType.Organic)}Kg  |  Sensör: {core.smartSensorStock} • Kutu: {core.freeProducedBins} • Bot: {CleanBotAgent.AllBots.Count}";
        GUI.Label(new Rect(popX + 12f, popY + 8f, 515f, 22f), stockLine, textStyle);

        int rawRate = SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract) ? 15 : 10;
        if (depot.TotalCleanStock > 0)
        {
            if (DrawCleanButton(new Rect(popX + 530f, popY + 6f, 108f, 26f), $"Ham Sat (+{depot.TotalCleanStock * rawRate})", SoftButtonBg))
            {
                depot.SellAllRawMaterialsToMunicipality();
            }
        }

        // FRC 7444 Bot Üretimi & Aktif Kata Robot Gönderme!
        if (SchoolSkillTree.IsUnlocked(SkillId.CleanBotUnlock))
        {
            int curFl = (SchoolFloorFocus.Instance != null && SchoolFloorFocus.Instance.CurrentFloorIndex < 4)
                ? SchoolFloorFocus.Instance.CurrentFloorIndex : 0;
            if (DrawCleanButton(new Rect(popX + 644f, popY + 6f, 134f, 26f), "+ 7444-Bot (140 TL)", new Color(0.80f, 0.95f, 0.98f)))
            {
                core.TryBuildAdditionalCleanBot(curFl);
            }
        }
        else if (depot.contaminatedStockKg > 0)
        {
            if (DrawCleanButton(new Rect(popX + 644f, popY + 6f, 134f, 26f), $"Kirli Sil ({depot.contaminatedStockKg}Kg)", new Color(0.98f, 0.80f, 0.80f)))
            {
                depot.DisposeContaminatedWasteByFee();
            }
        }

        DrawSingleWorkshopButton(new Rect(popX + 12f, popY + 42f, 250f, 36f), core.plasticLab, "Plastik 3D", "Kutu/TL");
        DrawSingleWorkshopButton(new Rect(popX + 270f, popY + 42f, 250f, 36f), core.compostLab, "Kompost", "Gübre TL");
        DrawSingleWorkshopButton(new Rect(popX + 528f, popY + 42f, 250f, 36f), core.roboticsLab, "Robot Lab", "Sensör");
    }

    void DrawSingleWorkshopButton(Rect r, WorkshopStation ws, string shortName, string recipe)
    {
        if (ws == null || SchoolCoreSystems.Instance == null) return;

        if (!ws.isUnlocked)
        {
            if (DrawCleanButton(r, $"{shortName} Kur ({ws.buildCost} TL)", SoftButtonBg))
            {
                SchoolCoreSystems.Instance.TryUnlockWorkshop(ws);
            }
            return;
        }

        // Atölye açıksa sol tarafta durumu, sağ tarafında Seviye Yükseltme (Sv.2 / Sv.3) butonu yer alır!
        bool canUpgradeMore = ws.stationLevel < 3;
        float statusW = canUpgradeMore ? (r.width - 78f) : r.width;
        Rect statusRect = new Rect(r.x, r.y, statusW, r.height);

        if (ws.isBroken)
        {
            DrawCleanButton(statusRect, $"{shortName} Sv.{ws.stationLevel}: ARIZALI!", new Color(0.99f, 0.76f, 0.76f));
        }
        else
        {
            int pct = Mathf.Clamp(Mathf.RoundToInt((ws.currentProgress / ws.cycleDuration) * 100f), 0, 100);
            string state = ws.HasRequiredInputs() ? $"%{pct}" : "Stok Yok";
            DrawCleanButton(statusRect, $"{shortName} Sv.{ws.stationLevel} • {state}", new Color(0.84f, 0.94f, 0.86f));
        }

        if (canUpgradeMore)
        {
            int upgCost = ws.GetNextUpgradeCost();
            Rect upgRect = new Rect(r.x + statusW + 4f, r.y, 74f, r.height);
            Color upgCol = (RecyclingBin.SchoolBudget >= upgCost) ? new Color(0.82f, 0.91f, 0.99f) : SoftButtonBg;
            if (DrawCleanButton(upgRect, $"Sv.{ws.stationLevel + 1}\n({upgCost})", upgCol))
            {
                ws.TryUpgradeLevel();
            }
        }
    }

    void DrawManagementDrawer(float dockY)
    {
        SchoolCoreSystems core = SchoolCoreSystems.Instance;
        if (core == null) return;

        float popW = 760f;
        float popH = 86f;
        float popX = (Screen.width - popW) * 0.5f;
        float popY = dockY - popH - 6f;

        DrawCleanPanel(new Rect(popX, popY, popW, popH), CloudWhite);

        if (DrawCleanButton(new Rect(popX + 12f, popY + 6f, 236f, 26f), "Ekip & Öğrenci Kulüpleri", managementSubTab == 0 ? ActiveTabBg : SoftButtonBg))
            managementSubTab = 0;
        if (DrawCleanButton(new Rect(popX + 262f, popY + 6f, 236f, 26f), "Altyapı & Okul Politikaları", managementSubTab == 1 ? ActiveTabBg : SoftButtonBg))
            managementSubTab = 1;
        if (DrawCleanButton(new Rect(popX + 512f, popY + 6f, 236f, 26f), "Müdür Megafonu (Anonslar)", managementSubTab == 2 ? ActiveTabBg : SoftButtonBg))
            managementSubTab = 2;

        float rowY = popY + 42f;

        if (managementSubTab == 0)
        {
            int jCount = core.CountUnitsByRole(UnitRole.Janitor);
            int eCount = core.CountUnitsByRole(UnitRole.EcoClubStudent);
            int tCount = core.CountUnitsByRole(UnitRole.TechClubStudent);

            if (DrawCleanButton(new Rect(popX + 12f, rowY, 178f, 36f), $"+ Hademe ({core.janitorHireCost}TL) [{jCount}]", SoftButtonBg))
                core.TrySpawnUnit(UnitRole.Janitor, core.janitorHireCost);

            if (DrawCleanButton(new Rect(popX + 194f, rowY, 58f, 36f), "- Çıkar", jCount > 0 ? new Color(0.98f, 0.86f, 0.86f) : SoftButtonBg) && jCount > 0)
                core.DismissOneJanitor();

            if (DrawCleanButton(new Rect(popX + 260f, rowY, 240f, 36f), $"+ Çevre Kulübü ({core.ecoClubEquipCost} TL | 0 Maaş) [{eCount}]", new Color(0.86f, 0.95f, 0.88f)))
                core.TrySpawnUnit(UnitRole.EcoClubStudent, core.ecoClubEquipCost);

            if (DrawCleanButton(new Rect(popX + 508f, rowY, 240f, 36f), $"+ Teknik Kulüp ({core.techClubEquipCost} TL | Ar-Ge+) [{tCount}]", new Color(0.98f, 0.91f, 0.82f)))
                core.TrySpawnUnit(UnitRole.TechClubStudent, core.techClubEquipCost);
        }
        else if (managementSubTab == 1)
        {
            float bw = 142f;
            float sp = 6.5f;
            float sx = popX + 12f;

            string canteenLbl = !core.greenCanteenUnlocked
                ? "Yeşil Kantin (140)"
                : (core.greenCanteenActive ? "Kantin: Yeşil ✓" : "Kantin: Serbest");
            Color cCol = (core.greenCanteenUnlocked && core.greenCanteenActive) ? new Color(0.80f, 0.94f, 0.83f) : SoftButtonBg;
            if (DrawCleanButton(new Rect(sx, rowY, bw, 36f), canteenLbl, cCol))
                core.ToggleOrUnlockGreenCanteen();

            string portLbl = core.portionPlanningActive ? "Porsiyon Planı ✓" : "Porsiyon Planı (120)";
            if (DrawCleanButton(new Rect(sx + (bw + sp), rowY, bw, 36f), portLbl, core.portionPlanningActive ? new Color(0.80f, 0.94f, 0.83f) : SoftButtonBg))
                core.TryUnlockPortionPlanning();

            string chuteLbl = core.wasteChuteInstalled ? "Kat Şutları ✓" : "Kat Şutu Kur (200)";
            if (DrawCleanButton(new Rect(sx + 2 * (bw + sp), rowY, bw, 36f), chuteLbl, core.wasteChuteInstalled ? new Color(0.80f, 0.94f, 0.83f) : SoftButtonBg))
                core.TryInstallWasteChutes();

            string bigBinLbl = core.upgradedBinCapacity ? "Büyük Kutular ✓" : "Büyük Kutu (170)";
            if (DrawCleanButton(new Rect(sx + 3 * (bw + sp), rowY, bw, 36f), bigBinLbl, core.upgradedBinCapacity ? new Color(0.80f, 0.94f, 0.83f) : SoftButtonBg))
                core.TryUnlockBigBins();

            if (DrawCleanButton(new Rect(sx + 4 * (bw + sp), rowY, bw, 36f), "Seminer Ver (100)", new Color(0.85f, 0.92f, 0.99f)))
                core.TryHoldEcoSeminar();
        }
        else if (managementSubTab == 2)
        {
            string bellLbl = core.earlyBellCooldown > 0f
                ? $"Erken Zil ({Mathf.CeilToInt(core.earlyBellCooldown)}sn)"
                : "Erken Ders Zili (Teneffüs Bitir)";
            if (DrawCleanButton(new Rect(popX + 12f, rowY, 240f, 36f), bellLbl, core.earlyBellCooldown > 0f ? SoftButtonBg : new Color(0.99f, 0.87f, 0.78f)))
                core.TriggerEarlyBellAnnouncement();

            string mobLbl = core.mobilizationTimer > 0f
                ? $"Seferberlik Aktif! ({Mathf.CeilToInt(core.mobilizationTimer)}sn)"
                : (core.mobilizationCooldown > 0f ? $"Seferberlik ({Mathf.CeilToInt(core.mobilizationCooldown)}sn)" : "Temizlik Seferberliği (1.85x Hız)");
            if (DrawCleanButton(new Rect(popX + 260f, rowY, 240f, 36f), mobLbl, core.mobilizationTimer > 0f ? new Color(0.78f, 0.94f, 0.82f) : SoftButtonBg))
                core.TriggerMobilizationAnnouncement();

            string musLbl = core.musicBroadcastCooldown > 0f
                ? $"Müzik Yayını ({Mathf.CeilToInt(core.musicBroadcastCooldown)}sn)"
                : "Teneffüs Müziği (40 TL | +14 Moral)";
            if (DrawCleanButton(new Rect(popX + 508f, rowY, 240f, 36f), musLbl, new Color(0.86f, 0.92f, 0.99f)))
                core.TriggerMusicBroadcast();
        }
    }
}
