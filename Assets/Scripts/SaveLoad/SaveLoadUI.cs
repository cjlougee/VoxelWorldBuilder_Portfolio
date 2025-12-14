using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// UI controller for save/load dialogs.
/// Handles Ctrl+S/Ctrl+O hotkeys and manages save/load/confirm panels.
/// </summary>
public class SaveLoadUI : MonoBehaviour
{
    // Static instance for easy access from other scripts
    public static SaveLoadUI Instance { get; private set; }

    [Header("References")]
    private SaveManager saveManager;

    [Header("Save Panel")]
    [SerializeField] private GameObject savePanel;
    [SerializeField] private TMP_InputField saveNameInput;
    [SerializeField] private TMP_InputField descriptionInput;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button saveCancelButton;
    [SerializeField] private TextMeshProUGUI saveErrorText;

    [Header("Load Panel")]
    [SerializeField] private GameObject loadPanel;
    [SerializeField] private Transform saveListContainer;
    [SerializeField] private GameObject saveListItemPrefab;
    [SerializeField] private Button loadCancelButton;
    [SerializeField] private TextMeshProUGUI loadErrorText;

    [Header("Confirm Dialog")]
    [SerializeField] private GameObject confirmDialog;
    [SerializeField] private TextMeshProUGUI confirmText;
    [SerializeField] private Button confirmYesButton;
    [SerializeField] private Button confirmNoButton;

    // Cursor management
    private PlayModeManager playModeManager;
    private FirstPersonController firstPersonController;

    // State
    private string pendingOverwriteName;
    private string pendingDeleteName;
    private System.Action pendingConfirmAction;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // Get services
        saveManager = Services.Get<SaveManager>();
        playModeManager = Services.Get<PlayModeManager>();
        firstPersonController = Services.Get<FirstPersonController>();

        // Wire up button listeners
        if (saveButton != null)
            saveButton.onClick.AddListener(OnSaveClicked);

        if (saveCancelButton != null)
            saveCancelButton.onClick.AddListener(HideAllPanels);

        if (loadCancelButton != null)
            loadCancelButton.onClick.AddListener(HideAllPanels);

        if (confirmYesButton != null)
            confirmYesButton.onClick.AddListener(OnConfirmYes);

        if (confirmNoButton != null)
            confirmNoButton.onClick.AddListener(OnConfirmNo);

        // Subscribe to SaveManager events
        if (saveManager != null)
        {
            saveManager.OnSaveComplete += OnSaveComplete;
            saveManager.OnLoadComplete += OnLoadComplete;
            saveManager.OnError += OnError;
        }

