using System.Collections.Generic;

public class BlackBoard
{
    private Dictionary<string, object> values = new Dictionary<string, object>();

    public void SetValue<T>(string key, T value) => values[key] = value;

    public T GetValue<T>(string key)
    {
        if (values.TryGetValue(key, out var value) && value is T typed)
            return typed;
        return default;
    }

    public bool TryGetValue<T>(string key, out T value)
    {
        if (values.TryGetValue(key, out var raw) && raw is T typed)
        {
            value = typed;
            return true;
        }
        value = default;
        return false;
    }

    public bool HasValue(string key) => values.ContainsKey(key);
    public void RemoveValue(string key) => values.Remove(key);
    public void Clear() => values.Clear();
}