if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING - abort";
const string P = "Assets/Contents/Prefabs/Boss/BossFrostBarrage.prefab";
var zone = UnityEditor.PrefabUtility.LoadPrefabContents(P);
int n = 0; string props = "";
foreach (var r in zone.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true))
{
    var src = r.sharedMaterial; if (src == null || r.name.Contains("Shadow")) continue;
    string path = "Assets/Contents/Materials/M_BossFrost_" + src.name.Replace("RocketBarrage_", "") + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(src); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    var sh = m.shader;
    for (int i = 0; i < sh.GetPropertyCount(); i++)
    {
        if (sh.GetPropertyType(i) != UnityEngine.Rendering.ShaderPropertyType.Color) continue;
        var c = src.GetColor(sh.GetPropertyName(i));
        m.SetColor(sh.GetPropertyName(i), new UnityEngine.Color(c.b * 0.6f, (c.g + c.r) * 0.5f, UnityEngine.Mathf.Max(c.r, c.b), c.a));
        if (n == 0) props += sh.GetPropertyName(i) + "=" + c + " ";
    }
    foreach (var tn in m.GetTexturePropertyNames()) { var t = m.GetTexture(tn); if (t != null && tn.ToLower().Contains("ramp") && n == 0) props += " RAMP:" + tn + "=" + t.name; }
    r.sharedMaterial = m; n++;
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(zone, P); UnityEditor.PrefabUtility.UnloadPrefabContents(zone);
UnityEditor.AssetDatabase.SaveAssets();
return "retinted=" + n + " " + props;
