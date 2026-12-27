using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SchoolFloorFocus : MonoBehaviour
{
    public static SchoolFloorFocus Instance { get; private set; }

    private class VisCache
    {
        public Renderer[] renderers;
        public Collider[] colliders;
        public bool hasState;
        public bool lastVisible;
    }

    [Header("Referanslar")]
    public RTSCameraController cameraController;
    public GameObject[] floors;

    [Header("Odaklanma ve Kat Ayarları")]
    public float focusZoomDistance = 24f;
    public float exteriorZoomDistance = 48f;
    public float floorHeightStep = 5.5f;

    // 0: Zemin (Yemekhane/Kantin), 1: 1.Kat, 2: 2.Kat, 3: 3.Kat, 4: Tüm Bina (Dış Görünüm)
    public int CurrentFloorIndex { get; private set; } = 0;

    private readonly Dictionary<EntityId, VisCache> visCacheMap = new Dictionary<EntityId, VisCache>();
    private float visibilityTickTimer = 0f;
    private const float VIS_TICK_INTERVAL = 0.15f;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (cameraController == null)
            cameraController = GetComponent<RTSCameraController>();

        AutoFindFloorsIfNeeded();

        // Oyuna doğrudan Zemin Katta (veya istediğin katta) temiz kesit görünümüyle başla
        SetActiveFloor(0);
    }

    void AutoFindFloorsIfNeeded()
    {
        if (floors != null && floors.Length == 4 && floors[0] != null) return;

        GameObject building = GameObject.Find("Okul_4_Katli_Bina");
        if (building != null)
        {
            floors = new GameObject[4];
            floors[0] = FindChildByNameContains(building.transform, "Kat_0");
            floors[1] = FindChildByNameContains(building.transform, "Kat_1");
            floors[2] = FindChildByNameContains(building.transform, "Kat_2");
            floors[3] = FindChildByNameContains(building.transform, "Kat_3");
        }
    }

    GameObject FindChildByNameContains(Transform parent, string subName)
    {
        foreach (Transform child in parent)
        {
            if (child.name.Contains(subName))
                return child.gameObject;
        }
        return null;
    }

    void Update()
    {
        // V veya PageUp -> Bir Üst Kata Çık
        if (Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.PageUp))
        {
            StepFloorUp();
        }
        // C veya PageDown -> Bir Alt Kata İn
        if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.PageDown))
        {
            StepFloorDown();
        }

        // 1. Üst katlarda kalan entity görünürlüğünü 0.15s aralıkla ve cache'li güncelle
        visibilityTickTimer += Time.unscaledDeltaTime;
        if (visibilityTickTimer >= VIS_TICK_INTERVAL)
        {
            visibilityTickTimer = 0f;
            UpdateEntitiesVisibilityByFloor(force: false);
        }

        // 2. The Sims tarzı: Aktif katın kameraya bakan ön duvarlarını otomatik alçalt!
        UpdateSimsStyleCutawayWalls();
    }

    public bool IsYVisibleOnCurrentFloor(float y)
    {
        if (CurrentFloorIndex == 4) return true;
        float maxVisibleY = (CurrentFloorIndex * floorHeightStep) + (floorHeightStep * 0.75f);
        return y <= maxVisibleY;
    }

    // Kat uyarı seviyesi: 0 = Normal, 1 = Dikkat (Sarı), 2 = Kritik (Kırmızı)
    public int GetFloorAlertLevel(int floorIdx)
    {
        if (floorIdx < 0 || floorIdx > 3) return 0;

        float floorY = floorIdx * floorHeightStep;
        int level = 0;

        for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
        {
            RecyclingBin b = RecyclingBin.AllBins[i];
            if (b == null || b.isGeneralDumpster) continue;
            if (Mathf.Abs(b.transform.position.y - floorY) > 2.6f) continue;

            if (b.isReportedFull || (b.hasSmartSensor && b.IsFull))
                return 2;

            if ((b.hasSmartSensor && b.ActualPercentage >= 80f) || b.lastReportedPercentage >= 80f)
                level = Mathf.Max(level, 1);
        }

        if (floorIdx == 0)
        {
            for (int i = 0; i < WorkshopStation.AllWorkshops.Count; i++)
            {
                WorkshopStation ws = WorkshopStation.AllWorkshops[i];
                if (ws != null && ws.isUnlocked && ws.isBroken)
                    return 2;
            }
        }

        int wasteCount = 0;
        for (int i = 0; i < WasteItem.AllItems.Count; i++)
        {
            WasteItem w = WasteItem.AllItems[i];
            if (w == null || w.isPickedUp) continue;
            if (Mathf.Abs(w.transform.position.y - floorY) <= 2.6f)
            {
                wasteCount++;
                if (wasteCount >= 15) return 2;
            }
        }

        if (wasteCount >= 8)
            level = Mathf.Max(level, 1);

        return level;
    }

    public void StepFloorUp()
    {
        AutoFindFloorsIfNeeded();
        int next = Mathf.Min(4, CurrentFloorIndex + 1);
        SetActiveFloor(next);
    }

    public void StepFloorDown()
    {
        AutoFindFloorsIfNeeded();
        int prev = Mathf.Max(0, CurrentFloorIndex - 1);
        SetActiveFloor(prev);
    }

    public void SetActiveFloor(int floorIndex)
    {
        AutoFindFloorsIfNeeded();
        CurrentFloorIndex = Mathf.Clamp(floorIndex, 0, 4);

        if (floors != null)
        {
            for (int i = 0; i < floors.Length; i++)
            {
                if (floors[i] == null) continue;
                // CurrentFloorIndex == 4 ise (Tüm Bina) hepsi görünür, değilse sadece o kat ve altındakiler görünür
                bool showFloor = (CurrentFloorIndex == 4) || (i <= CurrentFloorIndex);
                SetFloorVisibility(floors[i], showFloor);
            }
        }

        if (cameraController != null)
        {
            if (CurrentFloorIndex == 4)
            {
                cameraController.FocusOnFloorCamera(8f, exteriorZoomDistance);
            }
            else
            {
                cameraController.FocusOnFloorCamera(CurrentFloorIndex * floorHeightStep, focusZoomDistance);
            }
        }

        UpdateEntitiesVisibilityByFloor(force: true);
        UpdateSimsStyleCutawayWalls();
    }

    public string GetCurrentFloorLabel()
    {
        switch (CurrentFloorIndex)
        {
            case 0: return "Zemin Kat";
            case 1: return "1. Kat";
            case 2: return "2. Kat";
            case 3: return "3. Kat";
            default: return "Tüm Bina";
        }
    }

    void ApplyCachedVisibility(Component comp, bool vis, bool affectColliders, GameObject skipRendererObj, bool force)
    {
        if (comp == null) return;
        EntityId id = comp.GetEntityId();

        if (!visCacheMap.TryGetValue(id, out VisCache cache))
        {
            cache = new VisCache
            {
                renderers = comp.GetComponentsInChildren<Renderer>(true),
                colliders = affectColliders ? comp.GetComponentsInChildren<Collider>(true) : null,
                hasState = false
            };
            visCacheMap[id] = cache;
        }

        if (!force && cache.hasState && cache.lastVisible == vis)
            return;

        cache.hasState = true;
        cache.lastVisible = vis;

        for (int i = 0; i < cache.renderers.Length; i++)
        {
            Renderer r = cache.renderers[i];
            if (r == null) continue;
            if (skipRendererObj != null && r.gameObject == skipRendererObj) continue;
            r.enabled = vis;
        }

        if (affectColliders && cache.colliders != null)
        {
            for (int i = 0; i < cache.colliders.Length; i++)
            {
                Collider c = cache.colliders[i];
                if (c != null) c.enabled = vis;
            }
        }
    }

    // Üst katlardaki öğrencilerin, çöplerin, kutuların ve temizlik alanlarının havada asılı görünmesini engeller!
    void UpdateEntitiesVisibilityByFloor(bool force)
    {
        float maxVisibleY = (CurrentFloorIndex == 4)
            ? 999f
            : (CurrentFloorIndex * floorHeightStep) + (floorHeightStep * 0.75f);

        // 1. Öğrenciler (StudentNPC)
        for (int i = 0; i < StudentNPC.AllStudents.Count; i++)
        {
            StudentNPC st = StudentNPC.AllStudents[i];
            if (st == null) continue;
            ApplyCachedVisibility(st, st.transform.position.y <= maxVisibleY, false, null, force);
        }

        // 2. Çalışanlar (SelectableUnit)
        for (int i = 0; i < SelectableUnit.AllUnits.Count; i++)
        {
            SelectableUnit u = SelectableUnit.AllUnits[i];
            if (u == null) continue;
            ApplyCachedVisibility(u, u.transform.position.y <= maxVisibleY, false, u.selectionVisual, force);
        }

        // 3. Geri Dönüşüm Kutuları (RecyclingBin)
        for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
        {
            RecyclingBin b = RecyclingBin.AllBins[i];
            if (b == null) continue;
            ApplyCachedVisibility(b, b.transform.position.y <= maxVisibleY, true, null, force);
        }

        // 4. Yerdeki Atıklar (WasteItem static list - zero FindObjectsByType!)
        for (int i = 0; i < WasteItem.AllItems.Count; i++)
        {
            WasteItem w = WasteItem.AllItems[i];
            if (w == null) continue;
            w.SetFloorVisible(w.transform.position.y <= maxVisibleY, force);
        }

        // 5. Kat Atık Şutları ve Aktif Temizlik Alanları
        for (int i = 0; i < WasteChute.AllChutes.Count; i++)
        {
            WasteChute ch = WasteChute.AllChutes[i];
            if (ch == null) continue;
            ApplyCachedVisibility(ch, ch.transform.position.y <= maxVisibleY, true, null, force);
        }

        for (int i = 0; i < ActiveCleaningArea.AllAreas.Count; i++)
        {
            ActiveCleaningArea area = ActiveCleaningArea.AllAreas[i];
            if (area == null) continue;
            ApplyCachedVisibility(area, area.transform.position.y <= maxVisibleY, false, null, force);
        }

        // 6. FRC 7444 Temizlik Robotları, Su Sebilleri ve Akıllı Eko-Otomatlar
        for (int i = 0; i < CleanBotAgent.AllBots.Count; i++)
        {
            CleanBotAgent bot = CleanBotAgent.AllBots[i];
            if (bot == null) continue;
            ApplyCachedVisibility(bot, bot.transform.position.y <= maxVisibleY, false, null, force);
        }

        for (int i = 0; i < WaterDispenserDevice.AllDispensers.Count; i++)
        {
            WaterDispenserDevice disp = WaterDispenserDevice.AllDispensers[i];
            if (disp == null) continue;
            ApplyCachedVisibility(disp, disp.transform.position.y <= maxVisibleY, true, null, force);
        }

        for (int i = 0; i < SmartEcoVendingDevice.AllVendings.Count; i++)
        {
            SmartEcoVendingDevice vend = SmartEcoVendingDevice.AllVendings[i];
            if (vend == null) continue;
            ApplyCachedVisibility(vend, vend.transform.position.y <= maxVisibleY, true, null, force);
        }
    }

    // THE SIMS TARZI KESİT DUVAR: Kameraya yakın olan dış duvarları otomatik alçaltır ki odanın içini kapatmasın!
    void UpdateSimsStyleCutawayWalls()
    {
        if (floors == null || Camera.main == null) return;

        Vector3 camForward = Camera.main.transform.forward;
        camForward.y = 0f;
        camForward.Normalize();

        for (int i = 0; i < floors.Length; i++)
        {
            if (floors[i] == null) continue;

            bool isFocusedFloor = (CurrentFloorIndex < 4 && i == CurrentFloorIndex);
            float fullWallH = 3.2f;
            float cutawayWallH = 0.45f; // Kameraya bakan ön duvarlar 45cm kesite iner

            foreach (Transform child in floors[i].transform)
            {
                if (!child.name.StartsWith("Duvar_")) continue;

                bool shouldCutaway = false;
                if (isFocusedFloor)
                {
                    if (child.name.Contains("Guney") && camForward.z > -0.15f) shouldCutaway = true;
                    else if (child.name.Contains("Kuzey") && camForward.z < 0.15f) shouldCutaway = true;
                    else if (child.name.Contains("Bati") && camForward.x > -0.15f) shouldCutaway = true;
                    else if (child.name.Contains("Dogu") && camForward.x < 0.15f) shouldCutaway = true;
                }

                float targetH = shouldCutaway ? cutawayWallH : fullWallH;
                Vector3 sc = child.localScale;
                Vector3 lp = child.localPosition;
                sc.y = Mathf.Lerp(sc.y, targetH, Time.unscaledDeltaTime * 12f);
                lp.y = sc.y * 0.5f;
                child.localScale = sc;
                child.localPosition = lp;
            }
        }
    }

    void SetFloorVisibility(GameObject floorObj, bool visible)
    {
        foreach (Renderer r in floorObj.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = visible;
        }
        foreach (Collider c in floorObj.GetComponentsInChildren<Collider>(true))
        {
            c.enabled = visible;
        }
    }

    [ContextMenu("4 Katli Okulu Sahneye Insa Et")]
    public void GenerateFourFloorSchoolInScene()
    {
        GameObject existing = GameObject.Find("Okul_4_Katli_Bina");
        if (existing != null) DestroyImmediate(existing);

        foreach (var oldZone in FindObjectsByType<WasteSourceZone>())
        {
            DestroyImmediate(oldZone.gameObject);
        }

        GameObject buildingRoot = new GameObject("Okul_4_Katli_Bina");
        floors = new GameObject[4];

        float widthX = 60f;
        float depthZ = 36f;
        float wallH = 3.2f;
        floorHeightStep = 5.5f;

        Color yardColor = new Color(0.52f, 0.58f, 0.48f);
        Color floorColor0 = new Color(0.88f, 0.87f, 0.84f);
        Color floorColorUpper = new Color(0.84f, 0.86f, 0.89f);
        Color wallColor = new Color(0.95f, 0.94f, 0.92f);
        Color tableColor = new Color(0.62f, 0.45f, 0.28f);
        Color canteenColor = new Color(0.25f, 0.56f, 0.78f);
        Color stairColor = new Color(0.72f, 0.74f, 0.77f);

        GameObject yard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        yard.name = "Ground";
        yard.transform.SetParent(buildingRoot.transform);
        yard.transform.position = new Vector3(0f, -0.15f, 0f);
        yard.transform.localScale = new Vector3(160f, 0.2f, 160f);
        yard.GetComponent<Renderer>().sharedMaterial = CreateColoredMat(yardColor);

        for (int f = 0; f < 4; f++)
        {
            float baseY = f * floorHeightStep;
            string floorName = (f == 0) ? "Kat_0_Yemekhane_Kantin" : $"Kat_{f}_Siniflar";

            GameObject floorRoot = new GameObject(floorName);
            floorRoot.transform.SetParent(buildingRoot.transform);
            floorRoot.transform.position = new Vector3(0f, baseY, 0f);
            floors[f] = floorRoot;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(floorRoot.transform);
            ground.transform.localPosition = new Vector3(-4f, -0.1f, 0f);
            ground.transform.localScale = new Vector3(widthX - 8f, 0.2f, depthZ);
            ground.GetComponent<Renderer>().sharedMaterial = CreateColoredMat(f == 0 ? floorColor0 : floorColorUpper);

            GameObject landing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            landing.name = "Ground";
            landing.transform.SetParent(floorRoot.transform);
            landing.transform.localPosition = new Vector3(26f, -0.1f, -12f);
            landing.transform.localScale = new Vector3(8f, 0.2f, 12f);
            landing.GetComponent<Renderer>().sharedMaterial = CreateColoredMat(stairColor);

            if (f < 3)
            {
                GameObject stair = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stair.name = "Merdiven_Rampa";
                stair.transform.SetParent(floorRoot.transform);
                stair.transform.localPosition = new Vector3(26f, floorHeightStep * 0.5f - 0.1f, 2f);
                stair.transform.localRotation = Quaternion.Euler(-21f, 0f, 0f);
                stair.transform.localScale = new Vector3(6.5f, 0.25f, 16.5f);
                stair.GetComponent<Renderer>().sharedMaterial = CreateColoredMat(stairColor);
            }

            CreateBox(floorRoot.transform, "Duvar_Kuzey", new Vector3(0f, wallH * 0.5f, depthZ * 0.5f), new Vector3(widthX, wallH, 0.5f), wallColor, true);
            CreateBox(floorRoot.transform, "Duvar_Bati", new Vector3(-widthX * 0.5f, wallH * 0.5f, 0f), new Vector3(0.5f, wallH, depthZ), wallColor, true);
            CreateBox(floorRoot.transform, "Duvar_Dogu", new Vector3(widthX * 0.5f, wallH * 0.5f, 0f), new Vector3(0.5f, wallH, depthZ), wallColor, true);

            if (f == 0)
            {
                CreateBox(floorRoot.transform, "Duvar_Guney_Sol", new Vector3(-17.5f, wallH * 0.5f, -depthZ * 0.5f), new Vector3(25f, wallH, 0.5f), wallColor, true);
                CreateBox(floorRoot.transform, "Duvar_Guney_Sag", new Vector3(17.5f, wallH * 0.5f, -depthZ * 0.5f), new Vector3(25f, wallH, 0.5f), wallColor, true);

                CreateBox(floorRoot.transform, "Kantin_Tezgahi", new Vector3(-25f, 0.7f, 2f), new Vector3(2.5f, 1.4f, 16f), canteenColor, true);

                for (int t = 0; t < 4; t++)
                {
                    float tableX = -5f + (t * 7.5f);
                    CreateBox(floorRoot.transform, $"Yemekhane_Dikey_Masa_{t + 1}", new Vector3(tableX, 0.5f, 3f), new Vector3(2.0f, 1.0f, 16f), tableColor, true);
                }
            }
            else
            {
                CreateBox(floorRoot.transform, "Duvar_Guney", new Vector3(0f, wallH * 0.5f, -depthZ * 0.5f), new Vector3(widthX, wallH, 0.5f), wallColor, true);

                CreateBox(floorRoot.transform, "Koridor_Duvar_1", new Vector3(-24f, wallH * 0.5f, -4f), new Vector3(10f, wallH, 0.4f), wallColor, true);
                CreateBox(floorRoot.transform, "Koridor_Duvar_2", new Vector3(-7f, wallH * 0.5f, -4f), new Vector3(10f, wallH, 0.4f), wallColor, true);
                CreateBox(floorRoot.transform, "Koridor_Duvar_3", new Vector3(10f, wallH * 0.5f, -4f), new Vector3(10f, wallH, 0.4f), wallColor, true);

                CreateBox(floorRoot.transform, "Sinif_Ara_Duvar_Sol", new Vector3(-11f, wallH * 0.5f, 7f), new Vector3(0.4f, wallH, 22f), wallColor, true);
                CreateBox(floorRoot.transform, "Sinif_Ara_Duvar_Sag", new Vector3(6f, wallH * 0.5f, 7f), new Vector3(0.4f, wallH, 22f), wallColor, true);
            }
        }

        if (cameraController == null) cameraController = GetComponent<RTSCameraController>();
        if (cameraController != null)
        {
            cameraController.maxZoomDistance = 75f;
            cameraController.moveSpeed = 32f;
            cameraController.mapLimitX = new Vector2(-80f, 80f);
            cameraController.mapLimitZ = new Vector2(-80f, 80f);
        }

        SelectableUnit[] workers = FindObjectsByType<SelectableUnit>();
        for (int i = 0; i < workers.Length; i++)
        {
            workers[i].transform.position = new Vector3(-6f + i * 3.5f, 1.0f, -12f);
        }

        Debug.Log("60x36m Geniş 4 Katlı Okul inşa edildi! Okul_4_Katli_Bina üzerinde NavMeshSurface -> Bake yapmayı unutmayın!");
    }

    void CreateBox(Transform parent, string boxName, Vector3 localPos, Vector3 scale, Color col, bool addObstacle)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = boxName;
        box.transform.SetParent(parent);
        box.transform.localPosition = localPos;
        box.transform.localScale = scale;
        box.GetComponent<Renderer>().sharedMaterial = CreateColoredMat(col);

        if (addObstacle)
        {
            NavMeshObstacle obs = box.AddComponent<NavMeshObstacle>();
            obs.carving = true;
        }
    }

    Material CreateColoredMat(Color col)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = col;
        return mat;
    }
}