using UnityEngine;

public class PlacedBinMarker : MonoBehaviour
{
    public Color originalColor;
}

public class BinPlacementManager : MonoBehaviour
{
    public static bool IsPlacing { get; private set; } = false;
    public static bool BlockUnitInputThisFrame { get; private set; } = false;

    [Header("Referanslar")]
    public Camera mainCamera;
    public GameObject binPrefab;
    public LayerMask groundLayer = ~0;

    [Header("Ekonomi / Kutu Maliyeti")]
    public int binCost = 50;
    public int binRefund = 25;

    [Header("Grid (Izgara) Ayarları")]
    public bool useGridSnap = true;
    public float gridSize = 1f;
    public float checkRadius = 0.45f;

    private GameObject previewObject;
    private Renderer previewRenderer;
    private int selectedBinIndex = -1;
    private bool isRemoveMode = false;
    private PlacedBinMarker hoveredBin = null;

    // Alttaki "Kutular" çekmecesi açık mı?
    public static bool IsBinDrawerOpen = false;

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

    // Cloud White renk paleti
    public static readonly Color CloudWhite = new Color(0.976f, 0.980f, 0.988f, 0.96f);
    public static readonly Color CloudBorder = new Color(0.84f, 0.86f, 0.90f, 1f);
    public static readonly Color SoftButtonBg = new Color(0.93f, 0.94f, 0.96f, 1f);
    public static readonly Color DarkSlateText = new Color(0.15f, 0.18f, 0.24f, 1f);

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
            smallCenterStyle.normal.textColor = new Color(0.32f, 0.36f, 0.42f);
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
            PlaceBin();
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

    public void StartPlacement(int binIndex)
    {
        if (binPrefab == null) return;

        if (RecyclingBin.SchoolBudget < binCost)
        {
            Debug.LogWarning($"Bütçe yetersiz! ({binCost} TL gerekli)");
            return;
        }

        CancelPlacement();

        selectedBinIndex = binIndex;
        isRemoveMode = false;
        IsPlacing = true;
        BlockUnitInputThisFrame = true;

        previewObject = Instantiate(binPrefab);
        previewObject.name = "Preview_Bin";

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
                    RecyclingBin.SchoolBudget += binRefund;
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

            float halfHeight = previewObject.transform.localScale.y * 0.5f;
            pos.y = groundPoint.y + halfHeight;

            previewObject.transform.position = pos;
            previewObject.transform.rotation = Quaternion.Euler(0f, currentRotationY, 0f);

            Collider[] overlaps = Physics.OverlapSphere(pos, checkRadius);
            canPlaceHere = (RecyclingBin.SchoolBudget >= binCost);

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

    void PlaceBin()
    {
        if (RecyclingBin.SchoolBudget < binCost)
        {
            CancelPlacement();
            return;
        }

        BlockUnitInputThisFrame = true;
        RecyclingBin.SchoolBudget -= binCost;

        GameObject newBin = Instantiate(
            binPrefab, 
            previewObject.transform.position, 
            previewObject.transform.rotation
        );
        newBin.name = $"{binNames[selectedBinIndex]} Kutusu";

        Color targetColor = binColors[selectedBinIndex];
        Renderer rend = newBin.GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            rend.material.color = targetColor;
        }

        PlacedBinMarker marker = newBin.AddComponent<PlacedBinMarker>();
        marker.originalColor = targetColor;

        RecyclingBin binComp = newBin.GetComponent<RecyclingBin>();
        if (binComp == null) binComp = newBin.AddComponent<RecyclingBin>();
        binComp.acceptedType = (WasteType)selectedBinIndex;

        if (!Input.GetKey(KeyCode.LeftShift) || RecyclingBin.SchoolBudget < binCost)
        {
            CancelPlacement();
            IsBinDrawerOpen = false;
        }
    }

    public void CancelPlacement()
    {
        RestoreHoveredBinColor();
        IsPlacing = false;
        isRemoveMode = false;
        selectedBinIndex = -1;
        BlockUnitInputThisFrame = true;

        if (previewObject != null)
        {
            Destroy(previewObject);
        }
    }

