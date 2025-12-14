using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class FixSaveListItem : Editor
{
    [MenuItem("Voxelworld/Fix Save List Item Prefab")]
    public static void Fix()
    {
        string path = "Assets/Prefabs/SaveListItem.prefab";
        GameObject contents = PrefabUtility.LoadPrefabContents(path);

        if (contents == null)
        {
            Debug.LogError($"Could not load prefab at {path}");
            return;
        }

        try
        {
            // 1. Root Layout
            var rootLayout = contents.GetComponent<LayoutElement>();
            if (rootLayout == null) rootLayout = contents.AddComponent<LayoutElement>();
            rootLayout.flexibleHeight = 0;
            rootLayout.minHeight = 60;
            rootLayout.preferredHeight = 60;

            // 2. InfoGroup Fixes
            var infoGroup = contents.transform.Find("InfoGroup");
            if (infoGroup != null)
            {
                // Fix Group Layout
                var vlg = infoGroup.GetComponent<VerticalLayoutGroup>();
                if (vlg == null) vlg = infoGroup.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandHeight = true; // Allow children to expand to fill height
                vlg.spacing = 0;
                
                // Fix Children (NameText, DateText)
                var nameText = infoGroup.Find("NameText");
                var dateText = infoGroup.Find("DateText");

                if (nameText != null)
                {
                    var le = nameText.GetComponent<LayoutElement>();
                    if (le == null) le = nameText.gameObject.AddComponent<LayoutElement>();
                    le.flexibleHeight = 1; // Take 50%
                    le.minHeight = 0;
                    le.preferredHeight = -1;
                    
                    // Fix alignment
                    var tmp = nameText.GetComponent<TextMeshProUGUI>();
                    if (tmp != null) tmp.alignment = TextAlignmentOptions.BottomLeft;
                }

                if (dateText != null)
                {
                    var le = dateText.GetComponent<LayoutElement>();
                    if (le == null) le = dateText.gameObject.AddComponent<LayoutElement>();
                    le.flexibleHeight = 1; // Take 50%
                    le.minHeight = 0;
                    le.preferredHeight = -1;
                    
                    // Fix alignment
                    var tmp = dateText.GetComponent<TextMeshProUGUI>();
                    if (tmp != null) tmp.alignment = TextAlignmentOptions.TopLeft;
                }
            }

            // 3. Button Layout
            Transform loadButton = contents.transform.Find("LoadButton");
            Transform deleteButton = contents.transform.Find("DeleteButton");
            Transform buttonGroupTransform = contents.transform.Find("ButtonGroup");

            // Handle moving if not already moved
            if (buttonGroupTransform == null)
            {
                var bgGO = new GameObject("ButtonGroup");
                buttonGroupTransform = bgGO.transform;
                buttonGroupTransform.SetParent(contents.transform, false);
                
                if (loadButton != null) loadButton.SetParent(buttonGroupTransform);
                if (deleteButton != null) deleteButton.SetParent(buttonGroupTransform);
            }
            else
            {
                // Re-find children inside group if they are already moved
                if (loadButton == null) loadButton = buttonGroupTransform.Find("LoadButton");
                if (deleteButton == null) deleteButton = buttonGroupTransform.Find("DeleteButton");
            }

            // Setup ButtonGroup Layout
            var buttonVLG = buttonGroupTransform.GetComponent<VerticalLayoutGroup>();
            if (buttonVLG == null) buttonVLG = buttonGroupTransform.gameObject.AddComponent<VerticalLayoutGroup>();
            buttonVLG.childControlWidth = true;
            buttonVLG.childControlHeight = true;
            buttonVLG.childForceExpandHeight = true; // Force children to fill height
            buttonVLG.spacing = 2;
            buttonVLG.padding = new RectOffset(0, 5, 2, 2);

            var buttonGroupLE = buttonGroupTransform.GetComponent<LayoutElement>();
            if (buttonGroupLE == null) buttonGroupLE = buttonGroupTransform.gameObject.AddComponent<LayoutElement>();
            buttonGroupLE.minWidth = 70;
            buttonGroupLE.preferredWidth = 80;
            buttonGroupLE.flexibleHeight = 0; // Match parent height (controlled by parent H-Group)

            // Setup Button Elements
            if (loadButton != null)
            {
                var le = loadButton.GetComponent<LayoutElement>();
                if (le == null) le = loadButton.gameObject.AddComponent<LayoutElement>();
                le.flexibleHeight = 1; // Fill available space
                le.minHeight = 0;
                le.preferredHeight = -1;
            }

            if (deleteButton != null)
            {
                var le = deleteButton.GetComponent<LayoutElement>();
                if (le == null) le = deleteButton.gameObject.AddComponent<LayoutElement>();
                le.flexibleHeight = 1; // Fill available space
                le.minHeight = 0;
                le.preferredHeight = -1;
            }

            // Save
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            Debug.Log("Refined SaveListItem prefab layout!");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }
}
