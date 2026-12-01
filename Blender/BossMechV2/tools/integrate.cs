using UnityEngine;
using UnityEditor;
using System.Text;

if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
var sb = new StringBuilder();
string fbx = "Assets/Contents/Meshes/BossMech.fbx";
var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
var blue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Contents/Materials/M_BossGlowBlue.mat");
importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Boss_GlowBlue"), blue);
importer.SaveAndReimport();
sb.AppendLine("remapped blue");

string path = "Assets/Contents/Prefabs/Characters/BossMech.prefab";
var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
var model = go.transform.Find("Model");
var byName = new System.Collections.Generic.Dictionary<string, Transform>();
foreach (var t in model.GetComponentsInChildren<Transform>(true)) byName[t.name] = t;
foreach (var col in go.GetComponentsInChildren<Collider>(true))
{
    if (!col.name.EndsWith("_Collider")) continue;
    string src = col.name.Substring(0, col.name.Length - "_Collider".Length);
    if (!byName.TryGetValue(src, out var source)) { sb.AppendLine("no source " + src); continue; }
    var mf = source.GetComponent<MeshFilter>();
    if (mf == null || mf.sharedMesh == null) { sb.AppendLine("no mesh " + src); continue; }
    var b = mf.sharedMesh.bounds;
    // mesh bounds are in the source's local space, which is the proxy's space at runtime (it copies the pose)
    var lossy = source.lossyScale;
    var so = new SerializedObject(col);
    if (col is BoxCollider)
    {
        so.FindProperty("m_Center").vector3Value = Vector3.Scale(b.center, lossy);
        so.FindProperty("m_Size").vector3Value = Vector3.Scale(b.size, lossy) * 0.92f;
    }
    else if (col is SphereCollider)
    {
        var e = Vector3.Scale(b.extents, lossy);
        so.FindProperty("m_Center").vector3Value = Vector3.Scale(b.center, lossy);
        so.FindProperty("m_Radius").floatValue = Mathf.Min(e.x, e.z) * 0.92f;
    }
    so.ApplyModifiedPropertiesWithoutUndo();
    sb.AppendLine(col.name + " " + col.GetType().Name + " c=" + Vector3.Scale(b.center, lossy).ToString("F2") + " s=" + Vector3.Scale(b.size, lossy).ToString("F2"));
}
EditorUtility.SetDirty(go);
AssetDatabase.SaveAssets();
return sb.ToString();