    // Fare Sağ Üstteki küçük saat kartının veya Alt Ortadaki küçük panelin üzerinde mi?
    public static bool IsMouseOverAnyHUD()
    {
        float guiY = Screen.height - Input.mousePosition.y;
        float guiX = Input.mousePosition.x;

        // 1. Sağ üst saat kartı (250x64)
        if (guiX > Screen.width - 270f && guiY < 80f) return true;

        // 2. Alt orta ana bar ve açık çekmeceler
        float bottomZoneHeight = (IsBinDrawerOpen || RTSUnitController.IsUnitDrawerOpen) ? 125f : 58f;
        if (guiY > Screen.height - bottomZoneHeight && Mathf.Abs(guiX - Screen.width * 0.5f) < 340f)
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

        // 1. SAĞ ÜST: Sadece Gerçek Zamanlı Saat ve Hız Kartı
        if (SchoolRTSManager.Instance != null)
        {
            SchoolRTSManager.Instance.DrawTopRightClockCard();
        }

        // 2. ALT ORTA: Tek Ana Kontrol Barı (Solunda: Kat Değiştirici | Ortasında: Bütçe, Puan, Bilinç | Sağında: Kutular)
        float dockW = 620f;
        float dockH = 42f;
        float dockX = (Screen.width - dockW) * 0.5f;
        float dockY = Screen.height - dockH - 12f;

        DrawCleanPanel(new Rect(dockX, dockY, dockW, dockH), CloudWhite);

        // Sol Kısım: The Sims Tarzı Minimalist Kat Seçici (▼ Zemin Kat ▲)
        if (SchoolFloorFocus.Instance != null)
        {
            if (DrawCleanButton(new Rect(dockX + 8f, dockY + 6f, 28f, 30f), "▼", SoftButtonBg))
                SchoolFloorFocus.Instance.StepFloorDown();

            GUI.Label(new Rect(dockX + 38f, dockY + 9f, 76f, 24f), SchoolFloorFocus.Instance.GetCurrentFloorLabel(), textCenterStyle);

            if (DrawCleanButton(new Rect(dockX + 116f, dockY + 6f, 28f, 30f), "▲", SoftButtonBg))
                SchoolFloorFocus.Instance.StepFloorUp();
        }

        // Orta Kısım: Bütçe, Puan ve Çevre Bilinci
        float aware = (SchoolRTSManager.Instance != null) ? SchoolRTSManager.Instance.studentEcoAwareness : 50f;
        string summary = $"{RecyclingBin.SchoolBudget} TL   •   {RecyclingBin.TotalRecyclingScore} Puan   •   Bilinç %{aware:F0}";
        GUI.Label(new Rect(dockX + 162f, dockY + 9f, 320f, 24f), summary, textStyle);

        // Sağ Kısım: "[ Kutular ]" açılır menü butonu
        Color drawerBtnCol = (IsBinDrawerOpen || IsPlacing) ? new Color(0.84f, 0.91f, 0.98f) : SoftButtonBg;
        string drawerLabel = IsBinDrawerOpen ? "Kutular ▲" : "Kutular ▼";
        if (DrawCleanButton(new Rect(dockX + dockW - 114f, dockY + 6f, 104f, 30f), drawerLabel, drawerBtnCol))
        {
            IsBinDrawerOpen = !IsBinDrawerOpen;
            if (!IsBinDrawerOpen && IsPlacing)
                CancelPlacement();
        }

        // 3. EĞER "KUTULAR" BUTONUNA BASILDIYSA -> Hemen üstünde zarif küçük seçenekler açılır!
        if (IsBinDrawerOpen)
        {
            float popW = 470f;
            float popH = 44f;
            float popX = (Screen.width - popW) * 0.5f;
            float popY = dockY - popH - 6f;

            DrawCleanPanel(new Rect(popX, popY, popW, popH), CloudWhite);

            float bW = 84f;
            float bH = 30f;
            float spacing = 7f;
            float startX = popX + 11f;

            for (int i = 0; i < 4; i++)
            {
                Color c = (selectedBinIndex == i)
                    ? Color.Lerp(binColors[i], Color.white, 0.35f)
                    : Color.Lerp(binColors[i], Color.white, 0.75f);

                if (DrawCleanButton(new Rect(startX + i * (bW + spacing), popY + 7f, bW, bH), $"{binNames[i]} ({binCost})", c))
                {
                    StartPlacement(i);
                }
            }

            Color remCol = isRemoveMode ? new Color(0.98f, 0.72f, 0.72f) : new Color(0.96f, 0.88f, 0.88f);
            if (DrawCleanButton(new Rect(startX + 4 * (bW + spacing), popY + 7f, bW, bH), $"Sil (+{binRefund})", remCol))
            {
                StartRemoveMode();
            }
        }
    
    }
}