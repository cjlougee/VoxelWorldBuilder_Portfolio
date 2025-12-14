using UnityEngine;

public class OrbitCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    
    [Header("Orbit Settings")]
    public float distance = 10f;
    public float rotationSpeed = 100f;
    public float zoomSpeed = 10f;
    public float smoothSpeed = 10f;

    public float panSpeed = 0.5f;
    
    [Header("Distance Limits")]
    public float minDistance = 2f;
    public float maxDistance = 50f;
    
    [Header("Angle Limits")]
    public float minVerticalAngle = 10f;
    public float maxVerticalAngle = 80f;

    private float targetRotationX = 0f;
    private float targetRotationY = 45f;
    
    // Current rotation angles
    private float currentRotationX = 0f;
    private float currentRotationY = 45f;

    void Awake()
    {
        Services.Register(this);
    }

    void Start()
    {
        // If no target assigned, create one at world origin
        if (target == null)
        {
            GameObject targetObj = new GameObject("CameraTarget");
            target = targetObj.transform;
            target.position = Vector3.zero;
            Debug.Log("No target assigned, created one at origin");
        }
        
        // Set initial camera position
        UpdateCameraPosition();
    }
    
    void LateUpdate()
    {
        // Skip camera input when UI panels are open
        if (SaveLoadUI.Instance != null && SaveLoadUI.Instance.IsAnyPanelOpen())
        {
            UpdateCameraPosition(); // Still update position for smooth visuals
            return;
        }

        HandleRotation();
        HandleZoom();
        HandlePan();
        UpdateCameraPosition();
    }
    
    void HandleRotation()
    {
        // Only rotate when right mouse button is held
        if (Input.GetMouseButton(1))
        {
            // Get mouse movement
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");

            // Update TARGET angles (not current angles)
            targetRotationX += mouseX * rotationSpeed * Time.deltaTime;
            targetRotationY -= mouseY * rotationSpeed * Time.deltaTime;
            
            // Clamp vertical angle so camera doesn't flip upside down
            targetRotationY = Mathf.Clamp(targetRotationY, minVerticalAngle, maxVerticalAngle);
        }

        // Smoothly interpolate current to target
        currentRotationX = Mathf.Lerp(currentRotationX, targetRotationX, smoothSpeed * Time.deltaTime);
        currentRotationY = Mathf.Lerp(currentRotationY, targetRotationY, smoothSpeed * Time.deltaTime);
    }
    
    void HandleZoom()
    {
        // Get scroll wheel input
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        
        if (scroll != 0)
        {
            // Change distance
            distance -= scroll * zoomSpeed;
            
            // Clamp to min/max
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }
    }
    
    void UpdateCameraPosition()
    {
        // Create rotation from angles
        Quaternion rotation = Quaternion.Euler(currentRotationY, currentRotationX, 0);
        
        // Calculate position: start at (0,0,-distance), rotate, then offset by target
        Vector3 offset = rotation * new Vector3(0, 0, -distance);
        
        // Set camera position and rotation
        transform.position = target.position + offset;
        transform.LookAt(target.position);
    }

    void HandlePan()
    {
        // Middle mouse button
        if (Input.GetMouseButton(2))
        {
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");
            
            // Calculate right and up directions relative to camera
            Vector3 right = transform.right;
            Vector3 up = transform.up;
            
            // Move target
            Vector3 movement = (-right * mouseX + -up * mouseY) * panSpeed;
            target.position += movement;
        }
    }

}