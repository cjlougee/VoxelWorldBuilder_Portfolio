using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Helper to check if any TMP InputField is currently focused.
/// Prevents hotkeys from firing while user is typing.
/// </summary>
public static class InputFocusHelper
{
    /// <summary>
    /// Returns true if any TMP_InputField is currently focused.
    /// </summary>
    public static bool IsInputFieldFocused()
    {
        var selected = EventSystem.current?.currentSelectedGameObject;
        return selected != null && selected.GetComponent<TMP_InputField>() != null;
    }
}
