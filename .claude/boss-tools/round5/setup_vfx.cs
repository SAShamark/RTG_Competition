if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING - abort";
const string D = "Assets/Contents/Prefabs/Boss/";
const int Mask = -6145;
System.Func<UnityEngine.Transform, string, UnityEngine.Transform> find = null;
find = (t, n) => { if (t.name == n) return t; foreach (UnityEngine.Transform c in t) { var r = find(c, n); if (r != null) return r; } return null; };
var meteorSrc = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Plugins/SineVFX/TopDownEffects/CompleteEffects/MeteorStrike.prefab");
var fireProj = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(D + "BossFireProjectile.prefab");
var oldStrike = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(D + "BossMeteorStrike.prefab");
var fireSource = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Fire/Fire_Source.prefab").GetComponent<Gameplay.Entities.Interactive.FireSource>();
var log = new System.Text.StringBuilder();

// ---------- impact
var impact = new UnityEngine.GameObject("BossMeteorImpact");
var impulse = impact.AddComponent<Unity.Cinemachine.CinemachineImpulseSource>();
int sound = (int)Services.Audio.SoundType.BossMeteorImpact;
if (oldStrike != null)
{
    UnityEditor.EditorUtility.CopySerialized(oldStrike.GetComponent<Unity.Cinemachine.CinemachineImpulseSource>(), impulse);
}
var strike = impact.AddComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>();
var fx = new UnityEngine.GameObject("Effect");
fx.transform.SetParent(impact.transform, false);
fx.transform.localScale = UnityEngine.Vector3.one * 0.6f;
foreach (var name in new[] { "Ground_01", "Embers_01", "Embers_02", "Embers_03", "Explosion_Wave_01", "Explosion_Sphere_01", "Debris_01" })
{
    var c = UnityEngine.Object.Instantiate(find(meteorSrc.transform, name).gameObject, fx.transform);
    c.name = name;
    var main = c.GetComponent<UnityEngine.ParticleSystem>().main;
    main.startDelay = 0f;
}
{
    var ps = find(fx.transform, "Ground_01").GetComponent<UnityEngine.ParticleSystem>();
    var main = ps.main;
    main.duration = 15f;
    main.startLifetime = 14f;
    var cd = ps.customData;
    cd.SetVector(UnityEngine.ParticleSystemCustomData.Custom1, 1, new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, -0.5f, 0.09f, 1f)));
    cd.SetVector(UnityEngine.ParticleSystemCustomData.Custom1, 2, new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0.87f, 0f, 1f, 1f)));
    cd.SetVector(UnityEngine.ParticleSystemCustomData.Custom1, 3, new UnityEngine.ParticleSystem.MinMaxCurve(2f, UnityEngine.AnimationCurve.Linear(0f, 1f, 0.085f, 0.5f)));
}
{
    var debris = find(fx.transform, "Debris_01");
    var ps = debris.GetComponent<UnityEngine.ParticleSystem>();
    var force = ps.forceOverLifetime;
    force.space = UnityEngine.ParticleSystemSimulationSpace.World;
    var col = ps.collision;
    col.type = UnityEngine.ParticleSystemCollisionType.World;
    col.mode = UnityEngine.ParticleSystemCollisionMode.Collision3D;
    col.collidesWith = Mask;
    col.quality = UnityEngine.ParticleSystemCollisionQuality.Medium;
    col.sendCollisionMessages = false;
    var plane = find(debris, "PlaneForCollision");
    if (plane != null) UnityEngine.Object.DestroyImmediate(plane.gameObject);
}
{
    var so = new UnityEditor.SerializedObject(strike);
    so.FindProperty("_strikesOnStart").boolValue = true;
    so.FindProperty("_blastRadius").floatValue = 4.5f;
    so.FindProperty("_pushForce").floatValue = 8f;
    so.FindProperty("_pushLift").floatValue = 0.6f;
    so.FindProperty("_firePower").floatValue = 0.5f;
    so.FindProperty("_mask").intValue = Mask;
    so.FindProperty("_firePrefab").objectReferenceValue = fireSource;
    so.FindProperty("_strikesPerFire").intValue = 1;
    so.FindProperty("_fireStart").floatValue = 0.25f;
    so.FindProperty("_impulse").objectReferenceValue = impulse;
    so.FindProperty("_impulseForce").floatValue = 0.6f;
    so.FindProperty("_impactSound").intValue = sound;
    so.FindProperty("_lifetime").floatValue = 15f;
    so.ApplyModifiedPropertiesWithoutUndo();
}
var impactAsset = UnityEditor.PrefabUtility.SaveAsPrefabAsset(impact, D + "BossMeteorImpact.prefab");
UnityEngine.Object.DestroyImmediate(impact);
log.Append("impact ok; ");

