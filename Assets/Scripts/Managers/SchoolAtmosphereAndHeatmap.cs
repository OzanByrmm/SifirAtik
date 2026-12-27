using UnityEngine;

public class SchoolAtmosphereAndHeatmap : MonoBehaviour
{
    public static SchoolAtmosphereAndHeatmap Instance { get; private set; }

    public bool IsHeatmapActive { get; private set; }

    private const int GRID_X = 6;
    private const int GRID_Z = 4;
    private const float MIN_X = -26f;
    private const float MAX_X = 22f;
    private const float MIN_Z = -15f;
    private const float MAX_Z = 15f;

    private GameObject heatmapRoot;
    private readonly Renderer[] cellRenderers = new Renderer[GRID_X * GRID_Z];
    private readonly Vector3[] cellCenters = new Vector3[GRID_X * GRID_Z];
    private Material sharedHeatmapMat;
    private MaterialPropertyBlock cellMpb;
    private float heatmapTickTimer = 0f;

    private float stinkTickTimer = 0f;
    private Light sunLight;
    private ParticleSystem winterWeatherParticles;
    private Quaternion baseSunRotation;

    void Awake()
    {
        Instance = this;
        cellMpb = new MaterialPropertyBlock();
    }

    void Start()
    {
        FindDirectionalLight();
        BuildHeatmapGrid();
        BuildWinterWeatherParticles();
    }

