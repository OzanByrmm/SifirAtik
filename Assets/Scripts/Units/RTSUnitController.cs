using System.Collections.Generic;
using UnityEngine;

public enum UnitTaskMode
{
    None,
    Collect,
    AreaPlace
}

public class RTSUnitController : MonoBehaviour
{
    public static bool IsUnitDrawerOpen { get; private set; } = false;

    [Header("Referans")]
    public Camera mainCamera;

    [Header("Grup Yürüme Aralığı")]
    public float formationSpacing = 1.6f;

    [Header("Alan Görevi Ayarları")]
    public float baseAreaSize = 6.0f;
    public float extraSizePerWorker = 1.6f;
    public float areaDuration = 25f;
    public float gridSize = 1f;

    private List<SelectableUnit> selectedUnits = new List<SelectableUnit>();

    private bool isTaskPanelOpen = false;
    private UnitTaskMode currentTaskMode = UnitTaskMode.None;
    private GameObject areaPreviewObj;
    private Renderer areaPreviewRenderer;
    private bool canPlaceAreaHere = false;

    private Vector2 leftDragStartPos;
    private bool isLeftDragging = false;
    private bool validLeftClickStarted = false;

    private Vector2 rightDragStartPos;
    private bool isRightDragging = false;
    private bool validRightClickStarted = false;

    private Texture2D boxTexture;

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        boxTexture = new Texture2D(1, 1);
        boxTexture.SetPixel(0, 0, Color.white);
        boxTexture.Apply();

