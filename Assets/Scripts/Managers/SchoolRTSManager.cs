using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum SchoolPeriod
{
    Lesson,
    Recess,
    LunchBreak
}

public class SchoolRTSManager : MonoBehaviour
{
    public static SchoolRTSManager Instance { get; private set; }

    [Header("Dinamik Zaman Hızı Ayarları")]
    public float lessonMinutesPerRealSec = 3.0f;
    public float recessMinutesPerRealSec = 0.35f;
    public float lunchMinutesPerRealSec = 0.8f;

    public int currentDay = 1;

    private float currentTotalMinutes = 510f; // 08:30
    private const float DAY_START_MINUTES = 510f;
    private const float DAY_END_MINUTES = 990f;   // 16:30

    [Header("700 Öğrenci Optimize Simülasyon Ayarları")]
    public int officialSchoolPopulation = 700;
    public int activeVisualAgents = 72;
    [Range(0f, 100f)]
    public float studentEcoAwareness = 50f;
    public float studentBinSearchRadius = 14f;

    public SchoolPeriod CurrentPeriod { get; private set; } = SchoolPeriod.Lesson;
    public string CurrentPeriodLabel { get; private set; } = "1. Ders";

    [HideInInspector] public WasteSourceZone canteenZone;
    [HideInInspector] public WasteSourceZone cafeteriaZone;
    [HideInInspector] public WasteSourceZone courtyardZone;
    [HideInInspector] public List<WasteSourceZone> classroomZones = new List<WasteSourceZone>();

    [HideInInspector] public Material sharedStudentMaterial;

    private float currentTimeScale = 1f;
    private bool isPaused = false;

    void Awake()
    {
        Instance = this;
        currentTotalMinutes = DAY_START_MINUTES;
        CreateInstancedStudentMaterial();

        // Yeni kemik sistem yöneticisini sahneye otomatik bağla (Ekstra Inspector kurulumu gerektirmez)
        if (GetComponent<SchoolCoreSystems>() == null)
        {
            gameObject.AddComponent<SchoolCoreSystems>();
        }
    }

    void CreateInstancedStudentMaterial()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");

