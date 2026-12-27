using System.Collections.Generic;
using UnityEngine;

public enum WasteType
{
    Plastic = 0, // Sarı
    Paper = 1,   // Mavi
    Glass = 2,   // Yeşil
    Organic = 3  // Kahverengi
}

public class WasteItem : MonoBehaviour
{
    public static readonly List<WasteItem> AllItems = new List<WasteItem>();
    public const int MaxActiveGroundWaste = 160;

    private static readonly Queue<WasteItem> pool = new Queue<WasteItem>();
    private static Material[] sharedWasteMaterials;

    public WasteType wasteType = WasteType.Plastic;

    [HideInInspector]
    public bool isPickedUp = false;
    [HideInInspector]
    public bool isBeingCollected = false;

    private Collider itemCollider;
    private Renderer[] cachedRenderers;
    private Collider[] cachedColliders;
    private bool lastFloorVisible = true;
    private bool hasVisState = false;

    public static Color GetWasteColor(WasteType type)
    {
        switch (type)
        {
            case WasteType.Plastic: return new Color(1f, 0.85f, 0.1f);
            case WasteType.Paper:   return new Color(0.15f, 0.45f, 0.9f);
            case WasteType.Glass:   return new Color(0.15f, 0.75f, 0.3f);
            case WasteType.Organic: return new Color(0.55f, 0.35f, 0.15f);
            default: return Color.white;
        }
    }

    public static string GetTurkishName(WasteType type)
    {
        switch (type)
        {
            case WasteType.Plastic: return "Plastik";
            case WasteType.Paper:   return "Kağıt";
            case WasteType.Glass:   return "Cam";
            case WasteType.Organic: return "Organik";
            default: return "Atık";
        }
    }

    static void EnsureSharedMaterials()
    {
        if (sharedWasteMaterials != null && sharedWasteMaterials.Length == 4 && sharedWasteMaterials[0] != null)
            return;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");

        sharedWasteMaterials = new Material[4];
        for (int i = 0; i < 4; i++)
        {
            Material mat = new Material(sh);
            mat.color = GetWasteColor((WasteType)i);
            mat.enableInstancing = true;
            sharedWasteMaterials[i] = mat;
        }
    }

    public static WasteItem Spawn(WasteType type, Vector3 worldPos)
    {
        if (AllItems.Count >= MaxActiveGroundWaste)
            return null;

        WasteItem item = null;
        while (pool.Count > 0 && item == null)
        {
            item = pool.Dequeue();
        }

        if (item == null)
        {
            GameObject wasteObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            wasteObj.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            item = wasteObj.AddComponent<WasteItem>();
        }

        item.CacheComponentsIfNeeded();
        item.isPickedUp = false;
        item.isBeingCollected = false;
        item.wasteType = type;
        item.transform.SetParent(null);
        item.transform.position = worldPos;
        item.gameObject.name = $"Atik_{type}";
        item.hasVisState = false;
        item.gameObject.SetActive(true);

        if (item.itemCollider != null)
            item.itemCollider.enabled = true;

        item.ApplyColor();

        bool visibleNow = (SchoolFloorFocus.Instance == null) || SchoolFloorFocus.Instance.IsYVisibleOnCurrentFloor(worldPos.y);
        item.SetFloorVisible(visibleNow, force: true);

        return item;
    }

    public static void Despawn(WasteItem item)
    {
        if (item == null) return;

        item.isPickedUp = false;
        item.isBeingCollected = false;
        item.transform.SetParent(null);
        item.gameObject.SetActive(false);

        if (pool.Count < MaxActiveGroundWaste)
        {
            pool.Enqueue(item);
        }
        else
        {
            Destroy(item.gameObject);
        }
    }

    public static void ClearAllStaticState()
    {
        AllItems.Clear();
        pool.Clear();
        sharedWasteMaterials = null;
    }

    void Awake()
    {
        CacheComponentsIfNeeded();
    }

    void CacheComponentsIfNeeded()
    {
        if (itemCollider == null)
            itemCollider = GetComponent<Collider>();
        if (cachedRenderers == null)
            cachedRenderers = GetComponentsInChildren<Renderer>(true);
        if (cachedColliders == null)
            cachedColliders = GetComponentsInChildren<Collider>(true);
    }

    void OnEnable()
    {
        if (!AllItems.Contains(this))
            AllItems.Add(this);
    }

    void OnDisable()
    {
        AllItems.Remove(this);
    }

    void Start()
    {
        ApplyColor();
    }

    public void ApplyColor()
    {
        EnsureSharedMaterials();
        CacheComponentsIfNeeded();

        int idx = Mathf.Clamp((int)wasteType, 0, 3);
        Material targetMat = sharedWasteMaterials[idx];
        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            if (cachedRenderers[i] != null)
                cachedRenderers[i].sharedMaterial = targetMat;
        }
    }

    public void SetFloorVisible(bool visible, bool force = false)
    {
        if (!force && hasVisState && lastFloorVisible == visible)
            return;

        CacheComponentsIfNeeded();
        hasVisState = true;
        lastFloorVisible = visible;

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            if (cachedRenderers[i] != null)
                cachedRenderers[i].enabled = visible;
        }

        bool colState = visible && !isPickedUp;
        for (int i = 0; i < cachedColliders.Length; i++)
        {
            if (cachedColliders[i] != null)
                cachedColliders[i].enabled = colState;
        }
    }

    public void PickUp(Transform carryParent)
    {
        isPickedUp = true;
        isBeingCollected = false;
        CacheComponentsIfNeeded();

        for (int i = 0; i < cachedColliders.Length; i++)
        {
            if (cachedColliders[i] != null)
                cachedColliders[i].enabled = false;
        }

        transform.SetParent(carryParent);
        transform.localPosition = new Vector3(0f, 1.3f, 0.4f);
    }

    public void DropOnGround(Vector3 dropPosition)
    {
        transform.SetParent(null);
        transform.position = new Vector3(dropPosition.x, dropPosition.y, dropPosition.z);
        isPickedUp = false;
        isBeingCollected = false;

        bool visibleNow = (SchoolFloorFocus.Instance == null) || SchoolFloorFocus.Instance.IsYVisibleOnCurrentFloor(dropPosition.y);
        SetFloorVisible(visibleNow, force: true);
    }
}
