using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using TMPro;

/// <summary>
/// Editor utility for automating Voxelworld scene setup.
/// Creates and wires all required GameObjects and components.
/// </summary>
public class VoxelworldSetup : Editor
{
    #region Menu Items

    [MenuItem("Voxelworld/Setup All", false, 0)]
    public static void SetupAll()
    {
        Debug.Log("[Voxelworld] Starting complete setup...");
        SetupCore();
        SetupPlayer();
        SetupUI();
        SetupSaveSystem();
        SetupTestLoader();
        OrganizeHierarchy();
        ValidateSetup();
        Debug.Log("[Voxelworld] Setup complete!");
    }

    [MenuItem("Voxelworld/Setup Core", false, 20)]
    public static void SetupCore()
    {
        Debug.Log("[Voxelworld] Setting up Core systems...");

        // VoxelChunk - the main voxel world
        var voxelChunk = FindOrCreate<VoxelChunk>("VoxelChunk");

        // Ensure it has a material
        var meshRenderer = voxelChunk.GetComponent<MeshRenderer>();
        if (meshRenderer != null && meshRenderer.sharedMaterial == null)
        {
            meshRenderer.sharedMaterial = new Material(Shader.Find("Standard"));
            meshRenderer.sharedMaterial.name = "VoxelMaterial";
        }

        // RoomGenerator
        var roomGenerator = FindOrCreate<RoomGenerator>("RoomGenerator");

        // SceneGenerator
        var sceneGenerator = FindOrCreate<SceneGenerator>("SceneGenerator");

        // AIGenerator
        var aiGenerator = FindOrCreate<AIGenerator>("AIGenerator");

        MarkSceneDirty();
        Debug.Log("[Voxelworld] Core systems setup complete.");
    }

    [MenuItem("Voxelworld/Setup Player", false, 21)]
    public static void SetupPlayer()
    {
        Debug.Log("[Voxelworld] Setting up Player systems...");

        // Get references we'll need
        var voxelChunk = Object.FindAnyObjectByType<VoxelChunk>();
        var roomGenerator = Object.FindAnyObjectByType<RoomGenerator>();

        // OrbitCamera
        var orbitCamera = FindOrCreate<OrbitCamera>("OrbitCamera");
        var orbitCameraCam = orbitCamera.GetComponent<Camera>();
        if (orbitCameraCam == null)
        {
            orbitCameraCam = orbitCamera.gameObject.AddComponent<Camera>();
        }
        // Ensure URP camera data component exists
        if (orbitCameraCam.GetComponent<UniversalAdditionalCameraData>() == null)
        {
            orbitCameraCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        }
        orbitCameraCam.tag = "MainCamera";

        // Create orbit target if needed
        if (orbitCamera.target == null)
        {
            var targetGO = new GameObject("OrbitTarget");
            targetGO.transform.position = Vector3.zero;
            orbitCamera.target = targetGO.transform;
            Undo.RegisterCreatedObjectUndo(targetGO, "Create Orbit Target");
        }

        // Player with FirstPersonController
        var fpsController = FindOrCreate<FirstPersonController>("Player");
        var player = fpsController.gameObject;

        // CharacterController
        var charController = player.GetComponent<CharacterController>();
        if (charController == null)
        {
            charController = player.AddComponent<CharacterController>();
            charController.height = 1.8f;
            charController.radius = 0.4f;
            charController.center = new Vector3(0, 0.9f, 0);
        }

        // Player camera as child
        var playerCamTransform = FindOrCreateChild(player.transform, "PlayerCamera");
        var playerCam = playerCamTransform.GetComponent<Camera>();
        if (playerCam == null)
        {
            playerCam = playerCamTransform.gameObject.AddComponent<Camera>();
        }
        // Ensure URP camera data component exists
        if (playerCam.GetComponent<UniversalAdditionalCameraData>() == null)
        {
            playerCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        }
        playerCamTransform.localPosition = new Vector3(0, 1.6f, 0);
        // Camera stays enabled - PlayModeManager controls visibility via GameObject.SetActive
        fpsController.cameraTransform = playerCamTransform;

        // PlayModeManager
        var playModeManager = FindOrCreate<PlayModeManager>("PlayModeManager");

        // Position player off to the side initially
        player.transform.position = new Vector3(20, 5, 20);

        MarkSceneDirty();
        Debug.Log("[Voxelworld] Player systems setup complete.");
    }

