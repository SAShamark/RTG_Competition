using UnityEngine;
using UnityEditor;

// Round 4 feedback: walk speed x1.5, pilot camera higher, softer mode lights/emission, double-sided boss material.
if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Contents/Prefabs/Characters/BossMech.prefab");
string log = "";
foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
{
    if (mb == null) continue;
    var so = new SerializedObject(mb);
    string type = mb.GetType().Name;
    if (type == "BossMechControl")
    {
        var speed = so.FindProperty("_locomotion._moveSpeed");
        speed.floatValue = 1.3f * 1.5f;
        so.FindProperty("_modeVisual._lightIntensity").floatValue = 2.5f;
        so.FindProperty("_modeVisual._fireEmission").colorValue = new Color(1.9f, 0.75f, 0.08f, 1f);
        log += "speed=" + speed.floatValue + " ";
    }
    if (type == "BossPilotControl")
    {
        so.FindProperty("_pivotHeight").floatValue = 6.8f;
        log += "pivot=6.8 ";
    }
    so.ApplyModifiedPropertiesWithoutUndo();
}
Transform body = null;
foreach (var t in go.GetComponentsInChildren<Transform>(true))
    if (t.name == "Body" && t.GetComponent<MeshFilter>() != null) body = t;
foreach (var light in go.GetComponentsInChildren<Light>(true))
{
    if (light.name != "BellyLight") continue;
    var so = new SerializedObject(light.transform);
    so.FindProperty("m_LocalPosition").vector3Value = new Vector3(0f, 0f, -2.2f);
    so.ApplyModifiedPropertiesWithoutUndo();
    log += "belly light out of the hull ";
}
var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Contents/Materials/M_BossMech.mat");
mat.SetFloat("_Cull", 0f);
mat.doubleSidedGI = true;
EditorUtility.SetDirty(mat);
EditorUtility.SetDirty(go);
AssetDatabase.SaveAssets();
return log + " cull=" + mat.GetFloat("_Cull");