    void FindDirectionalLight()
    {
        Light[] lights = FindObjectsByType<Light>();
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].type == LightType.Directional)
            {
                sunLight = lights[i];
                baseSunRotation = sunLight.transform.rotation;
                return;
            }
        }
    }

    public void ToggleHeatmap()
    {
        IsHeatmapActive = !IsHeatmapActive;
        SchoolAudioAndJuice.Instance?.PlayUIClick();
        UpdateHeatmapVisibilityAndColors();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.H) && !GameStateManager.IsAnyFullscreenModalOpen)
        {
            ToggleHeatmap();
        }

        UpdateDayAndSeasonAtmosphere();

        if (IsHeatmapActive)
        {
            heatmapTickTimer += Time.unscaledDeltaTime;
            if (heatmapTickTimer >= 0.35f)
            {
                heatmapTickTimer = 0f;
                UpdateHeatmapVisibilityAndColors();
            }
        }

        // Mekanın cezası: taşan/kirli kutu kokusu yakınındaki öğrencilerin moralini aşındırır
        if (SchoolRTSManager.Instance != null && !SchoolRTSManager.Instance.IsPaused)
        {
            stinkTickTimer += Time.deltaTime;
            if (stinkTickTimer >= 2.2f)
            {
                stinkTickTimer = 0f;
                ApplySpatialStinkMoraleDrain();
            }
        }
    }

    void ApplySpatialStinkMoraleDrain()
    {
        int exposedStudents = 0;
        for (int bIdx = 0; bIdx < RecyclingBin.AllBins.Count; bIdx++)
        {
            RecyclingBin b = RecyclingBin.AllBins[bIdx];
            if (b == null || b.isGeneralDumpster) continue;
            if (!b.IsFull && !b.isContaminated) continue;

            Vector3 bp = b.transform.position;
            for (int sIdx = 0; sIdx < StudentNPC.AllStudents.Count; sIdx++)
            {
                StudentNPC st = StudentNPC.AllStudents[sIdx];
                if (st == null) continue;
                if (Mathf.Abs(st.transform.position.y - bp.y) > 2.5f) continue;
                if (Vector3.Distance(st.transform.position, bp) <= 4.5f)
                {
                    exposedStudents++;
                    if (exposedStudents >= 2)
                    {
                        SchoolCoreSystems.Instance?.ModifyMorale(-0.25f);
                        return;
                    }
                }
            }
        }
    }

    void UpdateDayAndSeasonAtmosphere()
    {
        bool isWinter = SchoolCalendarAndInspector.Instance != null && SchoolCalendarAndInspector.Instance.IsWinterCourtyardClosed;

        if (sunLight != null && SchoolRTSManager.Instance != null)
        {
            // 08:30 (510) -> 12:30 (750) -> 16:30 (990)
            float t = Mathf.Clamp01((SchoolRTSManager.Instance.CurrentTotalMinutes - 510f) / 480f);
            Color morning = new Color(0.84f, 0.90f, 1.00f);
            Color midday = new Color(1.00f, 0.98f, 0.93f);
            Color evening = new Color(1.00f, 0.72f, 0.48f);

            Color dayCol = (t < 0.5f)
                ? Color.Lerp(morning, midday, t * 2f)
                : Color.Lerp(midday, evening, (t - 0.5f) * 2f);

            float intensity = (t < 0.5f)
                ? Mathf.Lerp(0.85f, 1.15f, t * 2f)
                : Mathf.Lerp(1.15f, 0.72f, (t - 0.5f) * 2f);

            if (isWinter)
            {
                dayCol = Color.Lerp(dayCol, new Color(0.74f, 0.80f, 0.90f), 0.55f);
                intensity *= 0.82f;
            }

            sunLight.color = Color.Lerp(sunLight.color, dayCol, Time.unscaledDeltaTime * 2.5f);
            sunLight.intensity = Mathf.Lerp(sunLight.intensity, intensity, Time.unscaledDeltaTime * 2.5f);

            float pitch = Mathf.Lerp(32f, 62f, Mathf.Sin(t * Mathf.PI));
            float yaw = Mathf.Lerp(-48f, 48f, t);
            Quaternion targetRot = Quaternion.Euler(pitch, yaw, 0f);
            sunLight.transform.rotation = Quaternion.Slerp(sunLight.transform.rotation, targetRot, Time.unscaledDeltaTime * 1.5f);
        }

        if (winterWeatherParticles != null)
        {
            if (isWinter && !winterWeatherParticles.isPlaying)
                winterWeatherParticles.Play();
            else if (!isWinter && winterWeatherParticles.isPlaying)
                winterWeatherParticles.Stop();
        }
    }

    void BuildHeatmapGrid()
    {
        heatmapRoot = new GameObject("Heatmap_Overlay_Grid");
        heatmapRoot.transform.SetParent(transform);

        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        sharedHeatmapMat = new Material(sh);
        if (sharedHeatmapMat.HasProperty("_Surface")) sharedHeatmapMat.SetFloat("_Surface", 1f);
        if (sharedHeatmapMat.HasProperty("_SrcBlend")) sharedHeatmapMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (sharedHeatmapMat.HasProperty("_DstBlend")) sharedHeatmapMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (sharedHeatmapMat.HasProperty("_ZWrite")) sharedHeatmapMat.SetFloat("_ZWrite", 0f);
        sharedHeatmapMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        sharedHeatmapMat.renderQueue = 3000;

        float cellW = (MAX_X - MIN_X) / GRID_X;
        float cellD = (MAX_Z - MIN_Z) / GRID_Z;

        int idx = 0;
        for (int gx = 0; gx < GRID_X; gx++)
        {
            for (int gz = 0; gz < GRID_Z; gz++)
            {
                float cx = MIN_X + (gx + 0.5f) * cellW;
                float cz = MIN_Z + (gz + 0.5f) * cellD;

                GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = $"HeatCell_{gx}_{gz}";
                tile.transform.SetParent(heatmapRoot.transform);
                tile.transform.position = new Vector3(cx, 0.08f, cz);
                tile.transform.localScale = new Vector3(cellW - 0.25f, 0.03f, cellD - 0.25f);
                Destroy(tile.GetComponent<Collider>());

                Renderer r = tile.GetComponent<Renderer>();
                r.sharedMaterial = sharedHeatmapMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;

                cellRenderers[idx] = r;
                cellCenters[idx] = new Vector3(cx, 0f, cz);
                idx++;
            }
        }

        heatmapRoot.SetActive(false);
    }

    void UpdateHeatmapVisibilityAndColors()
    {
        if (heatmapRoot == null) return;
        int floorIdx = (SchoolFloorFocus.Instance != null) ? SchoolFloorFocus.Instance.CurrentFloorIndex : 0;
        bool visible = IsHeatmapActive && floorIdx < 4;
        if (heatmapRoot.activeSelf != visible)
            heatmapRoot.SetActive(visible);

        if (!visible) return;

        float floorY = floorIdx * 5.5f;
        float overlayY = floorY + 0.12f;

        for (int i = 0; i < cellRenderers.Length; i++)
        {
            Renderer r = cellRenderers[i];
            if (r == null) continue;

            Vector3 c = cellCenters[i];
            r.transform.position = new Vector3(c.x, overlayY, c.z);

            float dirtScore = 0f;
            for (int wIdx = 0; wIdx < WasteItem.AllItems.Count; wIdx++)
            {
                WasteItem w = WasteItem.AllItems[wIdx];
                if (w == null || w.isPickedUp) continue;
                if (Mathf.Abs(w.transform.position.y - floorY) > 2.6f) continue;
                if (Mathf.Abs(w.transform.position.x - c.x) <= 5.0f && Mathf.Abs(w.transform.position.z - c.z) <= 4.6f)
                    dirtScore += 1.0f;
            }

            for (int bIdx = 0; bIdx < RecyclingBin.AllBins.Count; bIdx++)
            {
                RecyclingBin b = RecyclingBin.AllBins[bIdx];
                if (b == null || b.isGeneralDumpster) continue;
                if (Mathf.Abs(b.transform.position.y - floorY) > 2.6f) continue;
                if (Mathf.Abs(b.transform.position.x - c.x) <= 5.2f && Mathf.Abs(b.transform.position.z - c.z) <= 4.8f)
                {
                    if (b.IsFull || b.isContaminated) dirtScore += 3.5f;
                    else if (b.ActualPercentage >= 80f) dirtScore += 1.5f;
                }
            }

            Color col;
            if (dirtScore <= 0.1f)
                col = new Color(0.22f, 0.78f, 0.44f, 0.20f);
            else if (dirtScore < 3.5f)
                col = Color.Lerp(new Color(0.22f, 0.78f, 0.44f, 0.24f), new Color(0.98f, 0.78f, 0.16f, 0.36f), dirtScore / 3.5f);
            else
                col = Color.Lerp(new Color(0.98f, 0.78f, 0.16f, 0.36f), new Color(0.92f, 0.20f, 0.20f, 0.48f), Mathf.Clamp01((dirtScore - 3.5f) / 4.5f));

            cellMpb.SetColor("_BaseColor", col);
            cellMpb.SetColor("_Color", col);
            r.SetPropertyBlock(cellMpb);
        }
    }

    void BuildWinterWeatherParticles()
    {
        GameObject obj = new GameObject("WinterSnowParticles");
        obj.transform.SetParent(transform);
        obj.transform.position = new Vector3(0f, 28f, -10f);

        winterWeatherParticles = obj.AddComponent<ParticleSystem>();
        winterWeatherParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = winterWeatherParticles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = 4.2f;
        main.startSpeed = 7.5f;
        main.startSize = 0.24f;
        main.startColor = new Color(0.88f, 0.94f, 1.0f, 0.75f);
        main.gravityModifier = 0.12f;
        main.maxParticles = 240;

        var emission = winterWeatherParticles.emission;
        emission.rateOverTime = 45f;

        var shape = winterWeatherParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(72f, 1f, 72f);

        obj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        var rend = obj.GetComponent<ParticleSystemRenderer>();
        rend.material = SchoolAudioAndJuice.CreateUrpParticleMaterial(new Color(0.90f, 0.95f, 1f, 0.78f));
    }
}
