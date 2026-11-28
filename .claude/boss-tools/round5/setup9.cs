if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING - abort";
const int Mask = -6149;
var log = new System.Text.StringBuilder();
System.Func<UnityEngine.Transform, string, UnityEngine.Transform> find = null;
find = (t, n) => { if (t.name == n) return t; foreach (UnityEngine.Transform c in t) { var r = find(c, n); if (r != null) return r; } return null; };

// ---------- frost barrage zone
const string FrostPath = "Assets/Contents/Prefabs/Boss/BossFrostBarrage.prefab";
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(FrostPath) == null) UnityEditor.AssetDatabase.CopyAsset("Assets/Contents/Prefabs/Boss/BossRocketBarrage.prefab", FrostPath);
var zone = UnityEditor.PrefabUtility.LoadPrefabContents(FrostPath);
zone.name = "BossFrostBarrage";
var effect = find(zone.transform, "Effect"); if (effect != null) UnityEngine.Object.DestroyImmediate(effect.gameObject);
foreach (var ps in zone.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) { var m = ps.main; if (!ps.name.Contains("Shadow")) m.startColor = new UnityEngine.Color(0.25f, 0.75f, 1f, 1f); }
{
    var so = new UnityEditor.SerializedObject(zone.GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>());
    so.FindProperty("_burst").objectReferenceValue = null;
    so.FindProperty("_airBurst").objectReferenceValue = null;
    so.FindProperty("_scorch").objectReferenceValue = null;
    so.FindProperty("_firePrefab").objectReferenceValue = null;
    so.FindProperty("_firePower").floatValue = 0f;
    so.FindProperty("_dousePower").floatValue = 100f;
    so.FindProperty("_blastRadius").floatValue = 3.5f;
    so.FindProperty("_majorSpawn").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Items/FrostBlast.prefab");
    so.FindProperty("_strikesPerMajor").intValue = 4;
    so.FindProperty("_minorSpawn").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Fire/FrostField_Small.prefab");
    so.FindProperty("_impactSound").intValue = (int)Services.Audio.SoundType.FrostBlast;
    so.ApplyModifiedPropertiesWithoutUndo();
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(zone, FrostPath); UnityEditor.PrefabUtility.UnloadPrefabContents(zone);
var frostZone = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(FrostPath).GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>();

// ---------- boss prefab
var nozzle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Items/Hose_Nozzle.prefab");
var streamSrc = nozzle.GetComponentInChildren<Gameplay.Effects.WaterStream.WaterStreamVisual>(true);
var player = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Characters/Player.prefab");
var pso = new UnityEditor.SerializedObject(player.GetComponent<Gameplay.Entities.Characters.Player.FirstPersonController>());
var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Contents/Prefabs/Characters/BossMech.prefab");
var old = root.transform.Find("Hoses"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
var hoses = new UnityEngine.GameObject("Hoses").transform; hoses.SetParent(root.transform, false);
var control = root.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>();
var so2 = new UnityEditor.SerializedObject(control);
var muzzles = so2.FindProperty("_weapons._muzzles");
var jets = so2.FindProperty("_hose._jets");
jets.arraySize = muzzles.arraySize;
const float Scale = 3.6f;
for (int i = 0; i < muzzles.arraySize; i++)
{
    var go = UnityEngine.Object.Instantiate(streamSrc.gameObject, hoses);
    go.name = "Stream_" + i;
    go.transform.localPosition = UnityEngine.Vector3.zero;
    go.SetActive(true);
    var vso = new UnityEditor.SerializedObject(go.GetComponent<Gameplay.Effects.WaterStream.WaterStreamVisual>());
    foreach (var layer in new[] { "_streaks", "_beads", "_mist" })
    {
        var size = vso.FindProperty(layer + "._size"); size.vector2Value = size.vector2Value * Scale;
        var spread = vso.FindProperty(layer + "._spread"); spread.floatValue = spread.floatValue * 1.6f;
    }
    vso.FindProperty("_impact._radius").floatValue = 0.2f * Scale;
    foreach (var rate in new[] { "_impact._splashRate", "_impact._mistRate", "_impact._sprayRate", "_impact._steamRate" }) { var p = vso.FindProperty(rate); p.floatValue = p.floatValue * 1.6f; }
    foreach (var speed in new[] { "_impact._splashSpeed", "_impact._spraySpeed", "_impact._mistSpeed" }) { var p = vso.FindProperty(speed); p.vector2Value = p.vector2Value * 1.8f; }
    vso.ApplyModifiedPropertiesWithoutUndo();
    foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        if (ps.name == "FX_Streaks" || ps.name == "FX_Beads" || ps.name == "FX_StreamMist") continue;
        var m = ps.main; m.startSizeMultiplier = m.startSizeMultiplier * 2.6f;
    }
    var e = jets.GetArrayElementAtIndex(i);
    e.FindPropertyRelative("_muzzle").objectReferenceValue = muzzles.GetArrayElementAtIndex(i).objectReferenceValue;
    e.FindPropertyRelative("_stream").objectReferenceValue = go.GetComponent<Gameplay.Effects.WaterStream.WaterStreamVisual>();
    e.FindPropertyRelative("_path._speed").floatValue = 40f;
    e.FindPropertyRelative("_path._emptySpeedFactor").floatValue = 0.35f;
    e.FindPropertyRelative("_path._gravity").floatValue = 9.81f;
    e.FindPropertyRelative("_path._airDrag").floatValue = 0.3f;
    e.FindPropertyRelative("_path._flightTime").floatValue = 4f;
    e.FindPropertyRelative("_path._segments").intValue = 80;
    e.FindPropertyRelative("_path._obstacleMask").intValue = Mask;
}
so2.FindProperty("_hose._traces").boxedValue = pso.FindProperty("_hose._traces").boxedValue;
so2.FindProperty("_missiles._frostBarrage").objectReferenceValue = frostZone;
so2.ApplyModifiedPropertiesWithoutUndo();
var frost = new UnityEngine.Gradient();
frost.SetKeys(new[] { new UnityEngine.GradientColorKey(new UnityEngine.Color(0.9f, 1f, 1f), 0f), new UnityEngine.GradientColorKey(new UnityEngine.Color(0.3f, 0.75f, 1f), 0.3f), new UnityEngine.GradientColorKey(new UnityEngine.Color(0.2f, 0.4f, 0.9f), 1f) }, new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(0.8f, 0.3f), new UnityEngine.GradientAlphaKey(0f, 1f) });
int n = 0;
foreach (var m in root.GetComponentsInChildren<Gameplay.Entities.Characters.Boss.BossMissile>(true))
{
    var mso = new UnityEditor.SerializedObject(m);
    mso.FindProperty("_frostTrail").gradientValue = frost;
    mso.ApplyModifiedPropertiesWithoutUndo(); n++;
}
log.Append("jets=" + jets.arraySize + " missiles=" + n + " puddle=" + so2.FindProperty("_hose._traces._puddlePrefab").objectReferenceValue);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, "Assets/Contents/Prefabs/Characters/BossMech.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
