using UnityEngine;

public class RTSCameraController : MonoBehaviour
{
    [Header("Referanslar")]
    public Transform cameraTransform;

    [Header("Hareket Ayarları (WASD / Ok Tuşları)")]
    public float moveSpeed = 20f;
    public float fastMoveMultiplier = 2f;
    public float movementSmoothing = 10f;

    [Header("Harita Sınırları (Okul Alanı)")]
    public Vector2 mapLimitX = new Vector2(-40f, 40f);
    public Vector2 mapLimitZ = new Vector2(-40f, 40f);

    [Header("Döndürme Ayarları (Q / E veya Orta Fare Tuşu)")]
    public float rotationSpeed = 100f;

    [Header("Yakınlaştırma Ayarları (Mouse Scroll)")]
    public float zoomSpeed = 4f;
    public float minZoomDistance = 6f;
    public float maxZoomDistance = 35f;

    private Vector3 targetPosition;
    private float targetYRotation;
    private float currentZoomDistance;
    private Vector3 cameraLocalDirection;

    // SchoolFloorFocus'un hedef zoom mesafesini okuyabilmesi için:
    public float TargetZoomDistance => currentZoomDistance;

    void Start()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        targetPosition = transform.position;
        targetYRotation = transform.eulerAngles.y;

        cameraLocalDirection = cameraTransform.localPosition.normalized;
        currentZoomDistance = cameraTransform.localPosition.magnitude;
    }

    void Update()
    {
        HandleMovement();
        HandleRotation();
        HandleZoom();
    }

    void HandleMovement()
    {
        float dt = Time.unscaledDeltaTime;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 forward = transform.forward;
        Vector3 right = transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 moveDir = (forward * v + right * h).normalized;

        float currentSpeed = Input.GetKey(KeyCode.LeftShift) 
            ? moveSpeed * fastMoveMultiplier 
            : moveSpeed;

        targetPosition += moveDir * currentSpeed * dt;

        targetPosition.x = Mathf.Clamp(targetPosition.x, mapLimitX.x, mapLimitX.y);
        targetPosition.z = Mathf.Clamp(targetPosition.z, mapLimitZ.x, mapLimitZ.y);

        transform.position = Vector3.Lerp(transform.position, targetPosition, dt * movementSmoothing);
    }

    void HandleRotation()
    {
        float dt = Time.unscaledDeltaTime;

        if (Input.GetKey(KeyCode.Q))
            targetYRotation += rotationSpeed * dt;
        if (Input.GetKey(KeyCode.E))
            targetYRotation -= rotationSpeed * dt;

        if (Input.GetMouseButton(2))
        {
            targetYRotation += Input.GetAxis("Mouse X") * rotationSpeed * 3f * dt;
        }

        Quaternion targetRot = Quaternion.Euler(0f, targetYRotation, 0f);
        transform.rotation = Quaternion.Lerp(transform.rotation, targetRot, dt * movementSmoothing);
    }

    void HandleZoom()
    {
        float dt = Time.unscaledDeltaTime;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            currentZoomDistance -= scroll * zoomSpeed * 10f;
            currentZoomDistance = Mathf.Clamp(currentZoomDistance, minZoomDistance, maxZoomDistance);
        }

        Vector3 targetCamLocalPos = cameraLocalDirection * currentZoomDistance;
        cameraTransform.localPosition = Vector3.Lerp(
            cameraTransform.localPosition, 
            targetCamLocalPos, 
            dt * movementSmoothing
        );
    }

    // Kata tıklandığında kamerayı o katın yüksekliğine ve istenen Zoom mesafesine odaklar!
    public void FocusOnFloorCamera(float floorY, float zoomDist)
    {
        targetPosition.y = floorY;
        currentZoomDistance = Mathf.Clamp(zoomDist, minZoomDistance, maxZoomDistance);
    }
}