    [MenuItem("Voxelworld/Setup UI", false, 22)]
    public static void SetupUI()
    {
        Debug.Log("[Voxelworld] Setting up UI...");

        // Ensure EventSystem exists
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var eventSystemGO = new GameObject("EventSystem");
            eventSystemGO.AddComponent<EventSystem>();
            eventSystemGO.AddComponent<StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(eventSystemGO, "Create EventSystem");
        }

        // Main Canvas
        var canvas = GetOrCreateMainCanvas();
        var canvasTransform = canvas.GetComponent<RectTransform>();

        // === Prompt Panel (Top) ===
        var promptPanel = CreatePanel(canvasTransform, "PromptPanel", new Vector2(800, 100), new Color(0, 0, 0, 0.5f));
        var promptRect = promptPanel.GetComponent<RectTransform>();
        promptRect.anchorMin = new Vector2(0.5f, 1);
        promptRect.anchorMax = new Vector2(0.5f, 1);
        promptRect.pivot = new Vector2(0.5f, 1);
        promptRect.anchoredPosition = new Vector2(0, -10);

        // Prompt Input Field
        var promptInput = CreateInputField(promptPanel.transform, "PromptInput", "Describe what to generate...", new Vector2(600, 40));
        var promptInputRect = promptInput.GetComponent<RectTransform>();
        promptInputRect.anchoredPosition = new Vector2(-60, 0);

        // Generate Button
        var generateBtn = CreateButton(promptPanel.transform, "GenerateButton", "Generate", new Vector2(120, 40));
        var generateBtnRect = generateBtn.GetComponent<RectTransform>();
        generateBtnRect.anchoredPosition = new Vector2(330, 0);

