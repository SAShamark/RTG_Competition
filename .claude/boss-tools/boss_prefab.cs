string fbx = "Assets/Contents/Meshes/BossMech.fbx";
string prefabPath = "Assets/Contents/Prefabs/Characters/BossMech.prefab";
string dir = "Assets/Contents/Prefabs/Boss";
var modelAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(fbx);
var go = new UnityEngine.GameObject("BossMech");
var model = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(modelAsset);
model.name = "Model";
model.transform.SetParent(go.transform, false);
var all = new System.Collections.Generic.Dictionary<string, UnityEngine.Transform>();
foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>(true)) all[t.name] = t;
var root = go.transform;

var animator = model.GetComponent<UnityEngine.Animator>();
if (animator == null) animator = model.AddComponent<UnityEngine.Animator>();
animator.runtimeAnimatorController = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.RuntimeAnimatorController>("Assets/Contents/Animations/Boss/BossMech.controller");
animator.applyRootMotion = false;
animator.cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
int bossLayer = UnityEngine.LayerMask.NameToLayer("Boss");
int legLayer = UnityEngine.LayerMask.NameToLayer("BossLegs");
var renderers = go.GetComponentsInChildren<UnityEngine.MeshRenderer>(true);
var physics = new UnityEngine.GameObject("Physics").transform;
physics.SetParent(root, false);
var partSources = new System.Collections.Generic.List<UnityEngine.Transform>();
var partProxies = new System.Collections.Generic.List<UnityEngine.Rigidbody>();
System.Func<UnityEngine.Transform, UnityEngine.GameObject> proxy = source =>
{
    var p = new UnityEngine.GameObject(source.name + "_Collider");
    p.layer = source.name.StartsWith("Thigh_") || source.name.StartsWith("Shin_") || source.name.StartsWith("Foot_") || source.name.StartsWith("Hip_") ? legLayer : bossLayer;
    p.transform.SetParent(physics, false);
    p.transform.SetPositionAndRotation(source.position, source.rotation);
    var body = p.AddComponent<UnityEngine.Rigidbody>();
    body.isKinematic = true;
    body.useGravity = false;
    body.interpolation = UnityEngine.RigidbodyInterpolation.None;
    partSources.Add(source);
    partProxies.Add(body);
    return p;
};
proxy(all["Body"]).AddComponent<UnityEngine.SphereCollider>().radius = 1.36f;
int boxes = 0;
foreach (var kv in all)
{
    string n = kv.Key;
    if (n.StartsWith("Thigh_") || n.StartsWith("Shin_") || n.StartsWith("Foot_") || n.StartsWith("Gun_") || n.StartsWith("GunBarrel_") || n == "Head" || n.StartsWith("Hip_"))
    {
        var mesh = kv.Value.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
        var box = proxy(kv.Value).AddComponent<UnityEngine.BoxCollider>();
        box.center = mesh.bounds.center;
        box.size = mesh.bounds.size;
        boxes++;
    }
}

System.Func<string, UnityEngine.Transform, UnityEngine.Vector3, UnityEngine.Transform> child = (name, parent, worldPos) =>
{
    var c = new UnityEngine.GameObject(name).transform;
    c.SetParent(parent, false);
    c.SetPositionAndRotation(worldPos, root.rotation);
    return c;
};
var muzzles = new UnityEngine.Transform[2];
var sides = new[] { "L", "R" };
for (int i = 0; i < 2; i++)
{
    var barrel = all["GunBarrel_" + sides[i]];
    muzzles[i] = child("Muzzle", barrel, barrel.position + root.forward * 0.56f);
}
var seat = child("Seat", all["Body"], new UnityEngine.Vector3(0f, 2.47f, 0.2f));

System.Func<string, UnityEngine.Transform, UnityEngine.Vector3, float, UnityEngine.Light> addLight = (name, parent, pos, range) =>
{
    var l = child(name, parent, pos).gameObject.AddComponent<UnityEngine.Light>();
    l.type = UnityEngine.LightType.Point;
    l.range = range;
    l.shadows = UnityEngine.LightShadows.None;
    return l;
};
var lights = new[]
{
    addLight("EyeLight", all["Head"], new UnityEngine.Vector3(0f, 4.1f, 1.7f), 5f),
    addLight("CabinLight", all["Body"], new UnityEngine.Vector3(0f, 2.9f, 0.3f), 2.5f),
    addLight("BellyLight", all["Body"], new UnityEngine.Vector3(0f, 0.9f, 0f), 5f)
};

var fireMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Contents/Materials/M_BossFireParticle.mat");
var waterMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Contents/VFX/Water/M_Water.mat");
System.Func<UnityEngine.Transform, bool, UnityEngine.ParticleSystem> addFlash = (muzzle, isFire) =>
{
    var f = new UnityEngine.GameObject(isFire ? "FireFlash" : "WaterFlash");
    f.transform.SetParent(muzzle, false);
    var ps = f.AddComponent<UnityEngine.ParticleSystem>();
    var r = f.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = isFire ? fireMat : waterMat;
    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    var main = ps.main;
    main.playOnAwake = false; main.loop = false; main.duration = 0.5f;
    main.startColor = isFire ? new UnityEngine.Color(1f, 0.75f, 0.4f, 1f) : new UnityEngine.Color(0.7f, 0.9f, 1f, 0.9f);
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.15f, isFire ? 0.4f : 0.7f);
    main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(3f, isFire ? 10f : 12f);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(isFire ? 0.4f : 0.12f, isFire ? 1.1f : 0.35f);
    main.gravityModifier = isFire ? 0f : 1f;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    var em = ps.emission; em.rateOverTime = 0f;
    em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)(isFire ? 18 : 40)) });
    var sh = ps.shape; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 14f; sh.radius = 0.18f;
    var sz = ps.sizeOverLifetime; sz.enabled = true;
    sz.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
    return ps;
};
var fireFlashes = new[] { addFlash(muzzles[0], true), addFlash(muzzles[1], true) };
var waterFlashes = new[] { addFlash(muzzles[0], false), addFlash(muzzles[1], false) };

var control = go.AddComponent<Gameplay.Entities.Characters.Boss.BossMechControl>();
var so = new UnityEditor.SerializedObject(control);
so.FindProperty("_animator").objectReferenceValue = animator;
var legs = so.FindProperty("_legs._legs");
var tags = new[] { "FR", "FL", "RR", "RL" };
legs.arraySize = 4;
for (int i = 0; i < 4; i++)
{
    var leg = legs.GetArrayElementAtIndex(i);
    leg.FindPropertyRelative("_hip").objectReferenceValue = all["Hip_" + tags[i]];
    leg.FindPropertyRelative("_thigh").objectReferenceValue = all["Thigh_" + tags[i]];
    leg.FindPropertyRelative("_shin").objectReferenceValue = all["Shin_" + tags[i]];
    leg.FindPropertyRelative("_foot").objectReferenceValue = all["Foot_" + tags[i]];
    leg.FindPropertyRelative("_pistonCylinder").objectReferenceValue = all["PistonCyl_" + tags[i]];
    leg.FindPropertyRelative("_pistonRod").objectReferenceValue = all["PistonRod_" + tags[i]];
}
System.Action<string, UnityEngine.Object[]> setArray = (prop, items) =>
{
    var p = so.FindProperty(prop);
    p.arraySize = items.Length;
    for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
};
setArray("_weapons._guns", new UnityEngine.Object[] { all["Gun_L"], all["Gun_R"] });
setArray("_weapons._muzzles", muzzles);
so.FindProperty("_weapons._fire._projectile").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<Gameplay.Entities.Characters.Boss.BossProjectile>(dir + "/BossFireProjectile.prefab");
so.FindProperty("_weapons._water._projectile").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<Gameplay.Entities.Characters.Boss.BossProjectile>(dir + "/BossWaterProjectile.prefab");
setArray("_weapons._fire._flashes", fireFlashes);
setArray("_weapons._water._flashes", waterFlashes);
so.FindProperty("_weapons._water._interval").floatValue = 0.4f;
so.FindProperty("_weapons._water._speed").floatValue = 30f;
setArray("_modeVisual._renderers", renderers);
setArray("_modeVisual._lights", lights);
so.FindProperty("_cockpit._ladder").objectReferenceValue = all["Ladder"];
so.FindProperty("_cockpit._ladderLower").objectReferenceValue = all["LadderLower"];
so.FindProperty("_cockpit._seat").objectReferenceValue = seat;
so.FindProperty("_physics._container").objectReferenceValue = physics;
var parts = so.FindProperty("_physics._parts");
parts.arraySize = partSources.Count;
for (int i = 0; i < partSources.Count; i++)
{
    parts.GetArrayElementAtIndex(i).FindPropertyRelative("_source").objectReferenceValue = partSources[i];
    parts.GetArrayElementAtIndex(i).FindPropertyRelative("_proxy").objectReferenceValue = partProxies[i];
}
int worldMask = ~((1 << bossLayer) | (1 << legLayer));
so.FindProperty("_legs._groundMask").intValue = worldMask;
so.FindProperty("_locomotion._obstacleMask").intValue = worldMask & ~(1 << UnityEngine.LayerMask.NameToLayer("Player"));
so.FindProperty("_cockpit._groundMask").intValue = worldMask;
so.ApplyModifiedPropertiesWithoutUndo();

UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
UnityEngine.Object.DestroyImmediate(go);
UnityEditor.AssetDatabase.SaveAssets();
return "prefab saved, boxes=" + boxes + " renderers=" + renderers.Length + " footFR.x=" + all.Count;