        // Hide all panels initially
        HideAllPanels();
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        if (saveManager != null)
        {
            saveManager.OnSaveComplete -= OnSaveComplete;
            saveManager.OnLoadComplete -= OnLoadComplete;
            saveManager.OnError -= OnError;
        }
    }

    void Update()
    {
        HandleHotkeys();
    }

    #region Hotkeys

    private void HandleHotkeys()
    {
        // Don't process hotkeys if typing in an input field
        if (InputFocusHelper.IsInputFieldFocused()) return;

        // Don't process if any panel is open
        if (IsAnyPanelOpen()) return;

        // F5 = Save, F9 = Load (avoids conflict with Unity's Ctrl+S/Ctrl+O)
        if (Input.GetKeyDown(KeyCode.F5))
        {
            ShowSavePanel();
        }
        else if (Input.GetKeyDown(KeyCode.F9))
        {
            ShowLoadPanel();
        }
    }

    public bool IsAnyPanelOpen()
    {
        return (savePanel != null && savePanel.activeSelf) ||
               (loadPanel != null && loadPanel.activeSelf) ||
               (confirmDialog != null && confirmDialog.activeSelf);
    }

    #endregion

    #region Save Panel

    public void ShowSavePanel()
    {
        HideAllPanels();
        UnlockCursor();

        if (savePanel != null)
        {
            savePanel.SetActive(true);

            if (saveNameInput != null)
            {
                saveNameInput.text = "";
                saveNameInput.Select();
            }

            if (descriptionInput != null)
                descriptionInput.text = "";

            if (saveErrorText != null)
                saveErrorText.text = "";
        }
    }

    private void OnSaveClicked()
    {
        if (saveNameInput == null) return;

        string name = saveNameInput.text.Trim();

        if (string.IsNullOrEmpty(name))
        {
            if (saveErrorText != null)
                saveErrorText.text = "Please enter a name";
            return;
        }

        if (saveManager != null && saveManager.SaveExists(name))
        {
            // Show overwrite confirmation
            pendingOverwriteName = name;
            pendingConfirmAction = DoSave;
            ShowConfirmDialog($"'{name}' already exists. Overwrite?");
        }
        else
        {
            DoSave();
        }
    }

    private void DoSave()
    {
        if (saveManager == null || saveNameInput == null) return;

        string name = pendingOverwriteName ?? saveNameInput.text.Trim();
        string description = descriptionInput != null ? descriptionInput.text : "";

        saveManager.Save(name, description);
        pendingOverwriteName = null;
    }

    #endregion

    #region Load Panel

    public void ShowLoadPanel()
    {
        HideAllPanels();
        UnlockCursor();

        if (loadPanel != null)
        {
            loadPanel.SetActive(true);

            if (loadErrorText != null)
                loadErrorText.text = "";

            RefreshSaveList();
        }
    }

    private void RefreshSaveList()
    {
        if (saveListContainer == null || saveManager == null) return;

        // Clear existing items
        foreach (Transform child in saveListContainer)
        {
            Destroy(child.gameObject);
        }

        // Get save files
        List<SaveFileInfo> saves = saveManager.GetSaveFiles();

        if (saves.Count == 0)
        {
            if (loadErrorText != null)
                loadErrorText.text = "No saved worlds found";
            return;
        }

        // Create list items
        foreach (SaveFileInfo save in saves)
        {
            CreateSaveListItem(save);
        }

        // Force container layout rebuild after all items added
        LayoutRebuilder.ForceRebuildLayoutImmediate(saveListContainer.GetComponent<RectTransform>());
    }

    private void CreateSaveListItem(SaveFileInfo save)
    {
        if (saveListItemPrefab == null || saveListContainer == null) return;

        GameObject item = Instantiate(saveListItemPrefab, saveListContainer);

        // Find UI elements using recursive search (safer than hardcoded paths)
        TextMeshProUGUI nameText = FindComponentByName<TextMeshProUGUI>(item.transform, "NameText");
        TextMeshProUGUI dateText = FindComponentByName<TextMeshProUGUI>(item.transform, "DateText");
        TextMeshProUGUI modeText = FindComponentByName<TextMeshProUGUI>(item.transform, "ModeText");
        
        Button loadButton = FindComponentByName<Button>(item.transform, "LoadButton");
        Button deleteButton = FindComponentByName<Button>(item.transform, "DeleteButton");

        // Set text
        if (nameText != null)
            nameText.text = save.saveName;

        if (dateText != null)
            dateText.text = FormatTimestamp(save.timestamp);

        if (modeText != null)
            modeText.text = save.mode.ToString();

        // Wire up buttons with captured save name
        string saveName = save.fileName;

        if (loadButton != null)
        {
            loadButton.onClick.RemoveAllListeners(); // Clean slate
            loadButton.onClick.AddListener(() => OnLoadItemClicked(saveName));
        }

        if (deleteButton != null)
        {
            deleteButton.onClick.RemoveAllListeners();
            deleteButton.onClick.AddListener(() => OnDeleteItemClicked(saveName));
        }

        // Force layout rebuild to ensure proper sizing
        LayoutRebuilder.ForceRebuildLayoutImmediate(item.GetComponent<RectTransform>());
    }

    private T FindComponentByName<T>(Transform root, string name) where T : Component
    {
        T[] components = root.GetComponentsInChildren<T>(true);
        foreach (T c in components)
        {
            if (c.name == name) return c;
        }
        return null;
    }

    private string FormatTimestamp(string isoTimestamp)
    {
        if (System.DateTime.TryParse(isoTimestamp, out System.DateTime dt))
        {
            return dt.ToString("MMM d, yyyy h:mm tt");
        }
        return isoTimestamp;
    }

    private void OnLoadItemClicked(string saveName)
    {
        if (saveManager != null)
        {
            saveManager.Load(saveName);
        }
    }

    private void OnDeleteItemClicked(string saveName)
    {
        pendingDeleteName = saveName;
        pendingConfirmAction = DoDelete;
        ShowConfirmDialog($"Delete '{saveName}'?");
    }

    private void DoDelete()
    {
        if (saveManager != null && pendingDeleteName != null)
        {
            saveManager.DeleteSave(pendingDeleteName);
            pendingDeleteName = null;
            RefreshSaveList();
        }

        if (confirmDialog != null)
            confirmDialog.SetActive(false);
    }

    #endregion

    #region Confirm Dialog

    private void ShowConfirmDialog(string message)
    {
        if (confirmDialog == null) return;

        UnlockCursor();
        confirmDialog.SetActive(true);

        if (confirmText != null)
            confirmText.text = message;
    }

    private void OnConfirmYes()
    {
        if (confirmDialog != null)
            confirmDialog.SetActive(false);

        pendingConfirmAction?.Invoke();
        pendingConfirmAction = null;
    }

    private void OnConfirmNo()
    {
        if (confirmDialog != null)
            confirmDialog.SetActive(false);

        pendingOverwriteName = null;
        pendingDeleteName = null;
        pendingConfirmAction = null;
    }

    #endregion

    #region Event Handlers

    private void OnSaveComplete(string saveName)
    {
        HideAllPanels();
        Debug.Log($"Save complete: {saveName}");
    }

    private void OnLoadComplete(string saveName)
    {
        HideAllPanels();
        Debug.Log($"Load complete: {saveName}");
    }

    private void OnError(string message)
    {
        if (savePanel != null && savePanel.activeSelf && saveErrorText != null)
        {
            saveErrorText.text = message;
        }
        else if (loadPanel != null && loadPanel.activeSelf && loadErrorText != null)
        {
            loadErrorText.text = message;
        }
        else
        {
            Debug.LogError($"SaveLoadUI Error: {message}");
        }
    }

    #endregion

    #region Helpers

    public void HideAllPanels()
    {
        if (savePanel != null)
            savePanel.SetActive(false);

        if (loadPanel != null)
            loadPanel.SetActive(false);

        if (confirmDialog != null)
            confirmDialog.SetActive(false);

        pendingOverwriteName = null;
        pendingDeleteName = null;
        pendingConfirmAction = null;

        // Clear focus
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);

        RestoreCursorState();
    }

    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Disable player input
        if (firstPersonController != null)
            firstPersonController.enabled = false;
    }

    private void RestoreCursorState()
    {
        // Re-lock cursor only if in Play mode
        if (playModeManager != null && playModeManager.currentMode == PlayModeManager.CameraMode.Play)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            // Re-enable player input
            if (firstPersonController != null)
                firstPersonController.enabled = true;
        }
    }

    #endregion
}
