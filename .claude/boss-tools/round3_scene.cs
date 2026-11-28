if (UnityEditor.EditorApplication.isPlaying) return "PLAYING - abort";
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.name != "Location") return "active scene is " + scene.name;
int debrisLayer = UnityEngine.LayerMask.NameToLayer("Debris");
var smashRoot = UnityEngine.GameObject.Find("--- BossSmashables ---").transform;
var tyre = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/VFX/Smoke/VFX_TyreSmoke.prefab");
UnityEngine.ParticleSystem smokeSource = null;
foreach (var ps in tyre.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) if (ps.name == "Smoke") smokeSource = ps;
var sparksPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/VFX/Impact/VFX_MetalSparks.prefab");
var cubeMesh = UnityEngine.Resources.GetBuiltinResource<UnityEngine.Mesh>("Cube.fbx");

System.Func<UnityEngine.GameObject, UnityEngine.Rigidbody> makePiece = g =>
{
    UnityEditor.GameObjectUtility.SetStaticEditorFlags(g, 0);
    var body = g.GetComponent<UnityEngine.Rigidbody>();
    if (body == null) body = g.AddComponent<UnityEngine.Rigidbody>();
    body.isKinematic = true;
    var mesh = g.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
    var size = UnityEngine.Vector3.Scale(mesh.bounds.size, g.transform.lossyScale);
    body.mass = UnityEngine.Mathf.Clamp(size.x * size.y * size.z * 400f, 2f, 300f);
    var old = g.transform.Find("DebrisCollider");
    if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var c = new UnityEngine.GameObject("DebrisCollider");
    c.layer = debrisLayer;
    c.transform.SetParent(g.transform, false);
    var box = c.AddComponent<UnityEngine.BoxCollider>();
    box.center = mesh.bounds.center;
    box.size = UnityEngine.Vector3.Max(mesh.bounds.size, UnityEngine.Vector3.one * 0.04f);
    return body;
};
System.Func<UnityEngine.Transform, string, float, int, float, float, UnityEngine.ParticleSystem> makeSmoke = (parent, name, height, count, size, speed) =>
{
    var old = parent.Find(name);
    if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var g = new UnityEngine.GameObject(name);
    g.transform.SetParent(parent, false);
    g.transform.localPosition = new UnityEngine.Vector3(0f, height, 0f);
    var ps = g.AddComponent<UnityEngine.ParticleSystem>();
    UnityEditor.EditorUtility.CopySerialized(smokeSource, ps);
    UnityEditor.EditorUtility.CopySerialized(smokeSource.GetComponent<UnityEngine.ParticleSystemRenderer>(), g.GetComponent<UnityEngine.ParticleSystemRenderer>());
    var main = ps.main;
    main.loop = false; main.playOnAwake = false; main.duration = 1f;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(2f, 3.6f);
    main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(size * 0.6f, size);
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    main.maxParticles = count * 3;
    var em = ps.emission; em.rateOverTime = 0f; em.rateOverDistance = 0f;
    em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)count) });
    var sh = ps.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 0.8f; sh.radiusThickness = 0.4f;
    sh.rotation = new UnityEngine.Vector3(90f, 0f, 0f); sh.position = UnityEngine.Vector3.zero; sh.scale = UnityEngine.Vector3.one;
    var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.dampen = 0.08f; lim.limit = 0.6f;
    return ps;
};
System.Func<UnityEngine.Transform, float, UnityEngine.ParticleSystem> makeSparks = (parent, height) =>
{
    var old = parent.Find("Sparks");
    if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var g = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(sparksPrefab, parent);
    g.name = "Sparks";
    g.transform.localPosition = new UnityEngine.Vector3(0f, height, 0f);
    g.transform.localScale = UnityEngine.Vector3.one * 2.2f;
    foreach (var ps in g.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) { var m = ps.main; m.playOnAwake = false; }
    return g.GetComponentInChildren<UnityEngine.ParticleSystem>(true);
};
System.Action<UnityEditor.SerializedObject, UnityEngine.Object[]> setBursts = (sso, items) =>
{
    var p = sso.FindProperty("_bursts");
    p.arraySize = items.Length;
    for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
};

