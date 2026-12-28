using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class InspectorView : VisualElement
{
    Editor editor;

    public InspectorView() { }

    internal void UpdateSelection(NodeView nodeView)
    {
        Clear();

        if (editor != null)
            Object.DestroyImmediate(editor);

        editor = Editor.CreateEditor(nodeView.node);

        VisualElement inspectorGUI = editor.CreateInspectorGUI();
        if (inspectorGUI != null)
        {
            Add(inspectorGUI);
        }
        else
        {
            IMGUIContainer container = new IMGUIContainer(() =>
            {
                if (editor == null || editor.target == null) return;
                editor.OnInspectorGUI();
            });
            Add(container);
        }
    }
}