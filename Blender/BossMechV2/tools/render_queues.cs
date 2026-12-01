using UnityEngine;
using UnityEditor;
using System.Text;

// List every renderer material in the meteor impact and the water visuals with shader, render queue and sorting.
var sb = new StringBuilder();
void Dump(string path)
{
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    if (go == null) { sb.AppendLine("missing " + path); return; }
    sb.AppendLine("== " + path);
    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        foreach (var m in r.sharedMaterials)
            if (m != null)
                sb.AppendLine("  " + r.name + " [" + r.GetType().Name + "] mat=" + m.name + " shader=" + m.shader.name + " queue=" + m.renderQueue +
                              " sortOrder=" + r.sortingOrder + " zwrite=" + (m.HasProperty("_ZWrite") ? m.GetFloat("_ZWrite").ToString() : "-") +
                              " zTest=" + (m.HasProperty("_ZTest") ? m.GetFloat("_ZTest").ToString() : "-"));
}
foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
{
    string p = AssetDatabase.GUIDToAssetPath(guid);
    string n = System.IO.Path.GetFileNameWithoutExtension(p);
    if (n == "BossMeteorImpact" || n == "Hose_Nozzle" || n.Contains("Puddle") || n.Contains("WaterStream") || n == "BossMeteorShell")
        Dump(p);
}
return sb.ToString();
