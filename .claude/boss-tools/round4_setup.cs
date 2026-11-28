if (UnityEditor.EditorApplication.isPlaying) return "PLAYING - abort";
if (UnityEditor.EditorUtility.scriptCompilationFailed) return "COMPILE FAILED";
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.name != "Location") return "active scene is " + scene.name;
string sfx = "Assets/Contents/Audio/SFX/";
var config = UnityEditor.AssetDatabase.LoadAssetAtPath<Services.Audio.AudioConfig>("Assets/Contents/Data/AudioConfig.asset");
var aso = new UnityEditor.SerializedObject(config);
var sounds = aso.FindProperty("_sounds");
System.Action<int, string[], float, float> entry = (type, names, volume, distance) =>
{
    UnityEditor.SerializedProperty el = null;
    for (int i = 0; i < sounds.arraySize; i++) if (sounds.GetArrayElementAtIndex(i).FindPropertyRelative("_type").intValue == type) el = sounds.GetArrayElementAtIndex(i);
    if (el == null) { sounds.arraySize++; el = sounds.GetArrayElementAtIndex(sounds.arraySize - 1); }
    el.FindPropertyRelative("_type").intValue = type;
    var clips = el.FindPropertyRelative("_clips");
    clips.arraySize = names.Length;
    for (int i = 0; i < names.Length; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>(sfx + names[i] + ".wav");
    el.FindPropertyRelative("_volume").floatValue = volume;
    el.FindPropertyRelative("_pitch").vector2Value = new UnityEngine.Vector2(0.93f, 1.07f);
    el.FindPropertyRelative("_spatialBlend").floatValue = 1f;
    el.FindPropertyRelative("_maxDistance").floatValue = distance;
};
entry(101, new[] { "Boss_Meteor_Impact" }, 1f, 150f);
entry(102, new[] { "Boss_Missile_Launch" }, 0.7f, 90f);
entry(103, new[] { "Boss_Rocket_Blast_0", "Boss_Rocket_Blast_1" }, 0.9f, 150f);
aso.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(config);

int bossLayers = (1 << UnityEngine.LayerMask.NameToLayer("Boss")) | (1 << UnityEngine.LayerMask.NameToLayer("BossLegs"));
string prefabPath = "Assets/Contents/Prefabs/Characters/BossMech.prefab";
string dir = "Assets/Contents/Prefabs/Boss/";
var bossAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(prefabPath);
var sourceImpulse = bossAsset.GetComponent<Unity.Cinemachine.CinemachineImpulseSource>();
var fireSource = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Fire/Fire_Source.prefab").GetComponent<Gameplay.Entities.Interactive.FireSource>();
System.Func<string, string, Gameplay.Entities.Characters.Boss.BossAreaStrike> makeStrike = (name, vfxPath) =>
{
    var root = new UnityEngine.GameObject(name);
    var vfx = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(vfxPath));
    vfx.transform.SetParent(root.transform, false);
    var impulse = root.AddComponent<Unity.Cinemachine.CinemachineImpulseSource>();
    UnityEditor.EditorUtility.CopySerialized(sourceImpulse, impulse);
    var strike = root.AddComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>();
    var so = new UnityEditor.SerializedObject(strike);
    so.FindProperty("_impulse").objectReferenceValue = impulse;
    so.FindProperty("_mask").intValue = ~bossLayers;
    return strike;
};
var meteor = makeStrike("BossMeteorStrike", "Assets/Plugins/SineVFX/TopDownEffects/CompleteEffects/MeteorStrike.prefab");
var mso = new UnityEditor.SerializedObject(meteor);
mso.FindProperty("_firstImpact").floatValue = 1f;
mso.FindProperty("_impactCount").intValue = 1;
mso.FindProperty("_blastRadius").floatValue = 4.5f;
mso.FindProperty("_pushForce").floatValue = 8f;
mso.FindProperty("_impulseForce").floatValue = 0.6f;
mso.FindProperty("_impactSound").intValue = 101;
mso.FindProperty("_lifetime").floatValue = 9f;
mso.ApplyModifiedPropertiesWithoutUndo();
var meteorPrefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(meteor.gameObject, dir + "BossMeteorStrike.prefab").GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>();
UnityEngine.Object.DestroyImmediate(meteor.gameObject);
var barrage = makeStrike("BossRocketBarrage", "Assets/Plugins/SineVFX/TopDownEffects/CompleteEffects/RocketBarrage.prefab");
var bso = new UnityEditor.SerializedObject(barrage);
bso.FindProperty("_firstImpact").floatValue = 1.3f;
bso.FindProperty("_impactInterval").floatValue = 0.45f;
bso.FindProperty("_impactCount").intValue = 10;
bso.FindProperty("_spread").floatValue = 3.5f;
bso.FindProperty("_blastRadius").floatValue = 3f;
bso.FindProperty("_pushForce").floatValue = 6f;
bso.FindProperty("_firePrefab").objectReferenceValue = fireSource;
bso.FindProperty("_fireCount").intValue = 5;
bso.FindProperty("_fireSpread").floatValue = 1.2f;
bso.FindProperty("_impulseForce").floatValue = 0.3f;
bso.FindProperty("_impactSound").intValue = 103;
bso.FindProperty("_lifetime").floatValue = 14f;
bso.ApplyModifiedPropertiesWithoutUndo();
var barragePrefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(barrage.gameObject, dir + "BossRocketBarrage.prefab").GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>();
UnityEngine.Object.DestroyImmediate(barrage.gameObject);

