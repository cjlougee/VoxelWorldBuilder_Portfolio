using UnityEngine;
using TMPro;

/// <summary>
/// Manages switching between Overview (orbital camera) and Play (first-person) modes.
/// </summary>
public class PlayModeManager : MonoBehaviour
{
    public enum CameraMode { Overview, Play }

    [Header("Mode Settings")]
    public CameraMode currentMode = CameraMode.Overview;
    public KeyCode toggleKey = KeyCode.P;

    [Header("Camera References")]
    private OrbitCamera orbitCamera;
    private FirstPersonController firstPersonController;

    [Header("World References")]
    private VoxelChunk voxelChunk;
    private RoomGenerator roomGenerator;

    [Header("UI References")]
    public GameObject promptPanel;
    public GameObject crosshair;
    public TextMeshProUGUI modeIndicator;

    [Header("Player Settings")]
    public float playerHeight = 4.5f;
    public float spawnHeightOffset = 0.5f;

    void Awake()
    {
        Services.Register(this);
    }

    void Start()
    {
        orbitCamera = Services.Get<OrbitCamera>();
        firstPersonController = Services.Get<FirstPersonController>();
        voxelChunk = Services.Get<VoxelChunk>();
        roomGenerator = Services.Get<RoomGenerator>();

        SetMode(CameraMode.Overview);
    }

    void Update()
    {
        if (InputFocusHelper.IsInputFieldFocused()) return;

        if (Input.GetKeyDown(toggleKey))
        {
            ToggleMode();
        }

        // ESC to return to Overview from Play mode
        if (currentMode == CameraMode.Play && Input.GetKeyDown(KeyCode.Escape))
        {
            SetMode(CameraMode.Overview);
        }
    }

    public void ToggleMode()
    {
        SetMode(currentMode == CameraMode.Overview ? CameraMode.Play : CameraMode.Overview);
    }

    public void SetMode(CameraMode mode)
    {
        currentMode = mode;

        if (mode == CameraMode.Overview)
        {
            EnterOverviewMode();
        }
        else
        {
            EnterPlayMode();
        }

        UpdateUI();
    }

    void EnterOverviewMode()
    {
        // Enable orbital camera
        if (orbitCamera != null)
        {
            orbitCamera.gameObject.SetActive(true);
        }

        // Disable first person controller
        if (firstPersonController != null)
        {
            firstPersonController.gameObject.SetActive(false);
        }

        // Unlock cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("Entered Overview mode");
    }

    void EnterPlayMode()
    {
        Vector3 spawnPos = CalculateSpawnPosition();

        // Disable orbital camera
        if (orbitCamera != null)
        {
            orbitCamera.gameObject.SetActive(false);
        }

        // Enable and position first person controller
        if (firstPersonController != null)
        {
            firstPersonController.gameObject.SetActive(true);
            firstPersonController.enabled = true; // Ensure component is enabled (UI might have disabled it)
            firstPersonController.SetPosition(spawnPos);
            firstPersonController.ResetLook();
        }

        // Clear any UI selection that might steal input
        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }

        // Lock cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Debug.Log($"Entered Play mode at {spawnPos}");
    }

    Vector3 CalculateSpawnPosition()
    {
        float voxelSize = voxelChunk != null ? voxelChunk.voxelSize : 1f;
        Vector3 defaultSpawn = new Vector3(8, 10, 8) * voxelSize;

        if (voxelChunk == null) return defaultSpawn;

        switch (voxelChunk.generationMode)
        {
            case VoxelChunk.GenerationMode.Room:
                return GetRoomSpawnPosition(voxelSize);

            case VoxelChunk.GenerationMode.Scene:
            case VoxelChunk.GenerationMode.Terrain:
                return GetTerrainSpawnPosition(voxelSize);

            default:
                return defaultSpawn;
        }
    }

    Vector3 GetRoomSpawnPosition(float voxelSize)
    {
        if (roomGenerator != null)
        {
            // Spawn in center of room, on floor
            float x = (roomGenerator.currentRoomWidth / 2f + 1) * voxelSize;
            float z = (roomGenerator.currentRoomDepth / 2f + 1) * voxelSize;
            float y = (1 + playerHeight / 2f + spawnHeightOffset) * voxelSize;

            return new Vector3(x, y, z);
        }

        return new Vector3(8, 5, 8) * voxelSize;
    }

    Vector3 GetTerrainSpawnPosition(float voxelSize)
    {
        VoxelData data = voxelChunk?.GetVoxelData();
        if (data == null) 
        {
            Debug.LogWarning("PlayModeManager: VoxelData is null, using default spawn.");
            return new Vector3(16, 15, 16) * voxelSize;
        }

        // Default to center if no specific scene data
        int centerX = data.Width / 2;
        int centerZ = data.Depth / 2;
        
        // Ensure coordinates are within bounds
        centerX = Mathf.Clamp(centerX, 0, data.Width - 1);
        centerZ = Mathf.Clamp(centerZ, 0, data.Depth - 1);

        int groundY = FindGroundLevel(data, centerX, centerZ);

        float x = centerX * voxelSize;
        float z = centerZ * voxelSize;
        float y = (groundY + playerHeight / 2f + spawnHeightOffset) * voxelSize;

        Debug.Log($"Spawn calculated at voxel ({centerX}, {groundY}, {centerZ}) -> World ({x}, {y}, {z})");
        return new Vector3(x, y, z);
    }

    int FindGroundLevel(VoxelData data, int x, int z)
    {
        for (int y = data.Height - 1; y >= 0; y--)
        {
            if (!data.IsAir(x, y, z))
            {
                return y + 1;
            }
        }
        return 1;
    }

    void UpdateUI()
    {
        if (promptPanel != null)
        {
            promptPanel.SetActive(currentMode == CameraMode.Overview);
        }

        if (crosshair != null)
        {
            crosshair.SetActive(currentMode == CameraMode.Play);
        }

        if (modeIndicator != null)
        {
            modeIndicator.text = currentMode == CameraMode.Overview
                ? "Overview [P]"
                : "Play Mode [ESC]";
        }
    }
}