        sharedStudentMaterial = new Material(sh);
        sharedStudentMaterial.color = new Color(0.28f, 0.68f, 0.95f);
        sharedStudentMaterial.enableInstancing = true;
    }

    void Start()
    {
        CreateDefaultSchoolZones();
        UpdateSchoolPeriod();
        SpawnOptimizedStudents();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            TogglePause();
        }

        if (isPaused) return;

        float activeRate = lessonMinutesPerRealSec;
        if (CurrentPeriod == SchoolPeriod.Recess)
            activeRate = recessMinutesPerRealSec;
        else if (CurrentPeriod == SchoolPeriod.LunchBreak)
            activeRate = lunchMinutesPerRealSec;

        currentTotalMinutes += activeRate * Time.deltaTime;

        if (currentTotalMinutes >= DAY_END_MINUTES)
        {
            int finishedDay = currentDay;
            currentTotalMinutes = DAY_START_MINUTES;
            currentDay++;

            if (SchoolCoreSystems.Instance != null)
            {
                SchoolCoreSystems.Instance.OnSchoolDayCompleted(finishedDay);
            }
        }

        UpdateSchoolPeriod();
    }

    // Müdür Megafonu: Teneffüsü veya Öğle Arasını erken bitirip doğrudan sıradaki derse geçirir
    public void SkipBreakAndStartNextLesson()
    {
        float m = currentTotalMinutes;
        if (m >= 590f && m < 605f) currentTotalMinutes = 605.1f;
        else if (m >= 685f && m < 695f) currentTotalMinutes = 695.1f;
        else if (m >= 775f && m < 820f) currentTotalMinutes = 820.1f;
        else if (m >= 900f && m < 910f) currentTotalMinutes = 910.1f;

        UpdateSchoolPeriod();
    }

    void UpdateSchoolPeriod()
    {
        SchoolPeriod prevPeriod = CurrentPeriod;
        float m = currentTotalMinutes;

        if (m < 590f)
        {
            CurrentPeriod = SchoolPeriod.Lesson;
            CurrentPeriodLabel = "1. Ders";
        }
        else if (m < 605f)
        {
            CurrentPeriod = SchoolPeriod.Recess;
            CurrentPeriodLabel = "1. Teneffüs";
        }
        else if (m < 685f)
        {
            CurrentPeriod = SchoolPeriod.Lesson;
            CurrentPeriodLabel = "2. Ders";
        }
        else if (m < 695f)
        {
            CurrentPeriod = SchoolPeriod.Recess;
            CurrentPeriodLabel = "2. Teneffüs";
        }
        else if (m < 775f)
        {
            CurrentPeriod = SchoolPeriod.Lesson;
            CurrentPeriodLabel = "3. Ders";
        }
        else if (m < 820f)
        {
            CurrentPeriod = SchoolPeriod.LunchBreak;
            CurrentPeriodLabel = "Öğle Arası";
        }
        else if (m < 900f)
        {
            CurrentPeriod = SchoolPeriod.Lesson;
            CurrentPeriodLabel = "4. Ders";
        }
        else if (m < 910f)
        {
            CurrentPeriod = SchoolPeriod.Recess;
            CurrentPeriodLabel = "3. Teneffüs";
        }
        else
        {
            CurrentPeriod = SchoolPeriod.Lesson;
            CurrentPeriodLabel = "5. Ders";
        }

        if (prevPeriod != CurrentPeriod)
        {
            foreach (StudentNPC student in StudentNPC.AllStudents)
            {
                if (student != null)
                    student.OnSchoolPeriodChanged(CurrentPeriod);
            }
        }
    }

    public void SetGameSpeed(float speed)
    {
        isPaused = (speed <= 0.01f);
        if (!isPaused) currentTimeScale = speed;
        Time.timeScale = isPaused ? 0f : currentTimeScale;
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : currentTimeScale;
    }

    void CreateDefaultSchoolZones()
    {
        foreach (var old in FindObjectsByType<WasteSourceZone>())
        {
            Destroy(old.gameObject);
        }
        classroomZones.Clear();

        GameObject floor0 = GameObject.Find("Kat_0_Yemekhane_Kantin");
        float stepH = 5.5f;

        canteenZone = CreateZone("Kantin", new Vector3(-16f, 0.05f, 2f), 14f, 0,
            new WasteType[] { WasteType.Plastic, WasteType.Plastic, WasteType.Glass },
            floor0 != null ? floor0.transform : null);

        cafeteriaZone = CreateZone("Yemekhane", new Vector3(4f, 0.05f, 2f), 18f, 0,
            new WasteType[] { WasteType.Organic, WasteType.Organic, WasteType.Plastic },
            floor0 != null ? floor0.transform : null);

        courtyardZone = CreateZone("Okul_Bahcesi", new Vector3(0f, 0.05f, -26f), 24f, 0,
            new WasteType[] { WasteType.Plastic, WasteType.Paper, WasteType.Glass, WasteType.Organic },
            floor0 != null ? floor0.transform : null);

        float[] classXPositions = { -18f, -3f, 13f };
        for (int f = 1; f <= 3; f++)
        {
            GameObject flObj = GameObject.Find($"Kat_{f}_Siniflar");
            float y = f * stepH + 0.05f;

            for (int c = 0; c < 3; c++)
            {
                WasteSourceZone cz = CreateZone($"Sinif_Kat{f}_{c + 1}", new Vector3(classXPositions[c], y, 4.5f), 9f, f,
                    new WasteType[] { WasteType.Paper, WasteType.Paper, WasteType.Plastic },
                    flObj != null ? flObj.transform : null);
                classroomZones.Add(cz);
            }
        }
    }

    WasteSourceZone CreateZone(string zoneTitle, Vector3 pos, float size, int floorIdx, WasteType[] types, Transform parentFloor)
    {
        GameObject zObj = new GameObject(zoneTitle);
        if (parentFloor != null) zObj.transform.SetParent(parentFloor);
        zObj.transform.position = pos;

        WasteSourceZone zone = zObj.AddComponent<WasteSourceZone>();
        zone.zoneName = zoneTitle;
        zone.floorIndex = floorIdx;
        zone.spawnRadius = size * 0.45f;
        zone.producedTypes = types;
        return zone;
    }

    void SpawnOptimizedStudents()
    {
        GameObject studentsRoot = new GameObject("Okul_Ogrencileri_Pool");

        for (int i = 0; i < activeVisualAgents; i++)
        {
            WasteSourceZone homeClass = (classroomZones.Count > 0)
                ? classroomZones[i % classroomZones.Count]
                : null;

            Vector3 spawnPos = (homeClass != null)
                ? homeClass.GetRandomPointInZone()
                : new Vector3(Random.Range(-15f, 10f), 6.3f, Random.Range(1f, 8f));

            GameObject stObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            stObj.name = $"Ogrenci_{i + 1}";
            stObj.transform.SetParent(studentsRoot.transform);
            stObj.transform.localScale = new Vector3(0.75f, 0.85f, 0.75f);
            stObj.transform.position = spawnPos;

            Collider col = stObj.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            Renderer rend = stObj.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = sharedStudentMaterial;
            }

            NavMeshAgent agent = stObj.AddComponent<NavMeshAgent>();
            agent.speed = Random.Range(8.0f, 10.5f);
            agent.acceleration = 20f;
            agent.angularSpeed = 360f;
            agent.radius = 0.25f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;

            StudentNPC npc = stObj.AddComponent<StudentNPC>();
            npc.homeClassroomZone = homeClass;
            npc.currentFloorIndex = (homeClass != null) ? homeClass.floorIndex : 1;
            npc.InitializeStaggeredTimer(i, activeVisualAgents);
            npc.OnSchoolPeriodChanged(CurrentPeriod);
        }
    }

    // Sağ Üstteki Minimalist Cloud White Saat, Haftalık Takvim ve Hız Kartı
    public void DrawTopRightClockCard()
    {
        float cardW = 276f;
        float cardH = 84f;
        float cardX = Screen.width - cardW - 14f;
        float cardY = 12f;

        BinPlacementManager.DrawCleanPanel(new Rect(cardX, cardY, cardW, cardH), BinPlacementManager.CloudWhite);

        int hours = Mathf.FloorToInt(currentTotalMinutes / 60f);
        int mins = Mathf.FloorToInt(currentTotalMinutes % 60f);
        string dayTag = (SchoolCoreSystems.Instance != null)
            ? $"{SchoolCoreSystems.Instance.GetDayOfWeekShortTurkish()} (G{currentDay})"
            : $"Gün {currentDay}";
        string clockTitle = $"{dayTag}  •  {hours:00}:{mins:00} ({CurrentPeriodLabel})";

        GUI.Label(new Rect(cardX + 8f, cardY + 5f, cardW - 16f, 20f), clockTitle, BinPlacementManager.GetCenterLabelStyle());

        // Haftalık Takvim veya Aktif Ar-Ge Araştırma Satırı
        if (SchoolSkillTree.Instance != null && SchoolSkillTree.Instance.activeResearch != null)
        {
            GUI.Label(new Rect(cardX + 6f, cardY + 25f, cardW - 12f, 18f), SchoolSkillTree.Instance.GetActiveResearchShortStatus(), BinPlacementManager.GetSmallCenterStyle());
        }
        else if (SchoolCoreSystems.Instance != null)
        {
            GUI.Label(new Rect(cardX + 6f, cardY + 25f, cardW - 12f, 18f), SchoolCoreSystems.Instance.GetCalendarStatusLine(), BinPlacementManager.GetSmallCenterStyle());
        }

        float btnW = 56f;
        float btnH = 24f;
        float startX = cardX + 16f;
        float btnY = cardY + 50f;

        Color activeCol = new Color(0.76f, 0.93f, 0.80f);
        Color pauseCol = new Color(0.99f, 0.88f, 0.62f);
        Color normalCol = BinPlacementManager.SoftButtonBg;

        if (BinPlacementManager.DrawCleanButton(new Rect(startX, btnY, btnW, btnH), "||", isPaused ? pauseCol : normalCol))
            SetGameSpeed(0f);

        if (BinPlacementManager.DrawCleanButton(new Rect(startX + 62f, btnY, btnW, btnH), "1x", (!isPaused && Mathf.Approximately(currentTimeScale, 1f)) ? activeCol : normalCol))
            SetGameSpeed(1f);

        if (BinPlacementManager.DrawCleanButton(new Rect(startX + 124f, btnY, btnW, btnH), "2x", (!isPaused && Mathf.Approximately(currentTimeScale, 2f)) ? activeCol : normalCol))
            SetGameSpeed(2f);

        if (BinPlacementManager.DrawCleanButton(new Rect(startX + 186f, btnY, btnW, btnH), "3x", (!isPaused && Mathf.Approximately(currentTimeScale, 3f)) ? activeCol : normalCol))
            SetGameSpeed(3f);
    }
}

