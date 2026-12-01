using UnityEngine;
using UnityEditor;
using System.Text;

var sb = new StringBuilder();
string path = "Assets/Contents/Prefabs/Characters/BossMech.prefab";
var root = PrefabUtility.LoadPrefabContents(path);
int missing = 0, refs = 0;
foreach (var c in root.GetComponentsInChildren<Component>(true))
{
    if (c == null) { sb.AppendLine("MISSING SCRIPT"); continue; }
    var so = new SerializedObject(c);
    var it = so.GetIterator();
    while (it.NextVisible(true))
    {
        if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
        refs++;
        if (it.objectReferenceValue == null && it.objectReferenceEntityIdValue != EntityId.None)
        {
            missing++;
            sb.AppendLine("missing " + c.GetType().Name + " on " + c.gameObject.name + " ." + it.propertyPath);
        }
    }
}
var model = root.transform.Find("Model");
sb.AppendLine("refs=" + refs + " missing=" + missing + " model=" + (model != null));
foreach (var r in root.GetComponentsInChildren<Renderer>(true))
{
    if (r.name.StartsWith("Body") || r.name == "FrontLights" || r.name == "Head")
        sb.AppendLine(r.name + " mats=" + string.Join(",", System.Array.ConvertAll(r.sharedMaterials, m => m ? m.name : "null")) + " bounds=" + r.bounds.size);
}
foreach (var col in root.GetComponentsInChildren<Collider>(true))
{
    var s = col is SphereCollider sc ? "sphere r=" + sc.radius : col is BoxCollider bc ? "box " + bc.size : col is CapsuleCollider cc ? "capsule r=" + cc.radius + " h=" + cc.height : col.GetType().Name;
    sb.AppendLine("col " + col.name + " " + s + " pos=" + col.transform.position + " scale=" + col.transform.lossyScale);
}
PrefabUtility.UnloadPrefabContents(root);
return sb.ToString();