// ---------- boss prefab ----------
var tyre = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/VFX/Smoke/VFX_TyreSmoke.prefab");
UnityEngine.ParticleSystem smokeSource = null;
foreach (var ps in tyre.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) if (ps.name == "Smoke") smokeSource = ps;
var go = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
var all = new System.Collections.Generic.Dictionary<string, UnityEngine.Transform>();
foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) all[t.name] = t;
var oldSmoke = go.transform.Find("Footsteps/MissileSmoke");
if (oldSmoke != null) UnityEngine.Object.DestroyImmediate(oldSmoke.gameObject);
var smokeGo = new UnityEngine.GameObject("MissileSmoke");
smokeGo.transform.SetParent(go.transform.Find("Footsteps"), false);
var smoke = smokeGo.AddComponent<UnityEngine.ParticleSystem>();
UnityEditor.EditorUtility.CopySerialized(smokeSource, smoke);
UnityEditor.EditorUtility.CopySerialized(smokeSource.GetComponent<UnityEngine.ParticleSystemRenderer>(), smokeGo.GetComponent<UnityEngine.ParticleSystemRenderer>());
var sm = smoke.main;
sm.loop = false; sm.playOnAwake = false;
sm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.8f, 1.6f);
sm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 0.6f);
sm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.35f, 0.8f);
sm.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
sm.maxParticles = 600;
var se = smoke.emission; se.enabled = false;
var ss = smoke.shape; ss.enabled = true; ss.shapeType = UnityEngine.ParticleSystemShapeType.Sphere; ss.radius = 0.12f;
var control = go.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>();
var so2 = new UnityEditor.SerializedObject(control);
so2.FindProperty("_weapons._meteor").objectReferenceValue = meteorPrefab;
var mp = so2.FindProperty("_missiles._missiles");
mp.arraySize = 12;
int found = 0;
for (int i = 0; i < 12; i++)
{
    string n = "Missile_" + (i < 6 ? "L" : "R") + "_" + (i % 6);
    if (all.ContainsKey(n)) { mp.GetArrayElementAtIndex(i).objectReferenceValue = all[n]; found++; }
}
so2.FindProperty("_missiles._body").objectReferenceValue = all["Body"];
so2.FindProperty("_missiles._smoke").objectReferenceValue = smoke;
so2.FindProperty("_missiles._barrage").objectReferenceValue = barragePrefab;
so2.FindProperty("_locomotion._turnSpeed").floatValue = 90f;
so2.FindProperty("_locomotion._clipTurnRate").floatValue = 50f;
so2.FindProperty("_legs._releaseHeight").floatValue = 0.36f;
so2.FindProperty("_footsteps._impulseForce").floatValue = 0.2f;
so2.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(go);

// ---------- scene: clear the way out of the alley ----------
var shift = new UnityEngine.Vector3(-12f, 0f, 0f);
var busStop = UnityEngine.GameObject.Find("BusStop").transform;
var smashStop = UnityEngine.GameObject.Find("Smash_BusStop").transform;
string moved = "";
if (smashStop.position.x > 8f)
{
    smashStop.position += shift;
    busStop.Find("bus-stop").position += shift;
    busStop.Find("bus-stop-sign").position += shift;
    moved += "bus stop -> x=" + busStop.Find("bus-stop").position.x.ToString("F1") + "; ";
}
var cars = UnityEngine.GameObject.Find("ParkedCars").transform;
foreach (UnityEngine.Transform car in cars)
{
    var rs = car.GetComponentsInChildren<UnityEngine.Renderer>();
    if (rs.Length == 0) continue;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    if (b.center.z > -22.5f || b.max.x < 11f || b.min.x > 20.5f) continue;
    foreach (float x in new[] { -9f, -14f, 29f, -19f })
    {
        bool isFree = true;
        foreach (UnityEngine.Transform other in cars)
        {
            if (other == car) continue;
            var ors = other.GetComponentsInChildren<UnityEngine.Renderer>();
            if (ors.Length == 0) continue;
            var ob = ors[0].bounds; foreach (var r in ors) ob.Encapsulate(r.bounds);
            if (UnityEngine.Mathf.Abs(ob.center.x - x) < 6f && UnityEngine.Mathf.Abs(ob.center.z - b.center.z) < 3f) isFree = false;
        }
        if (!isFree) continue;
        car.position += new UnityEngine.Vector3(x - b.center.x, 0f, 0f);
        moved += car.name + " -> x=" + x + "; ";
        break;
    }
}
UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "missiles wired=" + found + " | " + moved;