// ---------- shell
var shell = new UnityEngine.GameObject("BossMeteorShell");
var proj = shell.AddComponent<Gameplay.Entities.Characters.Boss.BossProjectile>();
UnityEditor.EditorUtility.CopySerialized(fireProj.GetComponent<Gameplay.Entities.Characters.Boss.BossProjectile>(), proj);
var model = new UnityEngine.GameObject("Model");
model.transform.SetParent(shell.transform, false);
model.transform.localScale = UnityEngine.Vector3.one * 0.32f;
foreach (var name in new[] { "Meteor_01", "MeteorFire_01", "MeteorFire_02" })
{
    var c = UnityEngine.Object.Instantiate(find(meteorSrc.transform, name).gameObject, model.transform);
    c.name = name;
    c.transform.localPosition = UnityEngine.Vector3.zero;
    c.transform.localRotation = UnityEngine.Quaternion.identity;
    var ps = c.GetComponent<UnityEngine.ParticleSystem>();
    var main = ps.main;
    main.duration = 8f;
    main.startLifetime = 8f;
    var vel = ps.velocityOverLifetime;
    vel.enabled = false;
    var size = ps.sizeOverLifetime;
    size.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 0.45f, 0.025f, 1f));
}
foreach (var name in new[] { "Trail", "Glow" })
{
    var c = UnityEngine.Object.Instantiate(fireProj.transform.Find(name).gameObject, shell.transform);
    c.name = name;
}
{
    var so = new UnityEditor.SerializedObject(proj);
    so.FindProperty("_model").objectReferenceValue = model.transform;
    so.FindProperty("_gravityScale").floatValue = 2.2f;
    so.FindProperty("_spin").floatValue = 200f;
    so.FindProperty("_radius").floatValue = 0.3f;
    so.FindProperty("_hitMask").intValue = Mask;
    so.FindProperty("_blastRadius").floatValue = 0f;
    so.FindProperty("_firePower").floatValue = 0f;
    so.FindProperty("_pushForce").floatValue = 0f;
    so.FindProperty("_impactEffect").objectReferenceValue = impactAsset;
    so.FindProperty("_effectLifetime").floatValue = 16f;
    so.FindProperty("_effectOffset").floatValue = 0.03f;
    so.FindProperty("_effectAxis").vector3Value = UnityEngine.Vector3.up;
    so.ApplyModifiedPropertiesWithoutUndo();
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(shell, D + "BossMeteorShell.prefab");
UnityEngine.Object.DestroyImmediate(shell);
log.Append("shell ok; ");

// ---------- barrage
var root = UnityEditor.PrefabUtility.LoadPrefabContents(D + "BossRocketBarrage.prefab");
var nested = root.transform.Find("RocketBarrage").gameObject;
if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(nested)) UnityEditor.PrefabUtility.UnpackPrefabInstance(nested, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
var missileControl = find(root.transform, "Missile_Control");
if (missileControl != null) UnityEngine.Object.DestroyImmediate(missileControl.gameObject);
foreach (var ps in find(root.transform, "Indicator").GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
{
    var main = ps.main;
    main.startDelay = 0f;
}
var ctrl = find(root.transform, "Explosion_Control").GetComponent<UnityEngine.ParticleSystem>();
{
    var main = ctrl.main;
    main.startDelay = 0f;
    main.loop = true;
    var em = ctrl.emission;
    em.rateOverTime = 0f;
    em.SetBursts(new UnityEngine.ParticleSystem.Burst[0]);
    var so = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>());
    so.FindProperty("_strikesOnStart").boolValue = false;
    so.FindProperty("_burst").objectReferenceValue = ctrl;
    so.FindProperty("_blastRadius").floatValue = 3f;
    so.FindProperty("_pushForce").floatValue = 6f;
    so.FindProperty("_strikesPerFire").intValue = 3;
    so.FindProperty("_lifetime").floatValue = 14f;
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append("barrage firePrefab=" + so.FindProperty("_firePrefab").objectReferenceValue + " sound=" + so.FindProperty("_impactSound").intValue + "; ");
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, D + "BossRocketBarrage.prefab");
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
return log.ToString();
