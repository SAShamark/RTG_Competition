if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING - abort";
var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Contents/Prefabs/Characters/BossMech.prefab");
var so = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>());
foreach (var prop in new[] { "_transformation._waterVents", "_transformation._fireVents" })
{
    var a = so.FindProperty(prop);
    var keep = new System.Collections.Generic.List<UnityEngine.Object>();
    for (int i = 0; i < a.arraySize; i++)
    {
        var ps = (UnityEngine.ParticleSystem)a.GetArrayElementAtIndex(i).objectReferenceValue;
        if (ps == null) continue;
        if (ps.name.EndsWith("_4") || ps.name.EndsWith("_5")) keep.Add(ps); else UnityEngine.Object.DestroyImmediate(ps.gameObject);
    }
    a.arraySize = keep.Count;
    for (int i = 0; i < keep.Count; i++)
    {
        a.GetArrayElementAtIndex(i).objectReferenceValue = keep[i];
        var ps = (UnityEngine.ParticleSystem)keep[i];
        bool steam = ps.name.StartsWith("Steam");
        var main = ps.main; main.duration = 0.55f; main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.3f, 0.5f); main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(steam ? 0.6f : 0.3f, steam ? 1.1f : 0.6f);
        var em = ps.emission; em.rateOverTime = steam ? 34f : 60f;
        var sz = ps.sizeOverLifetime; sz.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 0.5f, 1f, steam ? 2.1f : 0.3f));
        ps.transform.localRotation = UnityEngine.Quaternion.LookRotation(new UnityEngine.Vector3(ps.transform.localPosition.x, -0.25f, 0f).normalized);
    }
}
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, "Assets/Contents/Prefabs/Characters/BossMech.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
UnityEditor.AssetDatabase.SaveAssets();
return "vents trimmed";
