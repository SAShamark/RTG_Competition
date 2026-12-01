using UnityEngine;

// Play Mode check: frost blasts next to buildings/cars (concave mesh colliders) must not log ClosestPoint warnings.
if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Contents/Prefabs/Items/FrostBlast.prefab");
if (prefab == null)
{
    foreach (var guid in UnityEditor.AssetDatabase.FindAssets("FrostBlast t:Prefab"))
        prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
}
var warnings = new System.Text.StringBuilder();
int count = 0;
Application.LogCallback hook = (m, s, t) => { if (t != LogType.Log) { count++; if (warnings.Length < 600) warnings.AppendLine(t + ": " + m); } };
Application.logMessageReceived += hook;
var boss = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
int concave = 0, spawned = 0;
foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
{
    if (mc.convex || mc.isTrigger || !mc.enabled || spawned >= 10) continue;
    if ((mc.bounds.center - boss.transform.position).magnitude > 60f) continue;
    concave++;
    Vector3 at = mc.ClosestPointOnBounds(boss.transform.position) + Vector3.up * 0.5f;
    Object.Instantiate(prefab, at, Quaternion.identity);
    spawned++;
}
float start = Time.time;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (Time.time - start < 1.5f && Application.isPlaying) return;
    UnityEditor.EditorApplication.update -= cb;
    Application.logMessageReceived -= hook;
    System.AppDomain.CurrentDomain.SetData("frostInfo", "prefab=" + (prefab ? prefab.name : "none") + " blasts=" + spawned + " concaveHits=" + concave + " warningsOrErrors=" + count + " " + warnings);
};
UnityEditor.EditorApplication.update += cb;
return "spawned " + spawned;
