using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// (1) blaze particles never auto-play (the strike lights them when fires exist);
// (2) BossLevel: the second smashable traffic cone lost its piece object -> rebuilt from the working cone.
if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
string log = "";
foreach (var path in new[] { "Assets/Contents/Prefabs/Boss/BossRocketBarrage.prefab", "Assets/Contents/Prefabs/Boss/BossMeteorImpact.prefab" })
{
    var root = PrefabUtility.LoadPrefabContents(path);
    var so = new SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>());
    var list = so.FindProperty("_blaze");
    int n = 0;
    for (int i = 0; i < list.arraySize; i++)
    {
        var ps = (ParticleSystem)list.GetArrayElementAtIndex(i).objectReferenceValue;
        var main = ps.main;
        main.playOnAwake = false;
        n++;
    }
    PrefabUtility.SaveAsPrefabAsset(root, path);
    PrefabUtility.UnloadPrefabContents(root);
    log += System.IO.Path.GetFileNameWithoutExtension(path) + " blaze playOnAwake off x" + n + "; ";
}

var scene = EditorSceneManager.GetActiveScene();
if (scene.name != "BossLevel") return log + " wrong scene " + scene.name;
Gameplay.Entities.Characters.Boss.BossSmashable broken = null, working = null;
foreach (var s in Object.FindObjectsByType<Gameplay.Entities.Characters.Boss.BossSmashable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    if (s.name != "Smash_traffic-cone") continue;
    var p = new SerializedObject(s).FindProperty("_pieces");
    if (p.arraySize > 0 && p.GetArrayElementAtIndex(0).objectReferenceValue == null) broken = s; else working = s;
}
if (broken == null) return log + " no broken cone";
var wso = new SerializedObject(working);
var piece = (Rigidbody)wso.FindProperty("_pieces").GetArrayElementAtIndex(0).objectReferenceValue;
var copy = (GameObject)PrefabUtility.InstantiatePrefab(PrefabUtility.GetCorrespondingObjectFromSource(piece.gameObject), piece.transform.parent);
if (copy == null) copy = Object.Instantiate(piece.gameObject, piece.transform.parent);
Undo.RegisterCreatedObjectUndo(copy, "Restore cone");
copy.name = piece.gameObject.name;
copy.transform.localRotation = piece.transform.localRotation;
copy.transform.localScale = piece.transform.localScale;
Vector3 at = broken.transform.position;
copy.transform.position = new Vector3(at.x, piece.transform.position.y, at.z);
var rb = copy.GetComponent<Rigidbody>();
if (rb == null)
{
    rb = copy.AddComponent<Rigidbody>();
    EditorUtility.CopySerialized(piece, rb);
}
var bso = new SerializedObject(broken);
bso.FindProperty("_pieces").GetArrayElementAtIndex(0).objectReferenceValue = rb;
var intact = bso.FindProperty("_intactColliders");
intact.arraySize = 1;
intact.GetArrayElementAtIndex(0).objectReferenceValue = copy.GetComponentInChildren<Collider>();
bso.ApplyModifiedProperties();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return log + " cone restored at " + copy.transform.position.ToString("F1") + " parent=" + (copy.transform.parent ? copy.transform.parent.name : "-");