public class WasteSourceZone : MonoBehaviour
{
    public string zoneName = "Bölge";
    public int floorIndex = 0;
    public WasteType[] producedTypes = new WasteType[] { WasteType.Plastic };
    public float spawnRadius = 5f;

    public WasteType GetRandomWasteType()
    {
        if (producedTypes == null || producedTypes.Length == 0)
            return WasteType.Plastic;
        return producedTypes[Random.Range(0, producedTypes.Length)];
    }

    public Vector3 GetRandomPointInZone()
    {
        Vector2 rand = Random.insideUnitCircle * spawnRadius;
        return new Vector3(transform.position.x + rand.x, transform.position.y + 0.8f, transform.position.z + rand.y);
    }
}

public class StudentNPC : MonoBehaviour
{
    public static List<StudentNPC> AllStudents = new List<StudentNPC>();

    public WasteSourceZone homeClassroomZone;
    public int currentFloorIndex = 1;

    private NavMeshAgent agent;
    private WasteSourceZone currentTargetZone;
    private RecyclingBin targetBinToUse;
    private SmartEcoVendingDevice targetVendingToUse;
    private bool pendingDepositIsWrongSort = false;
    private WasteType pendingProducedType = WasteType.Plastic;

    private bool isWalkingToStairPortal = false;
    private int targetFloorAfterStairs = 0;
    private const float FLOOR_STEP_Y = 5.5f;

