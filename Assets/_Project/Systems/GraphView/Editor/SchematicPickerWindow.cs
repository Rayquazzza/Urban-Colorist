using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class SchematicPickerWindow : EditorWindow
{
    private List<Schematic> allSchematics = new List<Schematic>();
    private ListView listView;
    private ToolbarSearchField searchField;

    [MenuItem("Window/UI Toolkit/Schematic Picker %#k")] // Ctrl+Shift+K
    public static void OpenWindow()
    {
        var wnd = GetWindow<SchematicPickerWindow>();
        wnd.titleContent = new GUIContent("Schematic Picker");
        wnd.minSize = new Vector2(300, 400);
    }

    public void CreateGUI()
    {
        RefreshSchematicList();

        searchField = new ToolbarSearchField();
        searchField.RegisterValueChangedCallback(evt => FilterList(evt.newValue));
        rootVisualElement.Add(searchField);

        listView = new ListView(allSchematics, 24, MakeItem, BindItem)
        {
            selectionType = SelectionType.Single
        };
        listView.selectionChanged += OnSelectionChanged;
        rootVisualElement.Add(listView);
        listView.style.flexGrow = 1;
    }

    private void RefreshSchematicList()
    {
        var guids = AssetDatabase.FindAssets("t:Schematic");
        allSchematics = guids
            .Select(g => AssetDatabase.LoadAssetAtPath<Schematic>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(s => s != null)
            .OrderBy(s => s.name)
            .ToList();
    }

    private void FilterList(string search)
    {
        var filtered = string.IsNullOrEmpty(search)
            ? allSchematics
            : allSchematics.Where(s => s.name.ToLower().Contains(search.ToLower())).ToList();

        listView.itemsSource = filtered;
        listView.Rebuild();
    }

    private VisualElement MakeItem() => new Label();

    private void BindItem(VisualElement element, int index)
    {
        var label = (Label)element;
        var schematic = (Schematic)listView.itemsSource[index];
        label.text = schematic.name;
    }

    private void OnSelectionChanged(IEnumerable<object> selection)
    {
        var schematic = selection.FirstOrDefault() as Schematic;
        if (schematic == null) return;

        Selection.activeObject = schematic;
        EditorApplication.ExecuteMenuItem("Window/UI Toolkit/SchematicEditor");
    }
}