        CreateGeneralDumpsterIfNeeded();
    }

    void CreateGeneralDumpsterIfNeeded()
    {
        foreach (RecyclingBin b in RecyclingBin.AllBins)
        {
            if (b.isGeneralDumpster)
            {
                b.transform.position = new Vector3(-12f, 0.8f, -21f);
                return;
            }
        }

        GameObject dumpster = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dumpster.name = "Genel_Cop_Konteyneri";
        dumpster.transform.position = new Vector3(-12f, 0.8f, -21f);
        dumpster.transform.localScale = new Vector3(2.2f, 1.6f, 1.4f);

        Renderer rend = dumpster.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.material.color = new Color(0.32f, 0.34f, 0.36f);
        }

        RecyclingBin binComp = dumpster.AddComponent<RecyclingBin>();
        binComp.isGeneralDumpster = true;
    }

    void Update()
    {
        IsUnitDrawerOpen = (isTaskPanelOpen && selectedUnits.Count > 0);

        if (BinPlacementManager.IsPlacing || BinPlacementManager.BlockUnitInputThisFrame)
        {
            isLeftDragging = false;
            validLeftClickStarted = false;
            isRightDragging = false;
            validRightClickStarted = false;
            return;
        }

        if (currentTaskMode == UnitTaskMode.AreaPlace && selectedUnits.Count > 0)
        {
            if (AnySelectedUnitHasActiveArea())
            {
                SetTaskMode(UnitTaskMode.None);
                return;
            }

            isLeftDragging = false;
            validLeftClickStarted = false;

            UpdateAreaPreview();

            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                SetTaskMode(UnitTaskMode.None);
                return;
            }

            if (Input.GetMouseButtonDown(0) && canPlaceAreaHere && !BinPlacementManager.IsMouseOverAnyHUD())
            {
                ConfirmAreaPlacement();
                return;
            }
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (!BinPlacementManager.IsMouseOverAnyHUD())
            {
                leftDragStartPos = Input.mousePosition;
                validLeftClickStarted = true;
                isLeftDragging = false;
            }
            else
            {
                validLeftClickStarted = false;
                isLeftDragging = false;
            }
        }

        if (Input.GetMouseButton(0) && validLeftClickStarted)
        {
            if (Vector2.Distance(leftDragStartPos, Input.mousePosition) > 10f)
            {
                isLeftDragging = true;
            }
        }

        if (Input.GetMouseButtonUp(0) && validLeftClickStarted)
        {
            if (isLeftDragging) SelectUnitsInBox();
            else HandleSingleLeftClick();

            isLeftDragging = false;
            validLeftClickStarted = false;
        }

        if (Input.GetMouseButtonDown(1) && !BinPlacementManager.IsMouseOverAnyHUD())
        {
            rightDragStartPos = Input.mousePosition;
            validRightClickStarted = true;
            isRightDragging = false;
        }

        if (Input.GetMouseButton(1) && validRightClickStarted && currentTaskMode == UnitTaskMode.Collect)
        {
            if (Vector2.Distance(rightDragStartPos, Input.mousePosition) > 12f)
            {
                isRightDragging = true;
            }
        }

        if (Input.GetMouseButtonUp(1) && validRightClickStarted)
        {
            if (isRightDragging && currentTaskMode == UnitTaskMode.Collect)
            {
                AssignWasteInBoxToSelectedUnits();
            }
            else
            {
                HandleSingleRightClick();
            }
            isRightDragging = false;
            validRightClickStarted = false;
        }
    }

    bool AnySelectedUnitHasActiveArea()
    {
        foreach (SelectableUnit u in selectedUnits)
        {
            if (u != null && u.HasActiveAreaTask)
                return true;
        }
        return false;
    }

    bool AnySelectedUnitCarryingWaste()
    {
        foreach (SelectableUnit u in selectedUnits)
        {
            if (u != null && u.IsCarryingWaste)
                return true;
        }
        return false;
    }

    float GetCurrentAreaSize()
    {
        int count = Mathf.Max(1, selectedUnits.Count);
        return baseAreaSize + (count - 1) * extraSizePerWorker;
    }

    void SetTaskMode(UnitTaskMode mode)
    {
        currentTaskMode = mode;

        if (mode == UnitTaskMode.AreaPlace)
        {
            if (areaPreviewObj == null)
            {
                areaPreviewObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                areaPreviewObj.name = "CleaningArea_Preview";
                Destroy(areaPreviewObj.GetComponent<Collider>());
                areaPreviewRenderer = areaPreviewObj.GetComponent<Renderer>();
            }
        }
        else
        {
            if (areaPreviewObj != null)
            {
                Destroy(areaPreviewObj);
            }
        }
    }

    void UpdateAreaPreview()
    {
        if (areaPreviewObj == null) return;

        float size = GetCurrentAreaSize();
        areaPreviewObj.transform.localScale = new Vector3(size, 0.08f, size);

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 300f))
        {
            Vector3 pos = hit.point;
            if (gridSize > 0f)
            {
                pos.x = Mathf.Round(pos.x / gridSize) * gridSize;
                pos.z = Mathf.Round(pos.z / gridSize) * gridSize;
            }
            pos.y = hit.point.y + 0.05f;
            areaPreviewObj.transform.position = pos;

            canPlaceAreaHere = !ActiveCleaningArea.DoesOverlapAnyArea(pos, size);

            if (areaPreviewRenderer != null)
            {
                areaPreviewRenderer.material.color = canPlaceAreaHere
                    ? new Color(0.1f, 0.75f, 0.95f, 0.45f)
                    : new Color(0.95f, 0.2f, 0.2f, 0.55f);
            }
        }
    }

    void ConfirmAreaPlacement()
    {
        if (areaPreviewObj == null || selectedUnits.Count == 0 || !canPlaceAreaHere) return;

        float size = GetCurrentAreaSize();
        Vector3 areaPos = areaPreviewObj.transform.position;

        GameObject areaObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        areaObj.name = "Aktif_Temizlik_Alani";
        Destroy(areaObj.GetComponent<Collider>());
        areaObj.transform.position = areaPos;
        areaObj.transform.localScale = new Vector3(size, 0.06f, size);

        Renderer rend = areaObj.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.material.color = new Color(0.15f, 0.85f, 0.45f, 0.4f);
        }

        ActiveCleaningArea cleaningArea = areaObj.AddComponent<ActiveCleaningArea>();
        cleaningArea.Initialize(size, areaDuration);

        int count = selectedUnits.Count;
        int rowSize = Mathf.CeilToInt(Mathf.Sqrt(count));
        for (int i = 0; i < count; i++)
        {
            int row = i / rowSize;
            int col = i % rowSize;
            float offsetX = (col - (rowSize - 1) / 2f) * formationSpacing;
            float offsetZ = (row - (rowSize - 1) / 2f) * formationSpacing;

            selectedUnits[i].AssignToCleaningArea(cleaningArea, new Vector3(offsetX, 0f, offsetZ));
        }

        SetTaskMode(UnitTaskMode.None);
    }

    void HandleSingleLeftClick()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 300f))
        {
            RecyclingBin clickedBin = hit.collider.GetComponentInParent<RecyclingBin>();
            if (clickedBin != null && !clickedBin.isGeneralDumpster)
            {
                RecyclingBin.SelectedBinForInspection = clickedBin;
                return;
            }
            else
            {
                RecyclingBin.SelectedBinForInspection = null;
            }

            SelectableUnit unit = hit.collider.GetComponentInParent<SelectableUnit>();

            if (!Input.GetKey(KeyCode.LeftShift))
                ClearSelection();

            if (unit != null && !selectedUnits.Contains(unit))
            {
                selectedUnits.Add(unit);
                unit.SetSelected(true);
                isTaskPanelOpen = true;
                BinPlacementManager.IsBinDrawerOpen = false; // Çalışan seçilince kutu çekmecesini kapat ki sade kalsın
            }
        }
        else
        {
            RecyclingBin.SelectedBinForInspection = null;
            ClearSelection();
        }
    }

    void SelectUnitsInBox()
    {
        if (!Input.GetKey(KeyCode.LeftShift))
            ClearSelection();

        Rect selectionRect = GetScreenRect(leftDragStartPos, Input.mousePosition);

        foreach (SelectableUnit unit in SelectableUnit.AllUnits)
        {
            Vector3 screenPos = mainCamera.WorldToScreenPoint(unit.transform.position);
            if (screenPos.z > 0 && selectionRect.Contains(screenPos))
            {
                if (!selectedUnits.Contains(unit))
                {
                    selectedUnits.Add(unit);
                    unit.SetSelected(true);
                }
            }
        }

        if (selectedUnits.Count > 0)
        {
            isTaskPanelOpen = true;
            BinPlacementManager.IsBinDrawerOpen = false;
        }
    }

    void HandleSingleRightClick()
    {
        if (selectedUnits.Count == 0) return;

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 300f))
        {
            RecyclingBin bin = hit.collider.GetComponentInParent<RecyclingBin>();
            if (bin != null)
            {
                SendSingleBestUnitToInteractWithBin(bin);
                return;
            }

            if (currentTaskMode == UnitTaskMode.Collect)
            {
                WasteItem waste = hit.collider.GetComponentInParent<WasteItem>();
                if (waste != null && !waste.isPickedUp)
                {
                    AssignWasteToBestUnit(waste);
                    return;
                }
            }

            MoveSelectedUnitsToPoint(hit.point);
        }
    }

    void SendSingleBestUnitToInteractWithBin(RecyclingBin bin)
    {
        if (!bin.isGeneralDumpster && bin.isReportedFull && bin.emptyingWorker == null)
        {
            SelectableUnit closest = FindClosestSelectedUnit(bin.transform.position);
            if (closest != null)
            {
                closest.CommandInteractWithBin(bin);
            }
            return;
        }

        bool anyCarryingUnitSent = false;
        foreach (SelectableUnit unit in selectedUnits)
        {
            if (unit.IsCarryingWaste)
            {
                unit.CommandInteractWithBin(bin);
                anyCarryingUnitSent = true;
            }
        }

        if (!anyCarryingUnitSent && bin.emptyingWorker == null)
        {
            SelectableUnit closestUnit = FindClosestSelectedUnit(bin.transform.position);
            if (closestUnit != null)
            {
                closestUnit.CommandInteractWithBin(bin);
            }
        }
    }

    SelectableUnit FindClosestSelectedUnit(Vector3 targetPos)
    {
        SelectableUnit closestUnit = null;
        float minDist = Mathf.Infinity;

        foreach (SelectableUnit unit in selectedUnits)
        {
            float dist = Vector3.Distance(unit.transform.position, targetPos);
            if (dist < minDist)
            {
                minDist = dist;
                closestUnit = unit;
            }
        }
        return closestUnit;
    }

    void MoveSelectedUnitsToPoint(Vector3 point)
    {
        int count = selectedUnits.Count;
        if (count == 1)
        {
            selectedUnits[0].MoveTo(point);
            return;
        }

        int rowSize = Mathf.CeilToInt(Mathf.Sqrt(count));
        for (int i = 0; i < count; i++)
        {
            int row = i / rowSize;
            int col = i % rowSize;

            float offsetX = (col - (rowSize - 1) / 2f) * formationSpacing;
            float offsetZ = (row - (rowSize - 1) / 2f) * formationSpacing;

            Vector3 targetPos = point + new Vector3(offsetX, 0f, offsetZ);
            selectedUnits[i].MoveTo(targetPos);
        }
    }

    void AssignWasteInBoxToSelectedUnits()
    {
        if (selectedUnits.Count == 0) return;

        Rect boxRect = GetScreenRect(rightDragStartPos, Input.mousePosition);
        WasteItem[] allWaste = FindObjectsByType<WasteItem>();

        foreach (WasteItem waste in allWaste)
        {
            if (waste.isPickedUp || waste.isBeingCollected) continue;

            Vector3 screenPos = mainCamera.WorldToScreenPoint(waste.transform.position);
            if (screenPos.z > 0 && boxRect.Contains(screenPos))
            {
                AssignWasteToBestUnit(waste);
            }
        }
    }

    void AssignWasteToBestUnit(WasteItem waste)
    {
        SelectableUnit bestUnit = null;
        int minWorkload = int.MaxValue;
        float minDist = Mathf.Infinity;

        foreach (SelectableUnit unit in selectedUnits)
        {
            int workload = unit.TotalWorkload;
            float dist = Vector3.Distance(unit.transform.position, waste.transform.position);

            if (workload < minWorkload || (workload == minWorkload && dist < minDist))
            {
                minWorkload = workload;
                minDist = dist;
                bestUnit = unit;
            }
        }

        if (bestUnit != null)
        {
            bestUnit.EnqueueWasteTask(waste);
        }
    }

    Rect GetScreenRect(Vector2 start, Vector2 end)
    {
        Vector2 min = Vector2.Min(start, end);
        Vector2 max = Vector2.Max(start, end);
        return new Rect(min.x, min.y, max.x - min.x, max.y - min.y);
    }

    void ClearSelection()
    {
        foreach (SelectableUnit unit in selectedUnits)
        {
            if (unit != null)
                unit.SetSelected(false);
        }
        selectedUnits.Clear();
        isTaskPanelOpen = false;
        SetTaskMode(UnitTaskMode.None);
    }

    void OnGUI()
    {
        if (isLeftDragging && !BinPlacementManager.IsPlacing)
        {
            DrawScreenBox(leftDragStartPos, Input.mousePosition, new Color(0.2f, 0.8f, 0.3f, 0.25f), new Color(0.2f, 0.9f, 0.3f, 0.9f));
        }

        if (isRightDragging && currentTaskMode == UnitTaskMode.Collect && selectedUnits.Count > 0)
        {
            DrawScreenBox(rightDragStartPos, Input.mousePosition, new Color(1f, 0.6f, 0.1f, 0.25f), new Color(1f, 0.7f, 0.1f, 0.9f));
        }

        // ÇALIŞAN SEÇİLİYSE VE KUTU ÇEKMECESİ KAPALIYSA -> Alt barın hemen üstünde ufak, zarif Cloud White görev şeridi açılır!
        if (isTaskPanelOpen && selectedUnits.Count > 0 && !BinPlacementManager.IsBinDrawerOpen)
        {
            BinPlacementManager.EnsureCleanStyles();

            float barW = 470f;
            float barH = 44f;
            float barX = (Screen.width - barW) * 0.5f;
            float barY = Screen.height - 54f - barH - 6f;

            BinPlacementManager.DrawCleanPanel(new Rect(barX, barY, barW, barH), BinPlacementManager.CloudWhite);

            GUI.Label(new Rect(barX + 12f, barY + 10f, 95f, 24f), $"{selectedUnits.Count} Çalışan:", BinPlacementManager.GetBoldLabelStyle());

            // 1. Topla Butonu
            Color col1 = (currentTaskMode == UnitTaskMode.Collect) ? new Color(0.75f, 0.94f, 0.80f) : BinPlacementManager.SoftButtonBg;
            if (BinPlacementManager.DrawCleanButton(new Rect(barX + 100f, barY + 7f, 105f, 30f), "Topla", col1))
            {
                SetTaskMode(currentTaskMode == UnitTaskMode.Collect ? UnitTaskMode.None : UnitTaskMode.Collect);
            }

            // 2. Alan Butonu
            bool hasActiveArea = AnySelectedUnitHasActiveArea();
            float calcSize = GetCurrentAreaSize();
            if (hasActiveArea)
            {
                BinPlacementManager.DrawCleanButton(new Rect(barX + 213f, barY + 7f, 120f, 30f), "Alan Dolu", new Color(0.88f, 0.88f, 0.88f));
            }
            else
            {
                Color col2 = (currentTaskMode == UnitTaskMode.AreaPlace) ? new Color(0.76f, 0.90f, 0.99f) : BinPlacementManager.SoftButtonBg;
                if (BinPlacementManager.DrawCleanButton(new Rect(barX + 213f, barY + 7f, 120f, 30f), $"Alan ({calcSize:F0}x{calcSize:F0}m)", col2))
                {
                    SetTaskMode(currentTaskMode == UnitTaskMode.AreaPlace ? UnitTaskMode.None : UnitTaskMode.AreaPlace);
                }
            }

            // 3. Bırak Butonu (Elinde atık varsa)
            bool carrying = AnySelectedUnitCarryingWaste();
            if (carrying)
            {
                if (BinPlacementManager.DrawCleanButton(new Rect(barX + 341f, barY + 7f, 82f, 30f), "Bırak", new Color(0.98f, 0.86f, 0.72f)))
                {
                    foreach (SelectableUnit u in selectedUnits)
                        u.DropCarriedWasteOnGround();
                }
            }

            // Sağdaki küçük Kapat [X] butonu
            if (BinPlacementManager.DrawCleanButton(new Rect(barX + barW - 36f, barY + 7f, 28f, 30f), "✕", BinPlacementManager.SoftButtonBg))
            {
                isTaskPanelOpen = false;
                SetTaskMode(UnitTaskMode.None);
            }
        }
    }

    void DrawScreenBox(Vector2 startScreen, Vector2 endScreen, Color fillColor, Color borderColor)
    {
        Vector2 start = new Vector2(startScreen.x, Screen.height - startScreen.y);
        Vector2 end = new Vector2(endScreen.x, Screen.height - endScreen.y);

        Vector2 min = Vector2.Min(start, end);
        Vector2 max = Vector2.Max(start, end);
        Rect rect = new Rect(min.x, min.y, max.x - min.x, max.y - min.y);

        GUI.color = fillColor;
        GUI.DrawTexture(rect, boxTexture);

        GUI.color = borderColor;
        GUI.DrawTexture(new Rect(rect.xMin, rect.yMin, rect.width, 2f), boxTexture);
        GUI.DrawTexture(new Rect(rect.xMin, rect.yMax - 2f, rect.width, 2f), boxTexture);
        GUI.DrawTexture(new Rect(rect.xMin, rect.yMin, 2f, rect.height), boxTexture);
        GUI.DrawTexture(new Rect(rect.xMax - 2f, rect.yMin, 2f, rect.height), boxTexture);
        GUI.color = Color.white;
    }
}