    private float aiTickTimer = 0f;
    private const float AI_TICK_INTERVAL = 0.25f;

    private float wanderTimer = 0f;
    private float wasteTimer = 0f;
    private float nextWasteInterval = 8f;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    public void InitializeStaggeredTimer(int index, int total)
    {
        aiTickTimer = ((float)index / Mathf.Max(1, total)) * AI_TICK_INTERVAL;
        ResetWasteTimer();
    }

    void OnEnable()
    {
        if (!AllStudents.Contains(this))
            AllStudents.Add(this);
    }

    void OnDisable()
    {
        AllStudents.Remove(this);
    }

    public void OnSchoolPeriodChanged(SchoolPeriod period)
    {
        if (SchoolRTSManager.Instance == null) return;

        targetBinToUse = null;
        targetVendingToUse = null;

        if (period == SchoolPeriod.Lesson)
        {
            currentTargetZone = homeClassroomZone;
        }
        else if (period == SchoolPeriod.Recess)
        {
            // Çarşamba Turnuva gününde bahçe ve kantin daha kalabalık olur
            bool isTournament = (SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.GetDayOfWeekIndex() == 2);
            float r = Random.value;
            if (isTournament)
            {
                currentTargetZone = (r < 0.55f) ? SchoolRTSManager.Instance.courtyardZone : SchoolRTSManager.Instance.canteenZone;
            }
            else
            {
                if (r < 0.45f) currentTargetZone = SchoolRTSManager.Instance.canteenZone;
                else if (r < 0.85f) currentTargetZone = SchoolRTSManager.Instance.courtyardZone;
                else currentTargetZone = homeClassroomZone;
            }
        }
        else if (period == SchoolPeriod.LunchBreak)
        {
            float r = Random.value;
            if (r < 0.50f) currentTargetZone = SchoolRTSManager.Instance.cafeteriaZone;
            else if (r < 0.80f) currentTargetZone = SchoolRTSManager.Instance.canteenZone;
            else currentTargetZone = SchoolRTSManager.Instance.courtyardZone;
        }

        NavigateToTargetZone();
        ResetWasteTimer();
    }

    void NavigateToTargetZone()
    {
        if (currentTargetZone == null || agent == null || !agent.isOnNavMesh) return;

        if (currentTargetZone.floorIndex != currentFloorIndex)
        {
            isWalkingToStairPortal = true;
            targetFloorAfterStairs = currentTargetZone.floorIndex;
            Vector3 stairDoorPos = GetNearestStairPortalOnFloor(currentFloorIndex, transform.position);
            agent.SetDestination(stairDoorPos);
        }
        else
        {
            isWalkingToStairPortal = false;
            agent.SetDestination(currentTargetZone.GetRandomPointInZone());
        }

        wanderTimer = Random.Range(4f, 8f);
    }

