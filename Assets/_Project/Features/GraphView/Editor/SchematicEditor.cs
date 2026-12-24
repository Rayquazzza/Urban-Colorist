using System;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using UnityEngine.UIElements;

public class SchematicEditor : EditorWindow
{

    SchematicView schematicView;

    InspectorView inspectorView;

    [SerializeField] private StyleSheet schematicViewStyleSheet;

    [MenuItem("Window/UI Toolkit/SchematicEditor")]
    public static void OpenWindow()
    {
        SchematicEditor wnd = GetWindow<SchematicEditor>();
        wnd.titleContent = new GUIContent("SchematicEditor");
    }
    [OnOpenAsset]
    public static bool OnOpenAsset(int instanceID, int line)
    {

        if (Selection.activeObject is Schematic)
        {
            OpenWindow();
            return true;
        }
        return false;
    }


    public void CreateGUI()
    {
        VisualElement root = rootVisualElement;

        var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/Features/GraphView/Editor/SchematicEditor.uxml");
        visualTree.CloneTree(root);

        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Project/Features/GraphView/Editor/SchematicEditor.uss");
        root.styleSheets.Add(styleSheet);

        schematicView = root.Q<SchematicView>();
        inspectorView = root.Q<InspectorView>();

        schematicView.OnNodeSelected = OnNodeSelected;


        OnSelectionChange();

    }

    private void OnEnable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
    }

    private void OnPlayModeStateChanged(PlayModeStateChange change)
    {
        switch (change)
        {
            case PlayModeStateChange.EnteredEditMode:
                OnSelectionChange();
                break;
            case PlayModeStateChange.ExitingEditMode:
                break;
            case PlayModeStateChange.EnteredPlayMode:
                OnSelectionChange();    
                break;
            case PlayModeStateChange.ExitingPlayMode:
                break;
        }
    }

    private void OnSelectionChange()
    {
        Schematic tree = Selection.activeObject as Schematic;

        if (!tree)
        {
            if (Selection.activeGameObject)
            {
                SchematicRunner runner = Selection.activeGameObject.GetComponent<SchematicRunner>();
                if (runner)
                {
                    tree = runner.tree;
                }
            }
        }

        if (Application.isPlaying)
        {
            if (tree)
            {
                schematicView.PopulateView(tree);
                //inspectorView.UpdateSelection(tree);
            }
        }
        else
        {
            if (tree && AssetDatabase.CanOpenAssetInEditor(tree.GetEntityId()))
            {
                schematicView.PopulateView(tree);
                //inspectorView.UpdateSelection(tree);
            }
        }


    }

    private void OnNodeSelected(NodeView node)
    {
        inspectorView.UpdateSelection(node);
    }

    private void OnInspectorUpdate()
    {
        schematicView?.UpdateNodeStates();
    }
}