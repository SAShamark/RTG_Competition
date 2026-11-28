if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING - abort";
const string D = "Assets/Contents/Prefabs/Boss/";
const int Mask = -6149;
var log = new System.Text.StringBuilder();
System.Func<UnityEngine.Transform, string, UnityEngine.Transform> find = null;
find = (t, n) => { if (t.name == n) return t; foreach (UnityEngine.Transform c in t) { var r = find(c, n); if (r != null) return r; } return null; };

// ---------- scorch texture + material
const string TexPath = "Assets/Contents/Textures/BossMech/BossScorch.png";
var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(TexPath);
ti.alphaIsTransparency = true; ti.wrapMode = UnityEngine.TextureWrapMode.Clamp; ti.SaveAndReimport();
var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(TexPath);
const string MatPath = "Assets/Contents/Materials/M_BossScorch_Decal.mat";
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(MatPath) == null) UnityEditor.AssetDatabase.CopyAsset("Assets/Contents/VFX/Boss/M_BossFootDent.mat", MatPath);
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(MatPath);
foreach (var n in mat.GetTexturePropertyNames())
{
    log.Append("tex:" + n + "=" + (mat.GetTexture(n) ? mat.GetTexture(n).name : "-") + " ");
    if (n.ToLower().Contains("base")) mat.SetTexture(n, tex);
    else if (n.ToLower().Contains("normal")) mat.SetTexture(n, null);
}
var shader = mat.shader;
for (int i = 0; i < shader.GetPropertyCount(); i++) if (shader.GetPropertyType(i) != UnityEngine.Rendering.ShaderPropertyType.Texture) log.Append("prop:" + shader.GetPropertyName(i) + " ");
if (mat.HasProperty("Normal_Blend")) mat.SetFloat("Normal_Blend", 0f);
UnityEditor.EditorUtility.SetDirty(mat);

// ---------- scorch prefabs
var bossPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Characters/BossMech.prefab");
var dent = find(bossPrefab.transform, "Dent_0").GetComponent<UnityEngine.Rendering.Universal.DecalProjector>();
System.Func<string, float, float, float, float, Gameplay.Entities.Characters.Boss.BossScorch> makeScorch = (name, size, intensity, range, glowTime) =>
{
    var go = new UnityEngine.GameObject(name);
    var dgo = new UnityEngine.GameObject("Decal");
    dgo.transform.SetParent(go.transform, false);
    var dp = dgo.AddComponent<UnityEngine.Rendering.Universal.DecalProjector>();
    UnityEditor.EditorUtility.CopySerialized(dent, dp);
    dp.material = mat;
    float depth = 2.6f;
    dp.size = new UnityEngine.Vector3(size, size, depth);
    dp.pivot = new UnityEngine.Vector3(0f, 0f, depth * 0.5f);
    dp.fadeFactor = 1f;
    dp.startAngleFade = 180f; dp.endAngleFade = 180f;
    dp.drawDistance = 120f;
    dgo.SetActive(true);
    var lgo = new UnityEngine.GameObject("Glow");
    lgo.transform.SetParent(go.transform, false);
    var l = lgo.AddComponent<UnityEngine.Light>();
    l.type = UnityEngine.LightType.Point; l.color = new UnityEngine.Color(1f, 0.42f, 0.1f); l.intensity = intensity; l.range = range; l.shadows = UnityEngine.LightShadows.None;
    var sc = go.AddComponent<Gameplay.Entities.Characters.Boss.BossScorch>();
    var so = new UnityEditor.SerializedObject(sc);
    so.FindProperty("_decal").objectReferenceValue = dp;
    so.FindProperty("_glow").objectReferenceValue = l;
    so.FindProperty("_glowTime").floatValue = glowTime;
    so.ApplyModifiedPropertiesWithoutUndo();
    var asset = UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, D + name + ".prefab");
    UnityEngine.Object.DestroyImmediate(go);
    return asset.GetComponent<Gameplay.Entities.Characters.Boss.BossScorch>();
};
var scorchBig = makeScorch("BossScorch", 6.5f, 16f, 8f, 8f);
var scorchSmall = makeScorch("BossScorch_Small", 3.4f, 7f, 4.5f, 3.5f);