    Vector3 GetNearestStairPortalOnFloor(int floorIdx, Vector3 currentPos)
    {
        float clampedX = Mathf.Clamp(currentPos.x, -18f, 20f);
        return new Vector3(clampedX, floorIdx * FLOOR_STEP_Y + 0.8f, -8.5f);
    }

    void ResetWasteTimer()
    {
        if (SchoolRTSManager.Instance == null)
        {
            nextWasteInterval = Random.Range(6f, 12f);
            return;
        }

        float baseInterval;
        switch (SchoolRTSManager.Instance.CurrentPeriod)
        {
            case SchoolPeriod.Lesson:
                baseInterval = Random.Range(22f, 40f);
                break;
            case SchoolPeriod.Recess:
                baseInterval = Random.Range(6f, 13f);
                break;
            case SchoolPeriod.LunchBreak:
                baseInterval = Random.Range(5f, 11f);
                break;
            default:
                baseInterval = 10f;
                break;
        }

        // Politika (Yeşil Kantin / Porsiyon Planı) ve Haftalık Takvim Etkinliği (Turnuva / Meyve Günü / Sergi) çarpanı!
        if (SchoolCoreSystems.Instance != null)
        {
            baseInterval *= SchoolCoreSystems.Instance.GetZoneWasteIntervalMultiplier(currentTargetZone);
        }

        nextWasteInterval = Mathf.Max(2.2f, baseInterval);
        wasteTimer = 0f;
    }