// ---------- fence: progressive break, rails cut into segments ----------
var fence = UnityEngine.GameObject.Find("Smash_Fence").GetComponent<Gameplay.Entities.Characters.Boss.BossSmashable>();
var fso = new UnityEditor.SerializedObject(fence);
var fpieces = fso.FindProperty("_pieces");
var bodies = new System.Collections.Generic.List<UnityEngine.Rigidbody>();
var oldSegments = fence.transform.Find("RailSegments");
if (oldSegments != null) UnityEngine.Object.DestroyImmediate(oldSegments.gameObject);
var segRoot = new UnityEngine.GameObject("RailSegments").transform;
segRoot.SetParent(fence.transform, false);
int rails = 0;
for (int i = 0; i < fpieces.arraySize; i++)
{
    var body = (UnityEngine.Rigidbody)fpieces.GetArrayElementAtIndex(i).objectReferenceValue;
    if (body == null || body.transform.IsChildOf(segRoot)) continue;
    var renderer = body.GetComponent<UnityEngine.MeshRenderer>();
    var b = renderer.bounds;
    if (b.size.x < 4f) { bodies.Add(body); continue; }
    rails++;
    int count = UnityEngine.Mathf.CeilToInt(b.size.x / 1.5f);
    float length = b.size.x / count;
    for (int k = 0; k < count; k++)
    {
        var seg = new UnityEngine.GameObject("RailSegment");
        seg.transform.SetParent(segRoot, false);
        seg.transform.position = new UnityEngine.Vector3(b.min.x + length * (k + 0.5f), b.center.y, b.center.z);
        seg.transform.localScale = new UnityEngine.Vector3(length, b.size.y, b.size.z);
        seg.AddComponent<UnityEngine.MeshFilter>().sharedMesh = cubeMesh;
        seg.AddComponent<UnityEngine.MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
        bodies.Add(makePiece(seg));
    }
    body.gameObject.SetActive(false);
}
fpieces.arraySize = bodies.Count;
for (int i = 0; i < bodies.Count; i++) fpieces.GetArrayElementAtIndex(i).objectReferenceValue = bodies[i];
fso.FindProperty("_radius").floatValue = 8f;
fso.FindProperty("_isProgressive").boolValue = true;
fso.FindProperty("_pieceReach").floatValue = 1.6f;
fso.FindProperty("_push").floatValue = 6.5f;
fso.FindProperty("_lift").floatValue = 4.5f;
fso.FindProperty("_scatter").floatValue = 2.5f;
fso.FindProperty("_spin").floatValue = 10f;
fso.FindProperty("_falloffDistance").floatValue = 2.5f;
setBursts(fso, new UnityEngine.Object[] { makeSparks(fence.transform, 0.2f), makeSmoke(fence.transform, "Dust", -0.3f, 10, 1.6f, 3f) });
fso.ApplyModifiedPropertiesWithoutUndo();

// ---------- bus stop and bike ----------
var stop = UnityEngine.GameObject.Find("Smash_BusStop").GetComponent<Gameplay.Entities.Characters.Boss.BossSmashable>();
var sso2 = new UnityEditor.SerializedObject(stop);
sso2.FindProperty("_radius").floatValue = 3.4f;
sso2.FindProperty("_breaksOnBody").boolValue = true;
sso2.FindProperty("_push").floatValue = 7f;
sso2.FindProperty("_lift").floatValue = 5.5f;
sso2.FindProperty("_scatter").floatValue = 3f;
sso2.FindProperty("_spin").floatValue = 8f;
sso2.FindProperty("_falloffDistance").floatValue = 5f;
setBursts(sso2, new UnityEngine.Object[] { makeSparks(stop.transform, 0.4f), makeSmoke(stop.transform, "Dust", -0.7f, 26, 2.8f, 5f) });
sso2.ApplyModifiedPropertiesWithoutUndo();
var bike = UnityEngine.GameObject.Find("Smash_Bike").GetComponent<Gameplay.Entities.Characters.Boss.BossSmashable>();
var bso = new UnityEditor.SerializedObject(bike);
bso.FindProperty("_spin").floatValue = 12f;
bso.FindProperty("_lift").floatValue = 5f;
setBursts(bso, new UnityEngine.Object[] { makeSparks(bike.transform, 0.1f) });
bso.ApplyModifiedPropertiesWithoutUndo();

