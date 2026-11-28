if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING - abort";
const string P = "Assets/Contents/Prefabs/Boss/BossMeteorImpact.prefab";
var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Fire/Fire_Source.prefab");
UnityEngine.Transform fireSrc = null; foreach (var t in src.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "VFX_Fire_01_Medium") fireSrc = t;
var root = UnityEditor.PrefabUtility.LoadPrefabContents(P);
var up = root.transform.Find("SmokeColumn");
var old = up.Find("Blaze"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
var blazeRoot = new UnityEngine.GameObject("Blaze").transform; blazeRoot.SetParent(up, false);
var list = new System.Collections.Generic.List<UnityEngine.ParticleSystem>();
string info = "";
for (int i = 0; i < 7; i++)
{
    var c = UnityEngine.Object.Instantiate(fireSrc.gameObject, blazeRoot);
    c.name = "Flame_" + i;
    foreach (var a in c.GetComponentsInChildren<UnityEngine.AudioSource>(true)) UnityEngine.Object.DestroyImmediate(a);
    float ang = i * 60f * UnityEngine.Mathf.Deg2Rad;
    c.transform.localPosition = i == 6 ? UnityEngine.Vector3.zero : new UnityEngine.Vector3(UnityEngine.Mathf.Sin(ang), 0f, UnityEngine.Mathf.Cos(ang)) * 2.2f;
    c.transform.localRotation = fireSrc.localRotation;
    c.transform.localScale = UnityEngine.Vector3.one * (i == 6 ? 3.4f : 2.6f);
    c.SetActive(true);
    foreach (var ps in c.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main; main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy; main.playOnAwake = true; main.loop = true; main.startDelay = i == 6 ? 0.1f : 0.5f + 0.5f * i;
        if (i == 0) info += ps.name + " rate=" + ps.emission.rateOverTimeMultiplier + " size=" + main.startSize.constantMax + " life=" + main.startLifetime.constantMax + " space=" + main.simulationSpace + "; ";
    }
    list.Add(c.GetComponent<UnityEngine.ParticleSystem>());
}
var smoke = up.Find("Smoke").GetComponent<UnityEngine.ParticleSystem>();
{ var m = smoke.main; m.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(0.05f, 0.045f, 0.045f, 1f), new UnityEngine.Color(0.14f, 0.12f, 0.11f, 0.9f)); m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(3f, 4.6f); m.maxParticles = 220; var em = smoke.emission; em.rateOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 22f), new UnityEngine.Keyframe(0.7f, 18f), new UnityEngine.Keyframe(1f, 0f))); smoke.transform.localPosition = new UnityEngine.Vector3(0f, 2.2f, 0f); }
var so = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>());
var arr = so.FindProperty("_blaze"); arr.arraySize = list.Count; for (int i = 0; i < list.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, P); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
UnityEditor.AssetDatabase.SaveAssets();
return "blaze ok: " + info;