        // Status Text
        var statusText = CreateLabel(promptPanel.transform, "StatusText", "", 14);
        var statusRect = statusText.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0.5f, 0);
        statusRect.anchorMax = new Vector2(0.5f, 0);
        statusRect.anchoredPosition = new Vector2(0, 15);
        statusRect.sizeDelta = new Vector2(600, 30);

        // === Mode Indicator (Top-Right) ===
        var modeIndicator = CreateLabel(canvasTransform, "ModeIndicator", "OVERVIEW MODE", 18);
        var modeRect = modeIndicator.GetComponent<RectTransform>();
        modeRect.anchorMin = new Vector2(1, 1);
        modeRect.anchorMax = new Vector2(1, 1);
        modeRect.pivot = new Vector2(1, 1);
        modeRect.anchoredPosition = new Vector2(-20, -20);
        modeRect.sizeDelta = new Vector2(200, 30);
        modeIndicator.alignment = TextAlignmentOptions.Right;

        // === Crosshair (Center, for Play Mode) ===
        var crosshair = new GameObject("Crosshair");
        crosshair.transform.SetParent(canvasTransform, false);
        var crosshairImage = crosshair.AddComponent<Image>();
        crosshairImage.color = new Color(1, 1, 1, 0.7f);
        var crosshairRect = crosshair.GetComponent<RectTransform>();
        crosshairRect.anchorMin = new Vector2(0.5f, 0.5f);
        crosshairRect.anchorMax = new Vector2(0.5f, 0.5f);
        crosshairRect.sizeDelta = new Vector2(4, 4);
        crosshair.SetActive(false); // Hidden by default (Overview mode)
        Undo.RegisterCreatedObjectUndo(crosshair, "Create Crosshair");

        // === Wire UI References ===
        var aiGenerator = Object.FindAnyObjectByType<AIGenerator>();
        if (aiGenerator != null)
        {
            aiGenerator.promptInputField = promptInput;
            aiGenerator.generateButton = generateBtn;
            aiGenerator.statusText = statusText;
        }

        var playModeManager = Object.FindAnyObjectByType<PlayModeManager>();
        if (playModeManager != null)
        {
            playModeManager.promptPanel = promptPanel;
            playModeManager.crosshair = crosshair;
            playModeManager.modeIndicator = modeIndicator;
        }

        MarkSceneDirty();
        Debug.Log("[Voxelworld] UI setup complete.");
    }

    [MenuItem("Voxelworld/Setup Save System", false, 23)]
    public static void SetupSaveSystem()
    {
        Debug.Log("[Voxelworld] Setting up Save System...");

        var canvas = GetOrCreateMainCanvas();
        var canvasTransform = canvas.GetComponent<RectTransform>();

        // SaveManager
        var saveManager = FindOrCreate<SaveManager>("SaveManager");

        // SaveLoadUI
        var saveLoadUI = FindOrCreate<SaveLoadUI>("SaveLoadUI");

        // === Save Panel ===
        var savePanel = CreatePanel(canvasTransform, "SavePanel", new Vector2(400, 300), new Color(0.1f, 0.1f, 0.1f, 0.95f));
        var savePanelRect = savePanel.GetComponent<RectTransform>();
        savePanelRect.anchoredPosition = Vector2.zero;

        // Save Panel Title
        var saveTitle = CreateLabel(savePanel.transform, "Title", "Save World", 20);
        var saveTitleRect = saveTitle.GetComponent<RectTransform>();
        saveTitleRect.anchorMin = new Vector2(0.5f, 1);
        saveTitleRect.anchorMax = new Vector2(0.5f, 1);
        saveTitleRect.anchoredPosition = new Vector2(0, -25);

        // Save Name Input
        var saveNameInput = CreateInputField(savePanel.transform, "SaveNameInput", "Enter save name...", new Vector2(350, 40));
        var saveNameRect = saveNameInput.GetComponent<RectTransform>();
        saveNameRect.anchoredPosition = new Vector2(0, 50);

        // Description Input
        var descInput = CreateInputField(savePanel.transform, "DescriptionInput", "Description (optional)...", new Vector2(350, 60));
        var descRect = descInput.GetComponent<RectTransform>();
        descRect.anchoredPosition = new Vector2(0, -20);
        descRect.sizeDelta = new Vector2(350, 60);

        // Save Button
        var saveBtn = CreateButton(savePanel.transform, "SaveButton", "Save", new Vector2(100, 35));
        var saveBtnRect = saveBtn.GetComponent<RectTransform>();
        saveBtnRect.anchoredPosition = new Vector2(-60, -90);

        // Cancel Button
        var saveCancelBtn = CreateButton(savePanel.transform, "CancelButton", "Cancel", new Vector2(100, 35));
        var saveCancelRect = saveCancelBtn.GetComponent<RectTransform>();
        saveCancelRect.anchoredPosition = new Vector2(60, -90);

        // Error Text
        var saveErrorText = CreateLabel(savePanel.transform, "ErrorText", "", 12);
        saveErrorText.color = Color.red;
        var saveErrorRect = saveErrorText.GetComponent<RectTransform>();
        saveErrorRect.anchorMin = new Vector2(0.5f, 0);
        saveErrorRect.anchorMax = new Vector2(0.5f, 0);
        saveErrorRect.anchoredPosition = new Vector2(0, 30);
        saveErrorRect.sizeDelta = new Vector2(350, 25);

        savePanel.SetActive(false);

        // === Load Panel ===
        var loadPanel = CreatePanel(canvasTransform, "LoadPanel", new Vector2(500, 400), new Color(0.1f, 0.1f, 0.1f, 0.95f));
        var loadPanelRect = loadPanel.GetComponent<RectTransform>();
        loadPanelRect.anchoredPosition = Vector2.zero;

        // Load Panel Title
        var loadTitle = CreateLabel(loadPanel.transform, "Title", "Load World", 20);
        var loadTitleRect = loadTitle.GetComponent<RectTransform>();
        loadTitleRect.anchorMin = new Vector2(0.5f, 1);
        loadTitleRect.anchorMax = new Vector2(0.5f, 1);
        loadTitleRect.anchoredPosition = new Vector2(0, -25);

        // ScrollView for save list
        var scrollView = CreateScrollView(loadPanel.transform, "SaveListScroll", new Vector2(460, 280));
        var scrollRect = scrollView.GetComponent<RectTransform>();
        scrollRect.anchoredPosition = new Vector2(0, 10);
        var saveListContainer = scrollView.GetComponent<ScrollRect>().content;

        // Load Cancel Button
        var loadCancelBtn = CreateButton(loadPanel.transform, "CancelButton", "Cancel", new Vector2(100, 35));
        var loadCancelRect = loadCancelBtn.GetComponent<RectTransform>();
        loadCancelRect.anchorMin = new Vector2(0.5f, 0);
        loadCancelRect.anchorMax = new Vector2(0.5f, 0);
        loadCancelRect.anchoredPosition = new Vector2(0, 30);

        // Load Error Text
        var loadErrorText = CreateLabel(loadPanel.transform, "ErrorText", "", 12);
        loadErrorText.color = Color.red;
        var loadErrorRect = loadErrorText.GetComponent<RectTransform>();
        loadErrorRect.anchorMin = new Vector2(0.5f, 0);
        loadErrorRect.anchorMax = new Vector2(0.5f, 0);
        loadErrorRect.anchoredPosition = new Vector2(0, 60);
        loadErrorRect.sizeDelta = new Vector2(400, 25);

        loadPanel.SetActive(false);

        // === Confirm Dialog ===
        var confirmDialog = CreatePanel(canvasTransform, "ConfirmDialog", new Vector2(300, 150), new Color(0.15f, 0.15f, 0.15f, 0.98f));
        var confirmRect = confirmDialog.GetComponent<RectTransform>();
        confirmRect.anchoredPosition = Vector2.zero;

        // Confirm Text
        var confirmText = CreateLabel(confirmDialog.transform, "ConfirmText", "Are you sure?", 16);
        var confirmTextRect = confirmText.GetComponent<RectTransform>();
        confirmTextRect.anchoredPosition = new Vector2(0, 20);
        confirmTextRect.sizeDelta = new Vector2(260, 60);

        // Yes Button
        var yesBtn = CreateButton(confirmDialog.transform, "YesButton", "Yes", new Vector2(80, 35));
        var yesBtnRect = yesBtn.GetComponent<RectTransform>();
        yesBtnRect.anchoredPosition = new Vector2(-50, -40);

        // No Button
        var noBtn = CreateButton(confirmDialog.transform, "NoButton", "No", new Vector2(80, 35));
        var noBtnRect = noBtn.GetComponent<RectTransform>();
        noBtnRect.anchoredPosition = new Vector2(50, -40);

        confirmDialog.SetActive(false);

        // === Wire SaveLoadUI UI References ===
        // Use reflection for private serialized fields (UI elements only - manager refs handled by Services)
        SetPrivateField(saveLoadUI, "savePanel", savePanel);
        SetPrivateField(saveLoadUI, "saveNameInput", saveNameInput);
        SetPrivateField(saveLoadUI, "descriptionInput", descInput);
        SetPrivateField(saveLoadUI, "saveButton", saveBtn);
        SetPrivateField(saveLoadUI, "saveCancelButton", saveCancelBtn);
        SetPrivateField(saveLoadUI, "saveErrorText", saveErrorText);
        SetPrivateField(saveLoadUI, "loadPanel", loadPanel);
        SetPrivateField(saveLoadUI, "saveListContainer", saveListContainer);
        SetPrivateField(saveLoadUI, "loadCancelButton", loadCancelBtn);
        SetPrivateField(saveLoadUI, "loadErrorText", loadErrorText);
        SetPrivateField(saveLoadUI, "confirmDialog", confirmDialog);
        SetPrivateField(saveLoadUI, "confirmText", confirmText);
        SetPrivateField(saveLoadUI, "confirmYesButton", yesBtn);
        SetPrivateField(saveLoadUI, "confirmNoButton", noBtn);

        // Load SaveListItem prefab
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SaveListItem.prefab");
        if (prefab != null)
        {
            SetPrivateField(saveLoadUI, "saveListItemPrefab", prefab);
        }
        else
        {
            Debug.LogWarning("[Voxelworld] SaveListItem.prefab not found at Assets/Prefabs/SaveListItem.prefab");
        }

        // Ensure SaveLoadUI is fully serialized with all references
        EditorUtility.SetDirty(saveLoadUI);

        MarkSceneDirty();
        Debug.Log("[Voxelworld] Save System setup complete.");
    }

    [MenuItem("Voxelworld/Setup Test Loader", false, 24)]
    public static void SetupTestLoader()
    {
        Debug.Log("[Voxelworld] Setting up Test Loader...");

        // Create TestRoomLoader
        var testLoader = FindOrCreate<TestRoomLoader>("TestRoomLoader");

        // Try to load test JSON files (located in Resources/TestData)
        var testRoomsJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/TestData/TestRoomsUnity.json");
        var testScenesJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/TestData/TestScenesUnity.json");

        if (testRoomsJson != null)
            testLoader.testRoomsJson = testRoomsJson;
        else
            Debug.LogWarning("[Voxelworld] TestRoomsUnity.json not found at Assets/Resources/TestData/TestRoomsUnity.json");

        if (testScenesJson != null)
            testLoader.testScenesJson = testScenesJson;
        else
            Debug.LogWarning("[Voxelworld] TestScenesUnity.json not found at Assets/Resources/TestData/TestScenesUnity.json");

        MarkSceneDirty();
        Debug.Log("[Voxelworld] Test Loader setup complete.");
    }

    [MenuItem("Voxelworld/Validate Setup", false, 40)]
    public static void ValidateSetup()
    {
        Debug.Log("[Voxelworld] Validation Results:");

        bool allValid = true;

        // Core Systems
        allValid &= ValidateComponent<VoxelChunk>("VoxelChunk");
        allValid &= ValidateComponent<RoomGenerator>("RoomGenerator");
        allValid &= ValidateComponent<SceneGenerator>("SceneGenerator");
        allValid &= ValidateComponent<AIGenerator>("AIGenerator");

        // Player Systems
        allValid &= ValidateComponent<OrbitCamera>("OrbitCamera");
        allValid &= ValidateComponent<FirstPersonController>("FirstPersonController");
        allValid &= ValidateComponent<PlayModeManager>("PlayModeManager");

        // Save Systems
        allValid &= ValidateComponent<SaveManager>("SaveManager");
        allValid &= ValidateComponent<SaveLoadUI>("SaveLoadUI");

        // Test Systems
        allValid &= ValidateComponent<TestRoomLoader>("TestRoomLoader");

        // UI References (Inspector-assigned, not handled by Services)
        var aiGen = Object.FindAnyObjectByType<AIGenerator>();
        if (aiGen != null)
        {
            allValid &= ValidateReference(aiGen.promptInputField, "AIGenerator.promptInputField");
            allValid &= ValidateReference(aiGen.generateButton, "AIGenerator.generateButton");
            allValid &= ValidateReference(aiGen.statusText, "AIGenerator.statusText");
        }

        var playMode = Object.FindAnyObjectByType<PlayModeManager>();
        if (playMode != null)
        {
            allValid &= ValidateReference(playMode.promptPanel, "PlayModeManager.promptPanel");
            allValid &= ValidateReference(playMode.crosshair, "PlayModeManager.crosshair");
            allValid &= ValidateReference(playMode.modeIndicator, "PlayModeManager.modeIndicator");
        }

        var fpsController = Object.FindAnyObjectByType<FirstPersonController>();
        if (fpsController != null)
            allValid &= ValidateReference(fpsController.cameraTransform, "FirstPersonController.cameraTransform");

        var orbitCam = Object.FindAnyObjectByType<OrbitCamera>();
        if (orbitCam != null)
            allValid &= ValidateReference(orbitCam.target, "OrbitCamera.target");

        // Note: Manager cross-references are now handled by Services at runtime

        if (allValid)
            Debug.Log("[Voxelworld] All validations passed!");
        else
            Debug.LogWarning("[Voxelworld] Some validations failed. Check warnings above.");
    }

    [MenuItem("Voxelworld/Organize Hierarchy", false, 41)]
    public static void OrganizeHierarchy()
    {
        Debug.Log("[Voxelworld] Organizing hierarchy...");

        // Create parent groups
        var worldGroup = GetOrCreateGroup("--- World ---");
        var playerGroup = GetOrCreateGroup("--- Player ---");
        var managersGroup = GetOrCreateGroup("--- Managers ---");

        // Move World objects
        MoveToParent<VoxelChunk>(worldGroup);
        var orbitTarget = GameObject.Find("OrbitTarget");
        if (orbitTarget != null) orbitTarget.transform.SetParent(worldGroup);

        // Move Player objects
        MoveToParent<OrbitCamera>(playerGroup);
        MoveToParent<FirstPersonController>(playerGroup);

        // Move Manager objects
        MoveToParent<RoomGenerator>(managersGroup);
        MoveToParent<SceneGenerator>(managersGroup);
        MoveToParent<AIGenerator>(managersGroup);
        MoveToParent<PlayModeManager>(managersGroup);
        MoveToParent<SaveManager>(managersGroup);
        MoveToParent<SaveLoadUI>(managersGroup);
        MoveToParent<TestRoomLoader>(managersGroup);

        MarkSceneDirty();
        Debug.Log("[Voxelworld] Hierarchy organized.");
    }

    #endregion

    #region Utility Methods

    /// <summary>
    /// Find existing component or create new GameObject with component
    /// </summary>
    static T FindOrCreate<T>(string name) where T : Component
    {
        var existing = Object.FindAnyObjectByType<T>();
        if (existing != null)
        {
            Debug.Log($"  Found existing {typeof(T).Name}");
            return existing;
        }

        var go = new GameObject(name);
        var component = go.AddComponent<T>();
        Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        Debug.Log($"  Created {name} with {typeof(T).Name}");
        return component;
    }

    /// <summary>
    /// Find or create child transform
    /// </summary>
    static Transform FindOrCreateChild(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null) return existing;

        var child = new GameObject(name);
        child.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(child, $"Create {name}");
        return child.transform;
    }

    /// <summary>
    /// Get or create main UI canvas
    /// </summary>
    static Canvas GetOrCreateMainCanvas()
    {
        var existingCanvas = Object.FindAnyObjectByType<Canvas>();
        if (existingCanvas != null) return existingCanvas;

        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Canvas");
        return canvas;
    }

    /// <summary>
    /// Create UI panel with background
    /// </summary>
    static GameObject CreatePanel(Transform parent, string name, Vector2 size, Color bgColor)
    {
        var panel = new GameObject(name);
        panel.transform.SetParent(parent, false);

        var image = panel.AddComponent<Image>();
        image.color = bgColor;

        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        Undo.RegisterCreatedObjectUndo(panel, $"Create {name}");
        return panel;
    }

    /// <summary>
    /// Create UI button
    /// </summary>
    static Button CreateButton(Transform parent, string name, string label, Vector2 size)
    {
        var buttonGO = new GameObject(name);
        buttonGO.transform.SetParent(parent, false);

        var image = buttonGO.AddComponent<Image>();
        image.color = new Color(0.3f, 0.3f, 0.3f, 1);

        var button = buttonGO.AddComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(0.4f, 0.4f, 0.4f, 1);
        colors.pressedColor = new Color(0.2f, 0.2f, 0.2f, 1);
        button.colors = colors;

        var rect = buttonGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        // Button label
        var textGO = new GameObject("Text");
        textGO.transform.SetParent(buttonGO.transform, false);
        var text = textGO.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 14;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;

        var textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Undo.RegisterCreatedObjectUndo(buttonGO, $"Create {name}");
        return button;
    }

    /// <summary>
    /// Create TMP input field
    /// </summary>
    static TMP_InputField CreateInputField(Transform parent, string name, string placeholder, Vector2 size)
    {
        var inputGO = new GameObject(name);
        inputGO.transform.SetParent(parent, false);

        var image = inputGO.AddComponent<Image>();
        image.color = new Color(0.2f, 0.2f, 0.2f, 1);

        var rect = inputGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        // Text Area
        var textAreaGO = new GameObject("Text Area");
        textAreaGO.transform.SetParent(inputGO.transform, false);
        var textAreaRect = textAreaGO.AddComponent<RectTransform>();
        textAreaRect.anchorMin = Vector2.zero;
        textAreaRect.anchorMax = Vector2.one;
        textAreaRect.offsetMin = new Vector2(10, 5);
        textAreaRect.offsetMax = new Vector2(-10, -5);
        textAreaGO.AddComponent<RectMask2D>();

        // Placeholder
        var placeholderGO = new GameObject("Placeholder");
        placeholderGO.transform.SetParent(textAreaGO.transform, false);
        var placeholderText = placeholderGO.AddComponent<TextMeshProUGUI>();
        placeholderText.text = placeholder;
        placeholderText.fontSize = 14;
        placeholderText.fontStyle = FontStyles.Italic;
        placeholderText.color = new Color(0.5f, 0.5f, 0.5f, 1);
        placeholderText.alignment = TextAlignmentOptions.Left;
        var placeholderRect = placeholderGO.GetComponent<RectTransform>();
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.sizeDelta = Vector2.zero;
        placeholderRect.offsetMin = Vector2.zero;
        placeholderRect.offsetMax = Vector2.zero;

        // Text
        var textGO = new GameObject("Text");
        textGO.transform.SetParent(textAreaGO.transform, false);
        var inputText = textGO.AddComponent<TextMeshProUGUI>();
        inputText.fontSize = 14;
        inputText.color = Color.white;
        inputText.alignment = TextAlignmentOptions.Left;
        var textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        // InputField component
        var inputField = inputGO.AddComponent<TMP_InputField>();
        inputField.textViewport = textAreaRect;
        inputField.textComponent = inputText;
        inputField.placeholder = placeholderText;
        inputField.fontAsset = inputText.font;

        Undo.RegisterCreatedObjectUndo(inputGO, $"Create {name}");
        return inputField;
    }

    /// <summary>
    /// Create TMP label
    /// </summary>
    static TextMeshProUGUI CreateLabel(Transform parent, string name, string text, int fontSize)
    {
        var labelGO = new GameObject(name);
        labelGO.transform.SetParent(parent, false);

        var tmp = labelGO.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        var rect = labelGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(200, 30);

        Undo.RegisterCreatedObjectUndo(labelGO, $"Create {name}");
        return tmp;
    }

    /// <summary>
    /// Create scroll view
    /// </summary>
    static GameObject CreateScrollView(Transform parent, string name, Vector2 size)
    {
        var scrollGO = new GameObject(name);
        scrollGO.transform.SetParent(parent, false);

        var scrollImage = scrollGO.AddComponent<Image>();
        scrollImage.color = new Color(0.15f, 0.15f, 0.15f, 1);

        var scrollRect = scrollGO.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 20f;

        var rect = scrollGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        // Viewport
        var viewportGO = new GameObject("Viewport");
        viewportGO.transform.SetParent(scrollGO.transform, false);
        viewportGO.AddComponent<Image>().color = Color.white;
        viewportGO.AddComponent<Mask>().showMaskGraphic = false;
        var viewportRect = viewportGO.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.sizeDelta = Vector2.zero;
        viewportRect.offsetMin = new Vector2(5, 5);
        viewportRect.offsetMax = new Vector2(-5, -5);

        // Content
        var contentGO = new GameObject("Content");
        contentGO.transform.SetParent(viewportGO.transform, false);
        var contentRect = contentGO.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.sizeDelta = new Vector2(0, 0);

        var layoutGroup = contentGO.AddComponent<VerticalLayoutGroup>();
        layoutGroup.childAlignment = TextAnchor.UpperCenter;
        layoutGroup.spacing = 5;
        layoutGroup.padding = new RectOffset(5, 5, 5, 5);
        layoutGroup.childControlWidth = true;
        layoutGroup.childControlHeight = true;
        layoutGroup.childForceExpandWidth = true;
        layoutGroup.childForceExpandHeight = false;

        var sizeFitter = contentGO.AddComponent<ContentSizeFitter>();
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;

        Undo.RegisterCreatedObjectUndo(scrollGO, $"Create {name}");
        return scrollGO;
    }

    /// <summary>
    /// Set private serialized field via reflection
    /// </summary>
    static void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            field.SetValue(target, value);
            EditorUtility.SetDirty(target as Object);
        }
        else
        {
            Debug.LogWarning($"[Voxelworld] Could not find field {fieldName} on {target.GetType().Name}");
        }
    }

    /// <summary>
    /// Validate component exists
    /// </summary>
    static bool ValidateComponent<T>(string name) where T : Component
    {
        var component = Object.FindAnyObjectByType<T>();
        if (component != null)
        {
            Debug.Log($"  [OK] {name} found");
            return true;
        }
        Debug.LogWarning($"  [MISSING] {name} not found");
        return false;
    }

    /// <summary>
    /// Validate reference is assigned
    /// </summary>
    static bool ValidateReference(Object reference, string name)
    {
        if (reference != null)
        {
            Debug.Log($"  [OK] {name} assigned");
            return true;
        }
        Debug.LogWarning($"  [MISSING] {name} not assigned");
        return false;
    }

    /// <summary>
    /// Mark scene dirty for save prompt
    /// </summary>
    static void MarkSceneDirty()
    {
        if (!Application.isPlaying)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        }
    }

    /// <summary>
    /// Get or create a hierarchy group (empty parent GameObject)
    /// </summary>
    static Transform GetOrCreateGroup(string name)
    {
        var existing = GameObject.Find(name);
        if (existing != null) return existing.transform;

        var group = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(group, $"Create {name}");
        return group.transform;
    }

    /// <summary>
    /// Move component's GameObject to parent transform
    /// </summary>
    static void MoveToParent<T>(Transform parent) where T : Component
    {
        var component = Object.FindAnyObjectByType<T>();
        if (component != null && component.transform.parent == null)
        {
            component.transform.SetParent(parent);
        }
    }

    #endregion
}
