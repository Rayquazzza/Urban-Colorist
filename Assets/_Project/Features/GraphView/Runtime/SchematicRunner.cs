using UnityEngine;

public class SchematicRunner : MonoBehaviour
{
    public Schematic tree;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (tree != null) tree = tree.Clone();
    }

    // Update is called once per frame
    void Update()
    {
        if(tree != null) tree.Update();
    }
}
