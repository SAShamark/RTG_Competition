var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (UnityEditor.EditorApplication.isPlaying) return "PLAYING - abort";
if (scene.name != "Location") return "active scene is " + scene.name;
bool wasDirty = scene.isDirty;
System.Func<string, UnityEngine.Transform> rootOf = n => { foreach (var g in scene.GetRootGameObjects()) if (g.name == n) return g.transform; return null; };
var characters = rootOf("--- Characters ---");
var cutscenes = rootOf("--- Cutscene ---");
var environment = rootOf("--- Environment ---");
foreach (var n in new[] { "BossMech" }) { var o = characters.Find(n); if (o != null) UnityEngine.Object.DestroyImmediate(o.gameObject); }
foreach (var n in new[] { "Cutscene_BossArrival", "Cutscene_BossBoarding" }) { var o = cutscenes.Find(n); if (o != null) UnityEngine.Object.DestroyImmediate(o.gameObject); }
var oldSmash = environment.Find("--- BossSmashables ---");
if (oldSmash != null) UnityEngine.Object.DestroyImmediate(oldSmash.gameObject);

var spawnPos = new UnityEngine.Vector3(14.25f, 0f, -37.3f);
var bossPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Characters/BossMech.prefab");
var bossGo = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(bossPrefab, characters);
bossGo.transform.SetPositionAndRotation(spawnPos, UnityEngine.Quaternion.identity);
bossGo.SetActive(false);
var boss = bossGo.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>();

System.Func<string, UnityEngine.Transform, UnityEngine.Vector3, UnityEngine.Transform> point = (name, parent, pos) =>
{
    var t = new UnityEngine.GameObject(name).transform;
    t.SetParent(parent, false);
    t.position = pos;
    return t;
};
System.Func<string, UnityEngine.Transform, Unity.Cinemachine.CinemachineCamera> makeCam = (name, parent) =>
{
    var g = new UnityEngine.GameObject(name);
    g.transform.SetParent(parent, false);
    var c = g.AddComponent<Unity.Cinemachine.CinemachineCamera>();
    c.Priority = 30;
    g.AddComponent<Unity.Cinemachine.CinemachineImpulseListener>();
    g.SetActive(false);
    return c;
};
System.Func<UnityEngine.GameObject, UnityEngine.Playables.PlayableDirector> makeDirector = g =>
{
    var d = g.AddComponent<UnityEngine.Playables.PlayableDirector>();
    d.playOnAwake = false;
    d.extrapolationMode = UnityEngine.Playables.DirectorWrapMode.None;
    return d;
};

// ---------- smashables ----------
var smashRoot = new UnityEngine.GameObject("--- BossSmashables ---").transform;
smashRoot.SetParent(environment, false);
int debrisLayer = UnityEngine.LayerMask.NameToLayer("Debris");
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
System.Func<string, UnityEngine.Vector3, float, System.Collections.Generic.List<UnityEngine.GameObject>, int> makeSmash = (name, pos, radius, objects) =>
{
    var s = point(name, smashRoot, pos).gameObject.AddComponent<Gameplay.Entities.Characters.Boss.BossSmashable>();
    var so2 = new UnityEditor.SerializedObject(s);
    var pieces = so2.FindProperty("_pieces");
    var intact = so2.FindProperty("_intactColliders");
    pieces.arraySize = objects.Count;
    int intactCount = 0;
    for (int i = 0; i < objects.Count; i++)
    {
        pieces.GetArrayElementAtIndex(i).objectReferenceValue = makePiece(objects[i]);
        foreach (var col in objects[i].GetComponents<UnityEngine.Collider>())
        {
            intact.arraySize = intactCount + 1;
            intact.GetArrayElementAtIndex(intactCount++).objectReferenceValue = col;
        }
    }
    so2.FindProperty("_radius").floatValue = radius;
    so2.ApplyModifiedPropertiesWithoutUndo();
    return objects.Count;
};
var fence = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsInactive.Exclude))
{
    if (r.transform.parent == null || r.transform.parent.name != "Railing" || !r.enabled) continue;
    var b = r.bounds;
    if (b.center.x > 8.0f && b.center.x < 20.45f && b.center.z < -33.2f && b.center.z > -33.7f && b.max.y < 1.6f) fence.Add(r.gameObject);
}
var busStop = UnityEngine.GameObject.Find("BusStop").transform;
var shelter = new System.Collections.Generic.List<UnityEngine.GameObject> { busStop.Find("bus-stop").gameObject, busStop.Find("bus-stop-sign").gameObject };
var bike = new System.Collections.Generic.List<UnityEngine.GameObject> { busStop.Find("bike-old").gameObject };
int fenceCount = makeSmash("Smash_Fence", new UnityEngine.Vector3(14.25f, 0.5f, -33.45f), 2.9f, fence);
makeSmash("Smash_BusStop", new UnityEngine.Vector3(14.2f, 1f, -26.9f), 3.2f, shelter);
makeSmash("Smash_Bike", new UnityEngine.Vector3(10.6f, 0.4f, -31.6f), 1.9f, bike);
var smashables = smashRoot.GetComponentsInChildren<Gameplay.Entities.Characters.Boss.BossSmashable>();

