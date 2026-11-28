string prefabPath = "Assets/Contents/Prefabs/Characters/BossMech.prefab";
string vfxDir = "Assets/Contents/VFX/Boss/";
var nImp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(vfxDir + "T_BossFootDent_N.png");
if (nImp.textureType != UnityEditor.TextureImporterType.NormalMap) { nImp.textureType = UnityEditor.TextureImporterType.NormalMap; nImp.SaveAndReimport(); }
var aImp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(vfxDir + "T_BossFootDent.png");
if (!aImp.alphaIsTransparency) { aImp.alphaIsTransparency = true; aImp.SaveAndReimport(); }
var stain = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Contents/VFX/Water/M_WetStain.mat");
var dentMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(vfxDir + "M_BossFootDent.mat");
if (dentMat == null) { dentMat = new UnityEngine.Material(stain); UnityEditor.AssetDatabase.CreateAsset(dentMat, vfxDir + "M_BossFootDent.mat"); }
var props = new System.Text.StringBuilder();
for (int i = 0; i < dentMat.shader.GetPropertyCount(); i++) props.Append(dentMat.shader.GetPropertyName(i) + ":" + dentMat.shader.GetPropertyType(i) + " ");
dentMat.SetTexture("Base_Map", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(vfxDir + "T_BossFootDent.png"));
dentMat.SetTexture("Normal_Map", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(vfxDir + "T_BossFootDent_N.png"));
dentMat.SetFloat("Normal_Blend", 1f);
UnityEditor.EditorUtility.SetDirty(dentMat);
var stainProjector = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/VFX/Water/WetStain.prefab").GetComponentInChildren<UnityEngine.Rendering.Universal.DecalProjector>(true);
var smokeMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Contents/VFX/Smoke/M_SmokeSoft.mat");

var go = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
var root = go.transform;
foreach (var n in new[] { "Footsteps", "CockpitEntry", "PilotCamera" })
{
    var old = root.Find(n);
    if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
}
foreach (var c in go.GetComponents<Gameplay.Entities.Characters.Boss.BossPilotControl>()) UnityEngine.Object.DestroyImmediate(c);
foreach (var c in go.GetComponents<Unity.Cinemachine.CinemachineImpulseSource>()) UnityEngine.Object.DestroyImmediate(c);

var steps = new UnityEngine.GameObject("Footsteps").transform;
steps.SetParent(root, false);
var dust = new UnityEngine.Object[4];
var tags = new[] { "FR", "FL", "RR", "RL" };
for (int i = 0; i < 4; i++)
{
    var d = new UnityEngine.GameObject("Dust_" + tags[i]);
    d.transform.SetParent(steps, false);
    var ps = d.AddComponent<UnityEngine.ParticleSystem>();
    var r = d.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = smokeMat;
    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    var main = ps.main;
    main.playOnAwake = false; main.loop = false; main.duration = 1f;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(1.6f, 3.2f);
    main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(1.8f, 5.5f);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.1f, 2.6f);
    main.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f);
    main.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(0.62f, 0.56f, 0.5f, 0.55f), new UnityEngine.Color(0.42f, 0.4f, 0.38f, 0.4f));
    main.gravityModifier = -0.03f;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    main.maxParticles = 80;
    var em = ps.emission; em.rateOverTime = 0f;
    em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)26), new UnityEngine.ParticleSystem.Burst(0.08f, (short)10) });
    var sh = ps.shape; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 0.7f; sh.radiusThickness = 0.3f;
    sh.rotation = new UnityEngine.Vector3(90f, 0f, 0f);
    var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.12f; lim.limit = 0.6f;
    var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = UnityEngine.ParticleSystemSimulationSpace.World;
    vel.x = new UnityEngine.ParticleSystem.MinMaxCurve(0f); vel.z = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    vel.y = new UnityEngine.ParticleSystem.MinMaxCurve(0.25f, 0.9f);
    var sz = ps.sizeOverLifetime; sz.enabled = true;
    sz.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.35f), new UnityEngine.Keyframe(0.25f, 1f), new UnityEngine.Keyframe(1f, 1.9f)));
    var col = ps.colorOverLifetime; col.enabled = true;
    var grad = new UnityEngine.Gradient();
    grad.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.08f), new UnityEngine.GradientAlphaKey(0.6f, 0.5f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    col.color = grad;
    var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
    dust[i] = ps;
}
int dentCount = 16;
var dents = new UnityEngine.Object[dentCount];
for (int i = 0; i < dentCount; i++)
{
    var d = new UnityEngine.GameObject("Dent_" + i);
    d.transform.SetParent(steps, false);
    var p = d.AddComponent<UnityEngine.Rendering.Universal.DecalProjector>();
    UnityEditor.EditorUtility.CopySerialized(stainProjector, p);
    p.material = dentMat;
    p.size = new UnityEngine.Vector3(2.5f, 2.5f, 0.5f);
    p.pivot = UnityEngine.Vector3.zero;
    p.fadeFactor = 1f;
    p.drawDistance = 120f;
    d.SetActive(false);
    dents[i] = p;
}
var impulse = go.AddComponent<Unity.Cinemachine.CinemachineImpulseSource>();
var playerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Characters/Player.prefab");
var srcImpulse = playerPrefab.GetComponentInChildren<Unity.Cinemachine.CinemachineImpulseSource>(true);
string impulseInfo = "no player impulse";
if (srcImpulse != null) { UnityEditor.EditorUtility.CopySerialized(srcImpulse, impulse); impulseInfo = "copied amp=" + impulse.ImpulseDefinition.AmplitudeGain + " dur=" + impulse.ImpulseDefinition.ImpulseDuration + " type=" + impulse.ImpulseDefinition.ImpulseType + " diss=" + impulse.ImpulseDefinition.DissipationDistance; }
impulse.ImpulseDefinition.ImpulseType = Unity.Cinemachine.CinemachineImpulseDefinition.ImpulseTypes.Dissipating;
impulse.ImpulseDefinition.DissipationDistance = 45f;
impulse.ImpulseDefinition.ImpactRadius = 6f;
impulse.ImpulseDefinition.AmplitudeGain = 0.5f;
impulse.ImpulseDefinition.ImpulseDuration = 0.35f;
impulse.DefaultVelocity = UnityEngine.Vector3.down;