// ---------- poles: every tall thin street prop ----------
var oldPoles = smashRoot.Find("Poles");
if (oldPoles != null) UnityEngine.Object.DestroyImmediate(oldPoles.gameObject);
var poles = new UnityEngine.GameObject("Poles").transform;
poles.SetParent(smashRoot, false);
var names = new System.Text.StringBuilder();
int poleCount = 0;
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsInactive.Exclude))
{
    string n = r.name.ToLower();
    bool isProp = n.Contains("lamp") || n.Contains("sign") || n.Contains("pole") || n.Contains("bollard") || n.Contains("hydrant") || n.Contains("trash") || n.Contains("bin") || n.Contains("bench") || n.Contains("barrier") || n.Contains("cone");
    if (!isProp || !r.enabled || r.transform.IsChildOf(smashRoot) || r.GetComponent<UnityEngine.MeshFilter>() == null) continue;
    var b = r.bounds;
    if (b.center.x < -24f || b.center.x > 32f || b.center.z < -33f || b.center.z > -9f) continue;
    if (b.size.x > 3.5f || b.size.z > 3.5f) continue;
    var colliders = r.GetComponents<UnityEngine.Collider>();
    if (colliders.Length == 0 || r.GetComponent<Gameplay.Entities.Characters.Boss.BossSmashable>() != null) continue;
    bool isTaken = false;
    foreach (var existing in smashRoot.GetComponentsInChildren<Gameplay.Entities.Characters.Boss.BossSmashable>())
    {
        var eso = new UnityEditor.SerializedObject(existing);
        var ep = eso.FindProperty("_pieces");
        for (int i = 0; i < ep.arraySize; i++) if (ep.GetArrayElementAtIndex(i).objectReferenceValue == r.GetComponent<UnityEngine.Rigidbody>() && r.GetComponent<UnityEngine.Rigidbody>() != null) isTaken = true;
    }
    if (isTaken) continue;
    var holder = new UnityEngine.GameObject("Smash_" + r.name);
    holder.transform.SetParent(poles, false);
    holder.transform.position = new UnityEngine.Vector3(b.center.x, 0.5f, b.center.z);
    var smash = holder.AddComponent<Gameplay.Entities.Characters.Boss.BossSmashable>();
    var pso = new UnityEditor.SerializedObject(smash);
    var pp = pso.FindProperty("_pieces");
    pp.arraySize = 1;
    pp.GetArrayElementAtIndex(0).objectReferenceValue = makePiece(r.gameObject);
    var ic = pso.FindProperty("_intactColliders");
    ic.arraySize = colliders.Length;
    for (int i = 0; i < colliders.Length; i++) ic.GetArrayElementAtIndex(i).objectReferenceValue = colliders[i];
    bool isTall = b.size.y > 2.2f;
    pso.FindProperty("_radius").floatValue = 0.6f + UnityEngine.Mathf.Max(b.extents.x, b.extents.z);
    pso.FindProperty("_breaksOnBody").boolValue = true;
    pso.FindProperty("_push").floatValue = isTall ? 2.8f : 4.5f;
    pso.FindProperty("_lift").floatValue = isTall ? 0.8f : 3f;
    pso.FindProperty("_scatter").floatValue = 0.5f;
    pso.FindProperty("_spin").floatValue = isTall ? 1.5f : 5f;
    pso.ApplyModifiedPropertiesWithoutUndo();
    poleCount++;
    if (names.Length < 600) names.Append(r.name + " ");
}