// ---------- meteor impact
var root = UnityEditor.PrefabUtility.LoadPrefabContents(D + "BossMeteorImpact.prefab");
{
    var so = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>());
    so.FindProperty("_scorch").objectReferenceValue = scorchBig;
    so.FindProperty("_flatEffect").objectReferenceValue = find(root.transform, "Ground_01");
    so.FindProperty("_mask").intValue = Mask;
    so.FindProperty("_spreadFires").intValue = 2;
    so.FindProperty("_fireScale").floatValue = 1.5f;
    so.FindProperty("_fireStart").floatValue = 0.35f;
    so.ApplyModifiedPropertiesWithoutUndo();
    var debris = find(root.transform, "Debris_01").GetComponent<UnityEngine.ParticleSystem>().collision;
    debris.collidesWith = Mask;
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, D + "BossMeteorImpact.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);

// ---------- barrage
root = UnityEditor.PrefabUtility.LoadPrefabContents(D + "BossRocketBarrage.prefab");
{
    var old = find(root.transform, "Explosion_Control_Air"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var ctrl = find(root.transform, "Explosion_Control");
    var air = UnityEngine.Object.Instantiate(ctrl.gameObject, ctrl.parent);
    air.name = "Explosion_Control_Air";
    var aps = air.GetComponent<UnityEngine.ParticleSystem>();
    var sub = aps.subEmitters;
    for (int i = sub.subEmittersCount - 1; i >= 0; i--)
    {
        var s = sub.GetSubEmitterSystem(i);
        if (s == null || s.name.Contains("Ground")) sub.RemoveSubEmitter(i);
    }
    for (int i = air.transform.childCount - 1; i >= 0; i--) if (air.transform.GetChild(i).name.Contains("Ground")) UnityEngine.Object.DestroyImmediate(air.transform.GetChild(i).gameObject);
    log.Append(" airSubs=" + sub.subEmittersCount + ":"); for (int i = 0; i < sub.subEmittersCount; i++) log.Append(sub.GetSubEmitterSystem(i).name + (sub.GetSubEmitterSystem(i).transform.IsChildOf(air.transform) ? "(own) " : "(SHARED) "));
    var so = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>());
    so.FindProperty("_airBurst").objectReferenceValue = aps;
    so.FindProperty("_scorch").objectReferenceValue = scorchSmall;
    so.FindProperty("_mask").intValue = Mask;
    so.ApplyModifiedPropertiesWithoutUndo();
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, D + "BossRocketBarrage.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);

// ---------- shell mask
root = UnityEditor.PrefabUtility.LoadPrefabContents(D + "BossMeteorShell.prefab");
{ var so = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossProjectile>()); so.FindProperty("_hitMask").intValue = Mask; so.ApplyModifiedPropertiesWithoutUndo(); }
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, D + "BossMeteorShell.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);

// ---------- boss: masks + feeler rings
root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Contents/Prefabs/Characters/BossMech.prefab");
{
    foreach (var m in root.GetComponentsInChildren<Gameplay.Entities.Characters.Boss.BossMissile>(true)) { var mso = new UnityEditor.SerializedObject(m); mso.FindProperty("_hitMask").intValue = Mask; mso.ApplyModifiedPropertiesWithoutUndo(); }
    var so = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>());
    so.FindProperty("_missiles._groundMask").intValue = Mask;
    var rings = so.FindProperty("_locomotion._rings");
    rings.arraySize = 2;
    var data = new float[,] { { 2.3f, 1.7f, 0.6f, 1.5f }, { 4.2f, 2.7f, 0.7f, 0.5f } };
    for (int i = 0; i < 2; i++)
    {
        var e = rings.GetArrayElementAtIndex(i);
        e.FindPropertyRelative("_height").floatValue = data[i, 0];
        e.FindPropertyRelative("_footprintRadius").floatValue = data[i, 1];
        e.FindPropertyRelative("_probeRadius").floatValue = data[i, 2];
        e.FindPropertyRelative("_minObstacleSize").floatValue = data[i, 3];
    }
    so.ApplyModifiedPropertiesWithoutUndo();
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, "Assets/Contents/Prefabs/Characters/BossMech.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);

// ---------- scene: invisible play bounds stop the boss and the player but not shots
int moved = 0;
var bounds = UnityEngine.GameObject.Find("PlayBounds");
foreach (var c in bounds.GetComponentsInChildren<UnityEngine.Collider>(true)) { if (c.gameObject.layer != 2) { c.gameObject.layer = 2; moved++; } }
var scene = bounds.scene;
var sceneBoss = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>(UnityEngine.FindObjectsInactive.Include);
log.Append(" sceneRings=" + new UnityEditor.SerializedObject(sceneBoss).FindProperty("_locomotion._rings").arraySize);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.AssetDatabase.SaveAssets();
return log + " boundsMoved=" + moved + " saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