public class ActiveCleaningArea : MonoBehaviour
{
    public static List<ActiveCleaningArea> AllAreas = new List<ActiveCleaningArea>();

    public float areaSize = 6f;
    public float remainingTime = 25f;
    public bool IsExpired => remainingTime <= 0f;

    void OnEnable()
    {
        if (!AllAreas.Contains(this))
            AllAreas.Add(this);
    }

    void OnDisable()
    {
        AllAreas.Remove(this);
    }

    public void Initialize(float size, float duration)
    {
        areaSize = size;
        remainingTime = duration;
    }

    public static bool DoesOverlapAnyArea(Vector3 candidateCenter, float candidateSize)
    {
        float halfCandidate = candidateSize * 0.5f;
        foreach (ActiveCleaningArea area in AllAreas)
        {
            if (area == null || area.IsExpired) continue;

            // Sadece aynı kattaysa çakışma kontrolü yap
            if (Mathf.Abs(candidateCenter.y - area.transform.position.y) > 2.0f) continue;

            float minAllowedDist = halfCandidate + (area.areaSize * 0.5f);
            float dx = Mathf.Abs(candidateCenter.x - area.transform.position.x);
            float dz = Mathf.Abs(candidateCenter.z - area.transform.position.z);

            if (dx < minAllowedDist && dz < minAllowedDist)
            {
                return true;
            }
        }
        return false;
    }