// ---------- hero step ----------
var arrivalGo = UnityEngine.GameObject.Find("Cutscene_BossArrival");
foreach (var n in new[] { "HeroLine", "HeroImpact" }) { var o = arrivalGo.transform.Find(n); if (o != null) UnityEngine.Object.DestroyImmediate(o.gameObject); }
var line = new UnityEngine.GameObject("HeroLine").transform;
line.SetParent(arrivalGo.transform, false);
line.SetPositionAndRotation(new UnityEngine.Vector3(14.25f, 0f, -34.5f), UnityEngine.Quaternion.identity);
var impact = new UnityEngine.GameObject("HeroImpact").transform;
impact.SetParent(arrivalGo.transform, false);
var shock = makeSmoke(impact, "Shockwave", 0.1f, 70, 4.2f, 11f);
var shockMain = shock.main; shockMain.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(2.6f, 4.5f);
var shockShape = shock.shape; shockShape.radius = 1.1f;
var column = makeSmoke(impact, "Column", 0.1f, 26, 3.2f, 2.5f);
var colVel = column.velocityOverLifetime; colVel.enabled = true; colVel.space = UnityEngine.ParticleSystemSimulationSpace.World;
colVel.x = new UnityEngine.ParticleSystem.MinMaxCurve(0f); colVel.z = new UnityEngine.ParticleSystem.MinMaxCurve(0f); colVel.y = new UnityEngine.ParticleSystem.MinMaxCurve(1.2f, 3.5f);
string debrisMatPath = "Assets/Contents/VFX/Boss/M_BossDebris.mat";
var debrisMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(debrisMatPath);
if (debrisMat == null) { debrisMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); debrisMat.SetColor("_BaseColor", new UnityEngine.Color(0.36f, 0.31f, 0.29f)); UnityEditor.AssetDatabase.CreateAsset(debrisMat, debrisMatPath); }
var chunkGo = new UnityEngine.GameObject("Chunks");
chunkGo.transform.SetParent(impact, false);
var chunks = chunkGo.AddComponent<UnityEngine.ParticleSystem>();
var cr = chunkGo.GetComponent<UnityEngine.ParticleSystemRenderer>();
cr.renderMode = UnityEngine.ParticleSystemRenderMode.Mesh; cr.mesh = cubeMesh; cr.sharedMaterial = debrisMat; cr.alignment = UnityEngine.ParticleSystemRenderSpace.World;
var cm = chunks.main;
cm.playOnAwake = false; cm.loop = false; cm.duration = 1f;
cm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(2.2f, 3.6f);
cm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(4f, 13f);
cm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.07f, 0.34f);
cm.startRotation3D = true;
cm.startRotationX = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f); cm.startRotationY = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f); cm.startRotationZ = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f);
cm.gravityModifier = 1.7f; cm.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World; cm.maxParticles = 120;
var ce = chunks.emission; ce.rateOverTime = 0f; ce.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)70) });
var cs = chunks.shape; cs.shapeType = UnityEngine.ParticleSystemShapeType.Cone; cs.angle = 62f; cs.radius = 0.9f; cs.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
var crot = chunks.rotationOverLifetime; crot.enabled = true; crot.separateAxes = true;
crot.x = new UnityEngine.ParticleSystem.MinMaxCurve(-6f, 6f); crot.y = new UnityEngine.ParticleSystem.MinMaxCurve(-6f, 6f); crot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-6f, 6f);
var ccol = chunks.collision; ccol.enabled = true; ccol.type = UnityEngine.ParticleSystemCollisionType.World; ccol.collidesWith = 1; ccol.bounce = 0.25f; ccol.dampen = 0.4f; ccol.quality = UnityEngine.ParticleSystemCollisionQuality.Medium;
var heroSparks = makeSparks(impact, 0.2f);
heroSparks.transform.localScale = UnityEngine.Vector3.one * 4f;
var boss = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>(UnityEngine.FindObjectsInactive.Include);
var arrival = arrivalGo.GetComponent<Gameplay.Cinematics.BossArrivalCutscene>();
var aso = new UnityEditor.SerializedObject(arrival);
aso.FindProperty("_heroStep._line").objectReferenceValue = line;
aso.FindProperty("_heroStep._impulse").objectReferenceValue = boss.GetComponent<Unity.Cinemachine.CinemachineImpulseSource>();
var hb = aso.FindProperty("_heroStep._bursts");
var heroItems = new UnityEngine.Object[] { shock, column, chunks, heroSparks };
hb.arraySize = heroItems.Length;
for (int i = 0; i < heroItems.Length; i++) hb.GetArrayElementAtIndex(i).objectReferenceValue = heroItems[i];
var all = smashRoot.GetComponentsInChildren<Gameplay.Entities.Characters.Boss.BossSmashable>(true);
var sp = aso.FindProperty("_smashables");
sp.arraySize = 3;
sp.GetArrayElementAtIndex(0).objectReferenceValue = fence;
sp.GetArrayElementAtIndex(1).objectReferenceValue = stop;
sp.GetArrayElementAtIndex(2).objectReferenceValue = bike;
aso.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "fence pieces=" + bodies.Count + " rails cut=" + rails + " poles=" + poleCount + " [" + names + "] smashables=" + all.Length;
