using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;


[CreateAssetMenu()]
public class Schematic : ScriptableObject
{
    public Node rootNode;

    public Node.State treeState  = Node.State.Running;

    public List<Node> nodes = new List<Node>();

    public BlackBoard blackBoard = new BlackBoard();

    public List<BlackboardEntry> blackboardEntries = new List<BlackboardEntry>();

    public Node.State Update()
    {
        if(rootNode.state == Node.State.Running)
        {
            treeState = rootNode.Update();
        }

       return treeState;
    }

#if UNITY_EDITOR
    public Node CreateNode(System.Type type)
    {
        Node node = ScriptableObject.CreateInstance(type) as Node;
        node.name = $"{this.name}_{type.Name}";
        node.guid = GUID.Generate().ToString();

        Undo.RecordObject(this, "Schematic (Create Node)");
        nodes.Add(node);

        if (!Application.isPlaying)
        {
            AssetDatabase.AddObjectToAsset(node, this);
        }

        Undo.RegisterCreatedObjectUndo(node, "Schematic (Create Node)");

        AssetDatabase.SaveAssets();
        return node;
    }

    public void DeletedNode(Node node)
    {
        Undo.RecordObject(this, "Schematic (Delete Node)");
        nodes.Remove(node);

        //AssetDatabase.RemoveObjectFromAsset(node);
        Undo.DestroyObjectImmediate(node);
        AssetDatabase.SaveAssets();
    }

    public void AddChild(Node parent, Node child)
    {
        DecoratorNode decorator = parent as DecoratorNode;
        if(decorator)
        {
            Undo.RecordObject(decorator, "Schematic (Add Child)");
            decorator.child = child;
            EditorUtility.SetDirty(decorator);
        }

        RootNode rootNode = parent as RootNode;
        if(rootNode)
        {
            Undo.RecordObject(rootNode, "Schematic (Add Child)");
            rootNode.child = child;
            EditorUtility.SetDirty(rootNode);
        }   

        CompositeNode composite = parent as CompositeNode;
        if(composite)
        {
            Undo.RecordObject(composite, "Schematic (Add Child)");
            composite.children.Add(child);
            EditorUtility.SetDirty(composite);
        }
    }

    public void RemoveChild(Node parent, Node child)
    {
        DecoratorNode decorator = parent as DecoratorNode;
        if (decorator)
        {
            Undo.RecordObject(decorator, "Schematic (Remove Child)");
            decorator.child = null;
            EditorUtility.SetDirty(decorator);  
        }

        RootNode rootNode = parent as RootNode;
        if (rootNode)
        {
            Undo.RecordObject(rootNode, "Schematic (Remove Child)");
            rootNode.child = null;
            EditorUtility.SetDirty(rootNode);
        }

        CompositeNode composite = parent as CompositeNode;
        if (composite)
        {
            Undo.RecordObject(composite, "Schematic (Remove Child)");
            composite.children.Remove(child);
            EditorUtility.SetDirty(composite);
        }
    }

    public List<Node> GetChildren(Node parent)
    {
        List<Node> children = new List<Node>();

        DecoratorNode decorator = parent as DecoratorNode;
        if (decorator && decorator.child != null)
        {
            children.Add(decorator.child);
        }

        RootNode rootNode = parent as RootNode;
        if (rootNode && rootNode.child != null)
        {
            children.Add(rootNode.child);
        }

        CompositeNode composite = parent as CompositeNode;
        if (composite)
        {
            return composite.children;
        }

        return children;
    }

    public void AddBlackboardEntry(string name, Type type)
    {
        Undo.RecordObject(this, "Schematic (Add Blackboard Entry)");
        blackboardEntries.Add(new BlackboardEntry { name = name, typeAqn = type.AssemblyQualifiedName });
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();
    }

    public void RemoveBlackboardEntry(BlackboardEntry entry)
    {
        Undo.RecordObject(this, "Schematic (Remove Blackboard Entry)");
        blackboardEntries.Remove(entry);
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();
    }

    public void RenameBlackboardEntry(BlackboardEntry entry, string newName)
    {
        Undo.RecordObject(this, "Schematic (Rename Blackboard Entry)");
        entry.name = newName;
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();
    }
#endif
    public void Traverse(Node node, System.Action<Node> visiter)
    {
        if (node == null) return;
        visiter.Invoke(node);
        List<Node> children = GetChildren(node);
        children.ForEach(n => Traverse(n, visiter));
    }
    public Schematic Clone()
    {
        Schematic tree = Instantiate(this);
        tree.rootNode = rootNode.Clone();
        tree.nodes = new List<Node>();
        Traverse(tree.rootNode, n =>
        {
            tree.nodes.Add(n);
            n.blackBoard = tree.blackBoard; 
        });
        return tree;
    }
}
