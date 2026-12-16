using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering.PostProcessing;
using System;
using System.Reflection;

public class PostProcessingSelector : EditorWindow
{
    private PostProcessVolume volumeComponent;
    private PostProcessProfile selectedProfile;
    private PostProcessProfile originalProfile;

    private bool isPickingProfile = false;
    private bool hasPreviewedProfile = false;

    [MenuItem("GSP/Post Processing Selector", false, 2)]
    public static void ShowWindow()
    {
        GetWindow<PostProcessingSelector>("PP Profile Selector");
    }

    private void OnEnable()
    {
        isPickingProfile = false;
        hasPreviewedProfile = false;

        volumeComponent = FindObjectOfType<PostProcessVolume>();

        if (volumeComponent != null)
        {
            originalProfile = volumeComponent.sharedProfile;
            selectedProfile = volumeComponent.sharedProfile;
        }
    }

    private void EnsureVolumeInitialized()
    {
        if (volumeComponent == null)
        {
            volumeComponent = FindObjectOfType<PostProcessVolume>();
        }

        if (volumeComponent != null && (originalProfile == null || selectedProfile == null))
        {
            originalProfile = volumeComponent.sharedProfile;
            selectedProfile = volumeComponent.sharedProfile;
            Repaint();
        }
    }

    void OnGUI()
    {
        EnsureVolumeInitialized();

        GUILayout.Label("Select Post-Processing Volume & Profile", EditorStyles.boldLabel);

        if (volumeComponent == null)
        {
            EditorGUILayout.HelpBox("No Post Processing Volume in Scene. Please add one.", MessageType.Warning);
            return;
        }

        // Display info
        EditorGUILayout.LabelField("Active Volume:", volumeComponent.gameObject.name);

        EditorGUILayout.Space();

        // --- Profile Picker ---
        GUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Selected Profile:", selectedProfile ? selectedProfile.name : "None", GUILayout.MaxWidth(300));

        if (GUILayout.Button("Choose Profile", GUILayout.Width(100)))
        {
            int controlID = GUIUtility.GetControlID(FocusType.Passive);
            EditorGUIUtility.ShowObjectPicker<PostProcessProfile>(selectedProfile, false, "", controlID);
            isPickingProfile = true;
            hasPreviewedProfile = false;
        }
        GUILayout.EndHorizontal();

        // Handle live preview
        if (isPickingProfile)
        {
            if (Event.current.commandName == "ObjectSelectorUpdated")
            {
                var previewProfile = EditorGUIUtility.GetObjectPickerObject() as PostProcessProfile;
                if (previewProfile != null && volumeComponent != null)
                {
                    volumeComponent.sharedProfile = previewProfile;
                    hasPreviewedProfile = true;
                    SceneView.RepaintAll();
                }
            }

            if (Event.current.commandName == "ObjectSelectorClosed")
            {
                var picked = EditorGUIUtility.GetObjectPickerObject() as PostProcessProfile;
                if (picked != null)
                {
                    selectedProfile = picked;
                }
                else
                {
                    selectedProfile = originalProfile;
                    if (volumeComponent != null)
                        volumeComponent.sharedProfile = originalProfile;
                }

                isPickingProfile = false;
                Repaint();
            }
        }

        EditorGUILayout.Space();

        // --- Apply Button ---
        EditorGUI.BeginDisabledGroup(selectedProfile == null);
        if (GUILayout.Button("Apply Profile"))
        {
            if (volumeComponent == null)
            {
                EditorUtility.DisplayDialog("No Volume", "No PostProcessVolume found to apply to.", "OK");
            }
            else
            {
                Undo.RecordObject(volumeComponent, "Change Post-Processing Profile");
                volumeComponent.sharedProfile = selectedProfile;
                EditorUtility.SetDirty(volumeComponent);
                EditorSceneManager.MarkSceneDirty(volumeComponent.gameObject.scene);

                originalProfile = selectedProfile;
                hasPreviewedProfile = false;

                ShowProfileAppliedPopup();
                Repaint();
            }
        }
        EditorGUI.EndDisabledGroup();

        EditorGUILayout.Space();

        if (GUILayout.Button("Edit Current Volume in Inspector"))
        {
            Selection.activeGameObject = volumeComponent.gameObject;
            FocusInspectorWindow();
        }

        GUILayout.Space(80);

        // --- Close button ---
        if (GUILayout.Button("Close", GUILayout.Height(20)))
        {
            if (ConfirmUnappliedProfile())
                Close();
        }
    }

    private bool ConfirmUnappliedProfile()
    {
        if (hasPreviewedProfile && selectedProfile != originalProfile)
        {
            bool apply = EditorUtility.DisplayDialog(
                "Unapplied Profile",
                "You are exiting the tool having previewed and chosen a profile but have not applied it to the scene.\n\n" +
                "Would you like to apply the new profile before exiting?",
                "Apply New Profile",   // true
                "Cancel and Exit"      // false
            );

            if (apply) // Apply New Profile
            {
                if (volumeComponent != null)
                {
                    Undo.RecordObject(volumeComponent, "Apply Profile on Exit");
                    volumeComponent.sharedProfile = selectedProfile;
                    EditorUtility.SetDirty(volumeComponent);
                    EditorSceneManager.MarkSceneDirty(volumeComponent.gameObject.scene);
                    originalProfile = selectedProfile;
                    hasPreviewedProfile = false;

                    ShowProfileAppliedPopup();
                }
                return true; // close window
            }
            else // Cancel and Exit
            {
                if (volumeComponent != null)
                {
                    volumeComponent.sharedProfile = originalProfile;
                    EditorUtility.SetDirty(volumeComponent);
                    SceneView.RepaintAll();
                }
                hasPreviewedProfile = false;
                return true; // close window
            }
        }

        return true; // nothing to confirm, safe to close
    }


    private void ShowProfileAppliedPopup()
    {
        PostProcessingPopupWindow.ShowWindow();
    }

    public static void FocusInspectorWindow()
    {
        Type inspectorType = typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow");
        EditorWindow inspectorWindow = EditorWindow.GetWindow(inspectorType);
        inspectorWindow.Focus();
    }

    private void OnDestroy()
    {
        // Called when window is closed via X
        if (!ConfirmUnappliedProfile())
        {
            // reopen the window if Cancel was pressed
            ShowWindow();
        }
    }
}

public class PostProcessingPopupWindow : EditorWindow
{
    public static void ShowWindow()
    {
        var window = CreateInstance<PostProcessingPopupWindow>();
        window.titleContent = new GUIContent("Profile Applied");
        window.position = new Rect(Screen.width / 2, Screen.height / 2, 420, 130);
        window.ShowUtility();
    }

    void OnGUI()
    {
        GUILayout.Space(10);
        EditorGUILayout.LabelField("Post Processing Profile applied.", EditorStyles.boldLabel);

        EditorGUILayout.LabelField(
            "Changes to post processing will affect the appearance of your skybox.\n" +
            "Please check your lighting material settings.",
            EditorStyles.wordWrappedLabel
        );

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Adjust Skybox Material", GUILayout.Height(25)))
        {
            if (RenderSettings.skybox != null)
            {
                Selection.activeObject = RenderSettings.skybox;
                PostProcessingSelector.FocusInspectorWindow();
                Close();
            }
            else
            {
                EditorUtility.DisplayDialog("No Skybox Found",
                    "There is no Skybox material assigned in Lighting Settings.",
                    "OK");
            }
        }

        GUILayout.Space(5);
        if (GUILayout.Button("Close", GUILayout.Height(20)))
        {
            Close();
        }
    }
}
