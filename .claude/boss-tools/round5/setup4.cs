if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING - abort";
System.Func<UnityEngine.Transform, string, UnityEngine.Transform> find = null;
find = (t, n) => { if (t.name == n) return t; foreach (UnityEngine.Transform c in t) { var r = find(c, n); if (r != null) return r; } return null; };
System.Func<string, UnityEngine.Material> mat = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(p);
var frameMat = mat("Assets/Contents/Materials/M_BossMonitor_Frame.mat");
var eyeMat = mat("Assets/Contents/Materials/M_BossVisor_Eye.mat");
if (eyeMat == null)
{
    eyeMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit"));
    eyeMat.SetColor("_BaseColor", new UnityEngine.Color(0.5f, 2.2f, 4f, 1f));
    UnityEditor.AssetDatabase.CreateAsset(eyeMat, "Assets/Contents/Materials/M_BossVisor_Eye.mat");
}
var steamMat = mat("Assets/Contents/VFX/Smoke/M_Steam.mat");
var smokeMat = mat("Assets/Contents/VFX/Smoke/M_SmokeSoftUnlit.mat");
var fireMat = mat("Assets/Contents/Materials/M_BossFireParticle.mat");

var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Contents/Prefabs/Characters/BossMech.prefab");
var body = find(root.transform, "Body");
var head = find(root.transform, "Head");

// ---------- calm visor on the head
var oldRig = head.Find("FaceRig"); if (oldRig != null) UnityEngine.Object.DestroyImmediate(oldRig.gameObject);
var rig = new UnityEngine.GameObject("FaceRig").transform;
rig.SetParent(head, false);
rig.rotation = root.transform.rotation;
var visor = new UnityEngine.GameObject("Visor").transform;
visor.SetParent(rig, false);
visor.localPosition = new UnityEngine.Vector3(0f, 0.27f, 0.585f);
System.Func<UnityEngine.PrimitiveType, string, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Material, UnityEngine.GameObject> part = (type, name, pos, euler, scale, m) =>
{
    var go = UnityEngine.GameObject.CreatePrimitive(type);
    go.name = name;
    UnityEngine.Object.DestroyImmediate(go.GetComponent<UnityEngine.Collider>());
    go.transform.SetParent(visor, false);
    go.transform.localPosition = pos; go.transform.localEulerAngles = euler; go.transform.localScale = scale;
    var r = go.GetComponent<UnityEngine.MeshRenderer>();
    r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    return go;
};
part(UnityEngine.PrimitiveType.Cube, "Plate", UnityEngine.Vector3.zero, UnityEngine.Vector3.zero, new UnityEngine.Vector3(1.12f, 0.56f, 0.05f), frameMat);
part(UnityEngine.PrimitiveType.Cube, "Rim", new UnityEngine.Vector3(0f, 0.3f, 0.01f), UnityEngine.Vector3.zero, new UnityEngine.Vector3(1.18f, 0.07f, 0.09f), frameMat);
for (int s = -1; s <= 1; s += 2)
{
    part(UnityEngine.PrimitiveType.Cylinder, "Eye", new UnityEngine.Vector3(s * 0.27f, 0.04f, 0.03f), new UnityEngine.Vector3(90f, 0f, 0f), new UnityEngine.Vector3(0.25f, 0.006f, 0.25f), eyeMat);
    part(UnityEngine.PrimitiveType.Cube, "Lid", new UnityEngine.Vector3(s * 0.27f, 0.135f, 0.034f), new UnityEngine.Vector3(0f, 0f, s * 7f), new UnityEngine.Vector3(0.3f, 0.09f, 0.03f), frameMat);
}
for (int k = -2; k <= 2; k++)
    part(UnityEngine.PrimitiveType.Cube, "Smile", new UnityEngine.Vector3(k * 0.075f, -0.17f + 0.012f * k * k, 0.03f), new UnityEngine.Vector3(0f, 0f, k * 9f), new UnityEngine.Vector3(0.07f, 0.022f, 0.012f), eyeMat);

