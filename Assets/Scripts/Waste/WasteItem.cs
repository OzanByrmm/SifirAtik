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
    public WasteType wasteType = WasteType.Plastic;

    [HideInInspector]
    public bool isPickedUp = false;
    [HideInInspector]
    public bool isBeingCollected = false;

    private Collider itemCollider;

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

    void Awake()
    {
        itemCollider = GetComponent<Collider>();
    }

    void Start()
    {
        ApplyColor();
    }

    public void ApplyColor()
    {
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            rend.material.color = GetWasteColor(wasteType);
        }
    }

    public void PickUp(Transform carryParent)
    {
        isPickedUp = true;
        isBeingCollected = false;
        if (itemCollider != null)
            itemCollider.enabled = false;

        transform.SetParent(carryParent);
        transform.localPosition = new Vector3(0f, 1.3f, 0.4f);
    }

    // Çalışan kutu bulamadığında veya oyuncunun emriyle çöpü yere geri bıraktığında:
    public void DropOnGround(Vector3 dropPosition)
    {
        transform.SetParent(null);
        transform.position = new Vector3(dropPosition.x, 0.25f, dropPosition.z);
        isPickedUp = false;
        isBeingCollected = false;

        if (itemCollider != null)
            itemCollider.enabled = true;
    }
}