var entryGo = new UnityEngine.GameObject("CockpitEntry");
entryGo.transform.SetParent(root, false);
entryGo.transform.localPosition = new UnityEngine.Vector3(0f, 1.4f, 2.1f);
var box = entryGo.AddComponent<UnityEngine.BoxCollider>();
box.isTrigger = true;
box.size = new UnityEngine.Vector3(2.4f, 2.8f, 2.6f);
var entry = entryGo.AddComponent<Gameplay.Entities.Characters.Boss.BossCockpitEntry>();
var control = go.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>();
var eso = new UnityEditor.SerializedObject(entry);
eso.FindProperty("_boss").objectReferenceValue = control;
eso.ApplyModifiedPropertiesWithoutUndo();

var camGo = new UnityEngine.GameObject("PilotCamera");
camGo.transform.SetParent(root, false);
var cam = camGo.AddComponent<Unity.Cinemachine.CinemachineCamera>();
cam.Priority = 20;
var lens = cam.Lens; lens.FieldOfView = 60f; cam.Lens = lens;
camGo.AddComponent<Unity.Cinemachine.CinemachineImpulseListener>();
camGo.SetActive(false);
var pilot = go.AddComponent<Gameplay.Entities.Characters.Boss.BossPilotControl>();
int bossMask = (1 << UnityEngine.LayerMask.NameToLayer("Boss")) | (1 << UnityEngine.LayerMask.NameToLayer("BossLegs"));
int skip = bossMask | (1 << UnityEngine.LayerMask.NameToLayer("Player")) | (1 << UnityEngine.LayerMask.NameToLayer("Debris")) | (1 << 2);
var pso = new UnityEditor.SerializedObject(pilot);
pso.FindProperty("_boss").objectReferenceValue = control;
pso.FindProperty("_camera").objectReferenceValue = cam;
pso.FindProperty("_cameraMask").intValue = 1;
pso.FindProperty("_aimMask").intValue = ~skip;
pso.ApplyModifiedPropertiesWithoutUndo();

var so = new UnityEditor.SerializedObject(control);
so.FindProperty("_footsteps._root").objectReferenceValue = root;
so.FindProperty("_footsteps._container").objectReferenceValue = steps;
so.FindProperty("_footsteps._impulse").objectReferenceValue = impulse;
System.Action<string, UnityEngine.Object[]> setArray = (prop, items) =>
{
    var p = so.FindProperty(prop);
    p.arraySize = items.Length;
    for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
};
setArray("_footsteps._dust", dust);
setArray("_footsteps._dents", dents);
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(go);
UnityEditor.AssetDatabase.SaveAssets();
return "prefab extended; " + impulseInfo + " | decal props: " + props;
