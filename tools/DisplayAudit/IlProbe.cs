using System.Collections.Generic;
using Mono.Cecil;

static class CecilHelpers
{
    internal static bool HasCjk(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        foreach (char c in s)
            if (c >= '\u4e00' && c <= '\u9fff') return true;
        return false;
    }

    internal static void CollectTypes(TypeDefinition type, List<TypeDefinition> output)
    {
        output.Add(type);
        foreach (var nested in type.NestedTypes)
            CollectTypes(nested, output);
    }

    internal static List<TypeDefinition> AllTypes(ModuleDefinition module)
    {
        var list = new List<TypeDefinition>();
        foreach (var type in module.Types)
            CollectTypes(type, list);
        return list;
    }

    internal static MethodDefinition FindMethod(TypeDefinition type, string name, int paramCount)
    {
        MethodDefinition fallback = null;
        foreach (var method in type.Methods)
        {
            if (method.Name != name || !method.HasBody) continue;
            if (method.Parameters.Count == paramCount) return method;
            fallback ??= method;
        }
        return fallback;
    }
}
