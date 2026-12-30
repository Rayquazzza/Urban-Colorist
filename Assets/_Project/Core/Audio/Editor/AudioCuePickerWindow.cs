using System.Collections.Generic;
using System.IO;
using System.Linq;
using Core.Audio;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class AudioCuePickerWindow : EditorWindow
{
    // Dossiers à afficher en premier, dans cet ordre précis — le reste suit après, groupé par dossier
    private static readonly string[] PriorityFolders = { "Assets/_Project/Core/Audio" };

    private sealed class CueEntry
    {
        public string Path;
        public string Name;
        public bool Persistent;
        public bool HasEvent;
    }

    private List<CueEntry> allCues = new List<CueEntry>();
    private ListView listView;
    private ToolbarSearchField searchField;

    // % = Ctrl (Cmd sur macOS), & = Alt, a = A
    [MenuItem("Window/Audio Cue Picker %&a")]
    public static void OpenWindow()
    {
        var wnd = GetWindow<AudioCuePickerWindow>();
        wnd.titleContent = new GUIContent("Audio Cue Picker");
        wnd.minSize = new Vector2(340, 400);
    }

    public void CreateGUI()
    {
        RefreshCueList();

        searchField = new ToolbarSearchField();
        searchField.RegisterValueChangedCallback(evt => FilterList(evt.newValue));
        rootVisualElement.Add(searchField);

        listView = new ListView(BuildDisplayItems(allCues), 24, MakeItem, BindItem)
        {
            selectionType = SelectionType.Single
        };
        listView.selectionChanged += OnSelectionChanged;
        rootVisualElement.Add(listView);
        listView.style.flexGrow = 1;
    }

    private void RefreshCueList()
    {
        var guids = AssetDatabase.FindAssets("t:AudioCue");
        allCues = guids
            .Select(AssetDatabase.GUIDToAssetPath)
            .Distinct()
            .Select(path =>
            {
                var cue = AssetDatabase.LoadAssetAtPath<AudioCue>(path);
                return new CueEntry
                {
                    Path = path,
                    Name = Path.GetFileNameWithoutExtension(path),
                    Persistent = cue != null && cue.Persistent,
                    HasEvent = cue != null && !cue.Event.IsNull
                };
            })
            .ToList();
    }

    // Regroupe et trie : dossiers prioritaires d'abord (dans l'ordre donné), puis le reste par dossier
    private List<object> BuildDisplayItems(List<CueEntry> entries)
    {
        var items = new List<object>();

        foreach (var folder in PriorityFolders)
        {
            var inFolder = entries
                .Where(e => e.Path.StartsWith(folder))
                .OrderBy(e => e.Path)
                .ToList();
            if (inFolder.Count == 0) continue;

            items.Add($"— {folder} —");
            items.AddRange(inFolder);
        }

        var remaining = entries
            .Where(e => !PriorityFolders.Any(f => e.Path.StartsWith(f)))
            .GroupBy(e => Path.GetDirectoryName(e.Path))
            .OrderBy(g => g.Key);

        foreach (var group in remaining)
        {
            items.Add($"— {group.Key} —");
            items.AddRange(group.OrderBy(e => e.Path));
        }

        return items;
    }

    private void FilterList(string search)
    {
        var filtered = string.IsNullOrEmpty(search)
            ? allCues
            : allCues.Where(e =>
                e.Name.ToLower().Contains(search.ToLower()) ||
                e.Path.ToLower().Contains(search.ToLower())).ToList();

        listView.itemsSource = BuildDisplayItems(filtered);
        listView.Rebuild();
    }

    private VisualElement MakeItem() => new Label();

    private void BindItem(VisualElement element, int index)
    {
        var label = (Label)element;
        var item = listView.itemsSource[index];

        if (item is string header && header.StartsWith("—"))
        {
            label.text = header;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.color = new Color(0.6f, 0.6f, 0.6f);
        }
        else if (item is CueEntry entry)
        {
            string tag = entry.HasEvent
                ? (entry.Persistent ? " [P]" : "")
                : " [No Event]";

            label.text = $"    {entry.Name}{tag}";
            label.style.unityFontStyleAndWeight = FontStyle.Normal;
            label.style.color = entry.HasEvent
                ? (entry.Persistent ? new Color(0.45f, 0.85f, 1f) : StyleKeyword.Null)
                : new Color(1f, 0.45f, 0.45f);
        }
    }

    private void OnSelectionChanged(IEnumerable<object> selection)
    {
        var item = selection.FirstOrDefault();
        if (item is not CueEntry entry) return; // ignore les en-têtes de groupe

        var cue = AssetDatabase.LoadAssetAtPath<AudioCue>(entry.Path);
        if (cue == null) return;

        Selection.activeObject = cue;
        EditorGUIUtility.PingObject(cue);
    }
}