    void Update()
    {
        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            Destroy(gameObject);
        }
    }

    public WasteItem FindAvailableWasteInArea(Vector3 workerPos)
    {
        WasteItem[] allWaste = FindObjectsByType<WasteItem>();
        WasteItem best = null;
        float minDist = Mathf.Infinity;
        float halfSize = areaSize * 0.5f;

        foreach (WasteItem w in allWaste)
        {
            if (w == null || w.isPickedUp || w.isBeingCollected) continue;
            if (Mathf.Abs(w.transform.position.y - transform.position.y) > 2.0f) continue;

            Vector3 diff = w.transform.position - transform.position;
            if (Mathf.Abs(diff.x) <= halfSize && Mathf.Abs(diff.z) <= halfSize)
            {
                float dist = Vector3.Distance(workerPos, w.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    best = w;
                }
            }
        }
        return best;
    }

    void OnGUI()
    {
        if (Camera.main == null || IsExpired) return;

        Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 0.5f);
        if (screenPos.z > 0)
        {
            float guiY = Screen.height - screenPos.y;
            Rect r = new Rect(screenPos.x - 45f, guiY - 11f, 90f, 22f);
            BinPlacementManager.DrawCleanPanel(r, BinPlacementManager.CloudWhite);
            GUI.Label(r, $"{Mathf.CeilToInt(remainingTime)} sn", BinPlacementManager.GetCenterLabelStyle());
        }
    }
}