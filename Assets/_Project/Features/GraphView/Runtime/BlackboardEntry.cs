using System;

[Serializable]
public class BlackboardEntry
{
    public string name;
    public string typeAqn;

    public Type ResolvedType => string.IsNullOrEmpty(typeAqn) ? null : Type.GetType(typeAqn);
}