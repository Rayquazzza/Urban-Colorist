using UnityEngine;
using UnityEngine.Playables;

[System.Serializable]
public class BoundTransformRef
{
    public string blackboardKey;
    public ExposedReference<Transform> reference;
}