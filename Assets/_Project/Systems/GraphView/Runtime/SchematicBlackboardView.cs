#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class SchematicBlackboardView : Blackboard
{
    Schematic tree;
    BlackboardSection section;

    public SchematicBlackboardView(GraphView graphView) : base(graphView)
    {
        title = "Blackboard";
        subTitle = "Schematic Variables";

        section = new BlackboardSection { title = "Variables" };
        Add(section);

        addItemRequested = OnAddItemRequested;
        editTextRequested = OnEditTextRequested;

        SetPosition(new Rect(10, 30, 200, 300));
    }

    public void PopulateView(Schematic tree)
    {
        this.tree = tree;
        section.Clear();

        if (tree == null) return;

        foreach (var entry in tree.blackboardEntries)
            section.Add(CreateEntryRow(entry));
    }

    VisualElement CreateEntryRow(BlackboardEntry entry)
    {
        var field = new BlackboardField
        {
            text = entry.name,
            typeText = entry.ResolvedType != null ? entry.ResolvedType.Name : "?",
            userData = entry
        };

        var row = new BlackboardRow(field, new VisualElement());

        row.AddManipulator(new ContextualMenuManipulator(evt =>
        {
            evt.menu.AppendAction("Delete", _ =>
            {
                tree.RemoveBlackboardEntry(entry);
                PopulateView(tree);
            });
        }));

        return row;
    }

    void OnAddItemRequested(Blackboard bb)
    {
        var menu = new GenericMenu();
        foreach (var type in BlackboardTypeRegistry.GetAvailableTypes())
        {
            var capturedType = type;
            menu.AddItem(new GUIContent(capturedType.Name), false, () =>
            {
                tree.AddBlackboardEntry("New " + capturedType.Name, capturedType);
                PopulateView(tree);
            });
        }
        menu.ShowAsContext();
    }

    void OnEditTextRequested(Blackboard bb, VisualElement field, string newText)
    {
        if (field is BlackboardField bbField && bbField.userData is BlackboardEntry entry)
        {
            tree.RenameBlackboardEntry(entry, newText);
            bbField.text = newText;
        }
    }
}
#endif