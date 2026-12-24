using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class SchematicView : GraphView
{
    public Action<NodeView> OnNodeSelected;
    Schematic tree;
    SchematicBlackboardView blackboardView;

    public SchematicView()
    {
        Insert(0, new GridBackground());

        this.AddManipulator(new ContentZoomer());
        this.AddManipulator(new ContentDragger());
        this.AddManipulator(new SelectionDragger());
        this.AddManipulator(new RectangleSelector());

        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Project/Features/GraphView/Editor/SchematicEditor.uss");
        styleSheets.Add(styleSheet);

        Undo.undoRedoPerformed += OnUndoRedo;

        blackboardView = new SchematicBlackboardView(this);
        Add(blackboardView);
    }

    private void OnUndoRedo()
    {
        if (tree == null) return;
        PopulateView(tree);
        AssetDatabase.SaveAssets();
    }

    public void PopulateView(Schematic tree)
    {
        this.tree = tree;
        blackboardView.PopulateView(tree);

        graphViewChanged -= OnGraphViewChanged;
        DeleteElements(graphElements);
        graphViewChanged += OnGraphViewChanged;

        if (tree.rootNode == null)
        {
            tree.rootNode = tree.CreateNode(typeof(RootNode)) as RootNode;
            EditorUtility.SetDirty(tree);
            AssetDatabase.SaveAssets();
        }

        //Creates node view
        tree.nodes.ForEach(n => CreateNodeView(n));

        //Create edges
        tree.nodes.ForEach(n =>
        {
            List<Node> children = tree.GetChildren(n);
            children.ForEach(c =>
            {
                NodeView parentView = FindNodeView(n);
                NodeView childView = FindNodeView(c);

                if (parentView == null || childView == null)
                {
                    Debug.LogWarning($"Schematic: lien orphelin ignoré ({n?.name} -> {c?.name})");
                    return;
                }

                Edge edge = parentView.output.ConnectTo(childView.input);
                AddElement(edge);
            });
        });
    }

    private NodeView FindNodeView(Node n)
    {
        return GetNodeByGuid(n.guid) as NodeView;
    }

    public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
    {
        return ports.ToList().Where(endPort => endPort.direction != startPort.direction && endPort.node != startPort.node).ToList();
    }

    private GraphViewChange OnGraphViewChanged(GraphViewChange graphViewChange)
    {
        if (graphViewChange.elementsToRemove != null)
        {
            graphViewChange.elementsToRemove.ForEach(elem =>
            {
                NodeView nodeView = elem as NodeView;
                if (nodeView != null)
                {
                    tree.DeletedNode(nodeView.node);
                }

                Edge edge = elem as Edge;
                if (edge != null)
                {
                    NodeView parentView = edge.output.node as NodeView;
                    NodeView childView = edge.input.node as NodeView;
                    tree.RemoveChild(parentView.node, childView.node);
                }

                BlackboardField field = elem as BlackboardField;
                if (field != null && field.userData is BlackboardEntry entry)
                {
                    tree.RemoveBlackboardEntry(entry);
                    blackboardView.PopulateView(tree);
                }
            });
        }

        if (graphViewChange.edgesToCreate != null)
        {
            graphViewChange.edgesToCreate.ForEach(edge =>
            {
                NodeView parentView = edge.output.node as NodeView;
                NodeView childView = edge.input.node as NodeView;
                tree.AddChild(parentView.node, childView.node);
            });
        }

        if (graphViewChange.movedElements != null)
        {
            nodes.ForEach(n =>
            {
                NodeView view = n as NodeView;
                view.SortChildren();
            });
        }
        return graphViewChange;
    }


    public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
    {
        AppendNodeMenu<ActionNode>(evt);
        AppendNodeMenu<CompositeNode>(evt);
        AppendNodeMenu<DecoratorNode>(evt);
    }

    private void AppendNodeMenu<TBase>(ContextualMenuPopulateEvent evt) where TBase : Node
    {
        string groupLabel = typeof(TBase).Name.Replace("Node", ""); // "Action", "Composite", "Decorator"
        var types = TypeCache.GetTypesDerivedFrom<TBase>();

        foreach (var type in types)
        {
            var categoryAttr = type.GetCustomAttribute<NodeCategoryAttribute>();
            string category = categoryAttr != null ? categoryAttr.Category + "/" : "Non classé/";
            evt.menu.AppendAction($"{groupLabel}/{category}{type.Name}", (a) => CreateNode(type));
        }
    }

    private void CreateNode(Type type)
    {
        Node node = tree.CreateNode(type);
        CreateNodeView(node);
    }

    void CreateNodeView(Node node)
    {
        NodeView nodeView = new NodeView(node);
        nodeView.OnNodeSelected = OnNodeSelected;
        AddElement(nodeView);
    }

    public void UpdateNodeStates()
    {
        nodes.ForEach(n =>
        {
            NodeView view = n as NodeView;
            view.UpdateState();
        });
    }
}