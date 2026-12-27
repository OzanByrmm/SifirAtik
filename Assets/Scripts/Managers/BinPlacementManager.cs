using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;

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
    public static BinPlacementManager Instance { get; private set; }

    public static bool IsPlacing { get; private set; } = false;
    public static bool BlockUnitInputThisFrame { get; private set; } = false;

    public static bool IsBinDrawerOpen = false;
    public static BottomDrawerType ActiveDrawer { get; private set; } = BottomDrawerType.None;
    private int managementSubTab = 0;

    [Header("Geliştirici Ayarları")]
    public bool allowDebugHotkeys = false;

    public static void ResetStaticState()
    {
        IsPlacing = false;
        BlockUnitInputThisFrame = false;
        IsBinDrawerOpen = false;
        ActiveDrawer = BottomDrawerType.None;
    }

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

    public int SelectedBuildIndex => selectedBuildIndex;
    public bool IsRemoveMode => isRemoveMode;
    public int ManagementSubTab => managementSubTab;
    public void SetManagementSubTab(int tab) { managementSubTab = Mathf.Clamp(tab, 0, 3); }
    public string[] BinNames => binNames;
    public Color[] BinColors => binColors;

    public void ToggleDrawer(BottomDrawerType target)
    {
        if (ProgressionTreeCanvasUI.Instance != null && ProgressionTreeCanvasUI.Instance.IsOpen)
            ProgressionTreeCanvasUI.Instance.SetOpen(false);
        else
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

    public int GetEffectiveBuildCost(int buildIdx)
    {
        if (buildIdx >= 0 && buildIdx < 4)
        {
            if (SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.freeProducedBins > 0)
                return 0;
            float mult = 1f;
            if (SchoolProgressionTree.IsNodeUnlocked("M1")) mult *= 0.85f;
            if (SchoolSkillTree.IsUnlocked(SkillId.WaterDispenserUnlock)) mult *= 0.7f;
            return Mathf.RoundToInt(binCost * mult);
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

    void Awake()
    {
        Instance = this;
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
        if (GameStateManager.IsAnyFullscreenModalOpen) return;

        if (Input.GetKeyDown(KeyCode.Alpha1)) StartPlacement(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) StartPlacement(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) StartPlacement(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) StartPlacement(3);
        if (Input.GetKeyDown(KeyCode.X)) StartRemoveMode();
        if (allowDebugHotkeys && Input.GetKeyDown(KeyCode.T)) SpawnRandomWaste();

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
        WasteItem.Spawn((WasteType)Random.Range(0, 4), new Vector3(Random.Range(-15f, 15f), 0.25f, Random.Range(-10f, 10f)));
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
            AttachBinLidVisual(newBin);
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

    public static void ClearAllPlacedObjectsForLoad()
    {
        PlacedBinMarker[] markers = FindObjectsByType<PlacedBinMarker>();
        for (int i = 0; i < markers.Length; i++)
        {
            if (markers[i] != null)
                Destroy(markers[i].gameObject);
        }
    }

    public RecyclingBin SpawnBinAtWorldPos(WasteType type, Vector3 pos, float rotY = 0f, int count = 0, bool contam = false, bool sensor = false)
    {
        int idx = Mathf.Clamp((int)type, 0, 3);
        GameObject newBin = (binPrefab != null)
            ? Instantiate(binPrefab, pos, Quaternion.Euler(0f, rotY, 0f))
            : GameObject.CreatePrimitive(PrimitiveType.Cube);

        if (binPrefab == null)
        {
            newBin.transform.position = pos;
            newBin.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            newBin.transform.localScale = new Vector3(0.9f, 1.1f, 0.9f);
        }

        newBin.name = $"{binNames[idx]} Kutusu";
        Color targetColor = binColors[idx];
        Renderer rend = newBin.GetComponentInChildren<Renderer>();
        if (rend != null) rend.material.color = targetColor;

        PlacedBinMarker marker = newBin.GetComponent<PlacedBinMarker>();
        if (marker == null) marker = newBin.AddComponent<PlacedBinMarker>();
        marker.originalColor = targetColor;
        marker.refundAmount = binRefund;

        RecyclingBin binComp = newBin.GetComponent<RecyclingBin>();
        if (binComp == null) binComp = newBin.AddComponent<RecyclingBin>();
        binComp.acceptedType = type;
        binComp.currentCount = Mathf.Max(0, count);
        binComp.isContaminated = contam;
        binComp.hasSmartSensor = sensor;
        if (sensor) binComp.InspectAndUpdateStatus();
        AttachBinLidVisual(newBin);
        return binComp;
    }

    void AttachBinLidVisual(GameObject binObj)
    {
        if (binObj == null || binObj.transform.Find("BinLid") != null) return;

        GameObject lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lid.name = "BinLid";
        Destroy(lid.GetComponent<Collider>());
        lid.transform.SetParent(binObj.transform, false);
        lid.transform.localPosition = new Vector3(0f, 0.54f, 0f);
        lid.transform.localScale = new Vector3(1.06f, 0.12f, 1.06f);
        lid.GetComponent<Renderer>().material.color = new Color(0.18f, 0.21f, 0.26f);

        GameObject slot = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slot.name = "BinSlotBar";
        Destroy(slot.GetComponent<Collider>());
        slot.transform.SetParent(lid.transform, false);
        slot.transform.localPosition = new Vector3(0f, 0.48f, 0f);
        slot.transform.localScale = new Vector3(0.58f, 0.32f, 0.26f);
        slot.GetComponent<Renderer>().material.color = new Color(0.06f, 0.08f, 0.11f);
    }

    public void SpawnDeviceAtWorldPos(int buildIndex, Vector3 pos, float rotY = 0f)
    {
        if (buildIndex == 4)
        {
            GameObject disp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disp.name = "Aritmali_Su_Sebili";
            disp.transform.position = pos;
            disp.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            disp.transform.localScale = new Vector3(0.85f, 0.9f, 0.85f);

            Color col = new Color(0.35f, 0.82f, 0.96f);
            disp.GetComponent<Renderer>().material.color = col;

            PlacedBinMarker marker = disp.AddComponent<PlacedBinMarker>();
            marker.originalColor = col;
            marker.refundAmount = 35;

            NavMeshObstacle obs = disp.AddComponent<NavMeshObstacle>();
            obs.carving = true;
            disp.AddComponent<WaterDispenserDevice>();
        }
        else if (buildIndex == 5)
        {
            GameObject vend = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vend.name = "Akilli_Eko_Otomat";
            vend.transform.position = pos;
            vend.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            vend.transform.localScale = new Vector3(1.4f, 1.9f, 1.0f);

            Color col = new Color(0.24f, 0.82f, 0.50f);
            vend.GetComponent<Renderer>().material.color = col;

            PlacedBinMarker marker = vend.AddComponent<PlacedBinMarker>();
            marker.originalColor = col;
            marker.refundAmount = 55;

            NavMeshObstacle obs = vend.AddComponent<NavMeshObstacle>();
            obs.carving = true;
            vend.AddComponent<SmartEcoVendingDevice>();
        }
    }

    public static bool IsMouseOverAnyHUD()
    {
        if (GameStateManager.IsAnyFullscreenModalOpen) return true;
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    public static bool IsMouseOverTopUI()
    {
        return IsMouseOverAnyHUD();
    }
}