// ---------- vents
var oldVents = body.Find("Vents"); if (oldVents != null) UnityEngine.Object.DestroyImmediate(oldVents.gameObject);
var vents = new UnityEngine.GameObject("Vents").transform;
vents.SetParent(body, false);
vents.rotation = root.transform.rotation;
var water = new System.Collections.Generic.List<UnityEngine.ParticleSystem>();
var fire = new System.Collections.Generic.List<UnityEngine.ParticleSystem>();
var spots = new[] { new UnityEngine.Vector3(-1.05f, 0.75f, 0.35f), new UnityEngine.Vector3(1.05f, 0.75f, 0.35f), new UnityEngine.Vector3(-0.75f, 0.55f, -1.05f), new UnityEngine.Vector3(0.75f, 0.55f, -1.05f), new UnityEngine.Vector3(-1.2f, -0.55f, 0f), new UnityEngine.Vector3(1.2f, -0.55f, 0f) };
System.Func<string, UnityEngine.Vector3, UnityEngine.Material, bool, UnityEngine.ParticleSystem> vent = (name, pos, m, isSteam) =>
{
    var go = new UnityEngine.GameObject(name, typeof(UnityEngine.ParticleSystem));
    go.transform.SetParent(vents, false);
    go.transform.localPosition = pos;
    var outward = new UnityEngine.Vector3(pos.x, UnityEngine.Mathf.Abs(pos.y) * 0.8f + 0.6f, pos.z * 0.6f).normalized;
    go.transform.localRotation = UnityEngine.Quaternion.LookRotation(outward);
    var ps = go.GetComponent<UnityEngine.ParticleSystem>();
    ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = ps.main;
    main.loop = false; main.playOnAwake = false; main.duration = isSteam ? 1.1f : 0.7f;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(isSteam ? 0.9f : 0.35f, isSteam ? 1.7f : 0.7f);
    main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(isSteam ? 5f : 7f, isSteam ? 9f : 12f);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(isSteam ? 0.5f : 0.35f, isSteam ? 0.9f : 0.7f);
    main.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f);
    main.startColor = isSteam ? new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(1f, 1f, 1f, 0.75f)) : new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(1f, 0.85f, 0.4f), new UnityEngine.Color(1f, 0.4f, 0.1f));
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    main.maxParticles = 120;
    main.gravityModifier = isSteam ? -0.08f : 0f;
    var em = ps.emission; em.rateOverTime = isSteam ? 70f : 90f;
    var sh = ps.shape; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = isSteam ? 14f : 9f; sh.radius = 0.08f;
    var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.12f; lim.limit = 1.5f;
    var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 0.5f, 1f, isSteam ? 3.2f : 0.3f));
    var col = ps.colorOverLifetime; col.enabled = true;
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) }, new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.12f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    col.color = g;
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    return ps;
};
for (int i = 0; i < spots.Length; i++)
{
    water.Add(vent("Steam_" + i, spots[i], steamMat, true));
    fire.Add(vent("Flare_" + i, spots[i], fireMat, false));
}

// ---------- wiring
var so = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>());
so.FindProperty("_weapons._maxAim").floatValue = 55f;
so.FindProperty("_transformation._visor").objectReferenceValue = visor;
so.FindProperty("_transformation._impulse").objectReferenceValue = root.GetComponent<Unity.Cinemachine.CinemachineImpulseSource>();
System.Action<string, System.Collections.Generic.List<UnityEngine.ParticleSystem>> setList = (prop, list) => { var a = so.FindProperty(prop); a.arraySize = list.Count; for (int i = 0; i < list.Count; i++) a.GetArrayElementAtIndex(i).objectReferenceValue = list[i]; };
setList("_transformation._waterVents", water);
setList("_transformation._fireVents", fire);
// target, slide(root space), axis, twist, spin, delay, duration
var mods = new (string, UnityEngine.Vector3, UnityEngine.Vector3, float, float, float, float)[]
{
    ("Gun_L", new UnityEngine.Vector3(0.22f, -0.12f, -0.3f), UnityEngine.Vector3.forward, -14f, 0f, 0f, 1.0f),
    ("Gun_R", new UnityEngine.Vector3(-0.22f, -0.12f, -0.3f), UnityEngine.Vector3.forward, 14f, 0f, 0.08f, 1.0f),
    ("GunBarrel_L", new UnityEngine.Vector3(0f, 0f, -0.32f), UnityEngine.Vector3.forward, 0f, 360f, 0.1f, 0.9f),
    ("GunBarrel_R", new UnityEngine.Vector3(0f, 0f, -0.32f), UnityEngine.Vector3.forward, 0f, -360f, 0.18f, 0.9f),
    ("Head", new UnityEngine.Vector3(0f, -0.14f, -0.06f), UnityEngine.Vector3.right, 12f, 0f, 0.05f, 0.8f),
    ("Beacon", new UnityEngine.Vector3(0f, 0.2f, 0f), UnityEngine.Vector3.up, 0f, 720f, 0.2f, 1.0f),
};
var arr = so.FindProperty("_transformation._modules");
arr.arraySize = mods.Length;
for (int i = 0; i < mods.Length; i++)
{
    var e = arr.GetArrayElementAtIndex(i);
    e.FindPropertyRelative("_target").objectReferenceValue = find(body, mods[i].Item1);
    e.FindPropertyRelative("_slide").vector3Value = mods[i].Item2;
    e.FindPropertyRelative("_axis").vector3Value = mods[i].Item3;
    e.FindPropertyRelative("_twist").floatValue = mods[i].Item4;
    e.FindPropertyRelative("_spin").floatValue = mods[i].Item5;
    e.FindPropertyRelative("_delay").floatValue = mods[i].Item6;
    e.FindPropertyRelative("_duration").floatValue = mods[i].Item7;
}
so.ApplyModifiedPropertiesWithoutUndo();
var pso = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossPilotControl>());
pso.FindProperty("_pitchRange").vector2Value = new UnityEngine.Vector2(-45f, 55f);
pso.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, "Assets/Contents/Prefabs/Characters/BossMech.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
UnityEditor.AssetDatabase.SaveAssets();
return "transform setup ok visor=" + visor;