    void Update()
    {
        if (SchoolRTSManager.Instance == null) return;

        aiTickTimer += Time.deltaTime;
        if (aiTickTimer < AI_TICK_INTERVAL) return;

        float dt = aiTickTimer;
        aiTickTimer = 0f;

        if (isWalkingToStairPortal)
        {
            Vector3 portalPos = GetNearestStairPortalOnFloor(currentFloorIndex, transform.position);
            if (Vector3.Distance(transform.position, portalPos) <= 4.0f)
            {
                currentFloorIndex = targetFloorAfterStairs;
                Vector3 exitPos = GetNearestStairPortalOnFloor(currentFloorIndex, transform.position) + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-1.5f, 1.5f));
                if (agent != null && agent.isOnNavMesh)
                {
                    agent.Warp(exitPos);
                    isWalkingToStairPortal = false;
                    if (currentTargetZone != null)
                        agent.SetDestination(currentTargetZone.GetRandomPointInZone());
                }
            }
            return;
        }

        if (targetVendingToUse != null)
        {
            float dist = Vector3.Distance(transform.position, targetVendingToUse.transform.position);
            if (dist <= 2.3f)
            {
                targetVendingToUse.DepositBottleForInstantReward(pendingProducedType);
                targetVendingToUse = null;
                NavigateToTargetZone();
            }
            return;
        }

        if (targetBinToUse != null)
        {
            float dist = Vector3.Distance(transform.position, targetBinToUse.transform.position);
            if (dist <= 2.2f)
            {
                if (!targetBinToUse.TryStudentDepositSilent(pendingDepositIsWrongSort))
                {
                    DropWasteOnGround(pendingProducedType);
                }
                targetBinToUse = null;
        targetVendingToUse = null;
                pendingDepositIsWrongSort = false;
                NavigateToTargetZone();
            }
            return;
        }

        wanderTimer -= dt;
        if (wanderTimer <= 0f)
        {
            NavigateToTargetZone();
        }

        if (!isWalkingToStairPortal)
        {
            // Eko-Kültür Doktrini Kademe 3 ('Öz-Yönetimli Öğrenciler'): Normal öğrenciler teneffüste önlerindeki sahipsiz yer çöpünü kendi başlarına kutuya kazandırır!
            if (SchoolSkillTree.IsUnlocked(SkillId.PeerStewardship) && SchoolRTSManager.Instance.CurrentPeriod != SchoolPeriod.Lesson)
            {
                TryVolunteerCleanNearbyGroundWaste();
            }

            wasteTimer += dt;
            if (wasteTimer >= nextWasteInterval)
            {
                ProduceWaste();
                ResetWasteTimer();
            }
        }
    }

    void TryVolunteerCleanNearbyGroundWaste()
    {
        if (Random.value > 0.18f) return; // Her AI tick'te hafif tarama
        foreach (WasteItem w in FindObjectsByType<WasteItem>())
        {
            if (w == null || w.isPickedUp || w.isBeingCollected) continue;
            if (Mathf.Abs(w.transform.position.y - transform.position.y) > 2.2f) continue;

            if (Vector3.Distance(transform.position, w.transform.position) <= 2.8f)
            {
                RecyclingBin bin = RecyclingBin.FindBinForStudentWithinRadius(transform.position, w.wasteType, 16f);
                if (bin != null && bin.TryStudentDepositSilent(false))
                {
                    RecyclingBin.TotalRecyclingScore += 6;
                    FloatingTextManager.Spawn(w.transform.position, "+6 P (Öğrenci Duyarlılığı)", new Color(0.84f, 0.96f, 0.88f), 1.2f);
                    Destroy(w.gameObject);
                    return;
                }
            }
        }
    }

    void ProduceWaste()
    {
        WasteType producedType = (currentTargetZone != null)
            ? currentTargetZone.GetRandomWasteType()
            : (WasteType)Random.Range(0, 4);

        pendingProducedType = producedType;

        float awareness = SchoolRTSManager.Instance.studentEcoAwareness;
        float morale = (SchoolCoreSystems.Instance != null) ? SchoolCoreSystems.Instance.studentMorale : 75f;
        float searchRadius = SchoolRTSManager.Instance.studentBinSearchRadius;

        // Moral düşükse öğrenciler çevre bilinci olsa bile kurallara uymamaya başlar!
        float effectiveCompliance = awareness * Mathf.Lerp(0.45f, 1.05f, morale / 100f);

        bool wantsToUseBin = Random.Range(0f, 100f) < effectiveCompliance;
        if (wantsToUseBin)
        {
            // 1. Öncelik: Plastik veya Cam şişe ise ve aynı katta Akıllı Eko-Otomat varsa otomata atıp okula sıcak para kazandır!
            if (producedType == WasteType.Plastic || producedType == WasteType.Glass)
            {
                SmartEcoVendingDevice vending = SmartEcoVendingDevice.FindNearbyOnFloor(transform.position, searchRadius + 4f);
                if (vending != null)
                {
                    targetVendingToUse = vending;
                    if (agent != null && agent.isOnNavMesh)
                        agent.SetDestination(vending.transform.position);
                    return;
                }
            }

            // 2. Öncelik: Uygun geri dönüşüm kutusu
            RecyclingBin matchingBin = RecyclingBin.FindBinForStudentWithinRadius(transform.position, producedType, searchRadius);
            if (matchingBin != null)
            {
                bool zeroContam = SchoolSkillTree.IsUnlocked(SkillId.PeerStewardship) || SchoolSkillTree.IsUnlocked(SkillId.ZeroWasteFlag);
                float mistakeChance = zeroContam ? 0f : Mathf.Clamp01((90f - awareness) * 0.0022f + (60f - morale) * 0.002f);
                pendingDepositIsWrongSort = (Random.value < mistakeChance);
                targetBinToUse = matchingBin;
                if (agent != null && agent.isOnNavMesh)
                    agent.SetDestination(matchingBin.transform.position);
                return;
            }
            else if (!SchoolSkillTree.IsUnlocked(SkillId.PeerStewardship) && !SchoolSkillTree.IsUnlocked(SkillId.ZeroWasteFlag))
            {
                if (Random.Range(0f, 100f) > awareness)
                {
                    RecyclingBin wrongBin = RecyclingBin.FindAnyNearbyBinOnSameFloor(transform.position, searchRadius * 0.65f);
                    if (wrongBin != null && wrongBin.acceptedType != producedType)
                    {
                        pendingDepositIsWrongSort = true;
                        targetBinToUse = wrongBin;
                        if (agent != null && agent.isOnNavMesh)
                            agent.SetDestination(wrongBin.transform.position);
                        return;
                    }
                }
            }
        }

        DropWasteOnGround(producedType);
    }

    void DropWasteOnGround(WasteType type)
    {
        GameObject wasteObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        wasteObj.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
        float floorBaseY = currentFloorIndex * FLOOR_STEP_Y + 0.25f;
        wasteObj.transform.position = new Vector3(transform.position.x, floorBaseY, transform.position.z);

        WasteItem item = wasteObj.AddComponent<WasteItem>();
        item.wasteType = type;
        wasteObj.name = $"Atik_{item.wasteType}";
        item.ApplyColor();
    }
}
