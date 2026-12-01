using UnityEngine;
using UnityEditor;

// Rocket fires start small and catch over ~5 s; the meteor keeps its near-instant blast.
if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return "BUSY";
string log = "";
void Set(string path, float fireStart, float fireGrowth, float rise, float startSize)
{
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    var so = new SerializedObject(go.GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>());
    if (fireStart >= 0f)
    {
        so.FindProperty("_fireStart").floatValue = fireStart;
        so.FindProperty("_fireGrowth").floatValue = fireGrowth;
    }
    so.FindProperty("_blazeRise").floatValue = rise;
    so.FindProperty("_blazeStartSize").floatValue = startSize;
    so.ApplyModifiedPropertiesWithoutUndo();
    EditorUtility.SetDirty(go);
    log += System.IO.Path.GetFileNameWithoutExtension(path) + " rise=" + rise + "; ";
}
Set("Assets/Contents/Prefabs/Boss/BossRocketBarrage.prefab", 0.15f, 0.18f, 5f, 0.35f);
Set("Assets/Contents/Prefabs/Boss/BossMeteorImpact.prefab", -1f, -1f, 0.6f, 0.8f);
AssetDatabase.SaveAssets();
return log;