// ---------- arrival cutscene ----------
var arrivalGo = new UnityEngine.GameObject("Cutscene_BossArrival");
arrivalGo.transform.SetParent(cutscenes, false);
var arrivalDirector = makeDirector(arrivalGo);
var arrival = arrivalGo.AddComponent<Gameplay.Cinematics.BossArrivalCutscene>();
var arrivalCam = makeCam("ArrivalCam", arrivalGo.transform);
var spawn = point("Spawn", arrivalGo.transform, spawnPos);
var path0 = point("Path_0", arrivalGo.transform, new UnityEngine.Vector3(15.2f, 0f, -29.5f));
var path1 = point("Path_1", arrivalGo.transform, new UnityEngine.Vector3(15.5f, 0f, -21.5f));
var shotData = new[]
{
    new { name = "Corner", from = new UnityEngine.Vector3(6.6f, 0.45f, -32.85f), to = new UnityEngine.Vector3(6.95f, 0.5f, -32.8f), look = (UnityEngine.Vector3?)new UnityEngine.Vector3(12.6f, 0.95f, -33.0f), move = 5f, fov = 40f, until = 5.2f },
    new { name = "Front", from = new UnityEngine.Vector3(13.4f, 0.7f, -22.6f), to = new UnityEngine.Vector3(13.9f, 1.4f, -20.6f), look = (UnityEngine.Vector3?)null, move = 6f, fov = 48f, until = 10.8f },
    new { name = "Side", from = new UnityEngine.Vector3(5.2f, 1.35f, -17.0f), to = new UnityEngine.Vector3(5.9f, 1.6f, -16.6f), look = (UnityEngine.Vector3?)null, move = 7f, fov = 42f, until = 999f },
};
var aso = new UnityEditor.SerializedObject(arrival);
aso.FindProperty("_director").objectReferenceValue = arrivalDirector;
aso.FindProperty("_boss").objectReferenceValue = boss;
aso.FindProperty("_camera").objectReferenceValue = arrivalCam;
aso.FindProperty("_spawn").objectReferenceValue = spawn;
var pathProp = aso.FindProperty("_path");
pathProp.arraySize = 2;
pathProp.GetArrayElementAtIndex(0).objectReferenceValue = path0;
pathProp.GetArrayElementAtIndex(1).objectReferenceValue = path1;
var shotsProp = aso.FindProperty("_shots");
shotsProp.arraySize = shotData.Length;
for (int i = 0; i < shotData.Length; i++)
{
    var sd = shotData[i];
    var holder = point("Shot_" + sd.name, arrivalGo.transform, sd.from);
    var el = shotsProp.GetArrayElementAtIndex(i);
    el.FindPropertyRelative("_from").objectReferenceValue = point("From", holder, sd.from);
    el.FindPropertyRelative("_to").objectReferenceValue = point("To", holder, sd.to);
    el.FindPropertyRelative("_lookAt").objectReferenceValue = sd.look.HasValue ? point("LookAt", holder, sd.look.Value) : null;
    el.FindPropertyRelative("_moveTime").floatValue = sd.move;
    el.FindPropertyRelative("_fieldOfView").floatValue = sd.fov;
    el.FindPropertyRelative("_untilDistance").floatValue = sd.until;
}
var smashProp = aso.FindProperty("_smashables");
smashProp.arraySize = smashables.Length;
for (int i = 0; i < smashables.Length; i++) smashProp.GetArrayElementAtIndex(i).objectReferenceValue = smashables[i];
aso.ApplyModifiedPropertiesWithoutUndo();

// ---------- boarding cutscene ----------
var boardGo = new UnityEngine.GameObject("Cutscene_BossBoarding");
boardGo.transform.SetParent(cutscenes, false);
var boardDirector = makeDirector(boardGo);
var boarding = boardGo.AddComponent<Gameplay.Cinematics.BossBoardingCutscene>();
var boardCam = makeCam("BoardingCam", boardGo.transform);
var bso = new UnityEditor.SerializedObject(boarding);
bso.FindProperty("_director").objectReferenceValue = boardDirector;
bso.FindProperty("_boss").objectReferenceValue = boss;
bso.FindProperty("_camera").objectReferenceValue = boardCam;
bso.ApplyModifiedPropertiesWithoutUndo();

// ---------- wiring ----------
var entryPoint = UnityEngine.Object.FindAnyObjectByType<EntryPoint>();
var eso = new UnityEditor.SerializedObject(entryPoint);
string basePath = "_gameManager._gameplay.";
var arrivalProp = eso.FindProperty(basePath + "_cinematics._bossArrival");
if (arrivalProp == null) return "cinematics property not found";
arrivalProp.objectReferenceValue = arrival;
eso.FindProperty(basePath + "_bossRide._boss").objectReferenceValue = boss;
eso.FindProperty(basePath + "_bossRide._entry").objectReferenceValue = bossGo.GetComponentInChildren<Gameplay.Entities.Characters.Boss.BossCockpitEntry>(true);
eso.FindProperty(basePath + "_bossRide._pilot").objectReferenceValue = bossGo.GetComponent<Gameplay.Entities.Characters.Boss.BossPilotControl>();
eso.FindProperty(basePath + "_bossRide._boarding").objectReferenceValue = boarding;
eso.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "location set up; wasDirty=" + wasDirty + " fencePieces=" + fenceCount + " smashables=" + smashables.Length;
