using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

// Round 5 (BossLevel): trees hide when they block the pilot camera, camera further back for the bigger boss,
// axe + extinguisher on the gear table, fire truck switched off (kept in the scene: EntryPoint and cutscenes reference it).
if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
var scene = EditorSceneManager.GetActiveScene();
if (scene.name != "BossLevel") return "wrong scene " + scene.name;
string log = "";

var pilot = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossPilotControl>(FindObjectsInactive.Include);
var trees = new List<Renderer>();
foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    if (r.name == "tree" && r.gameObject.scene == scene) trees.Add(r);
var so = new SerializedObject(pilot);
var list = so.FindProperty("_occluders._occluders");
list.arraySize = trees.Count;
for (int i = 0; i < trees.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = trees[i];
so.FindProperty("_distance").floatValue = 13f;
so.ApplyModifiedProperties();
log += "occluders=" + trees.Count + " ";

var table = GameObject.Find("GearTable").transform;
var axe = GameObject.Find("Axe");
Undo.SetTransformParent(axe.transform, table, "Axe to table");
Undo.RecordObject(axe.transform, "Axe pose");
axe.transform.SetPositionAndRotation(new Vector3(4.85f, 0.82f, -16.02f), Quaternion.Euler(0f, 90f, 90f));
log += "axe moved ";

var wall = GameObject.Find("Extinguisher_Wall");
var ext = (GameObject)Object.Instantiate(wall, table);
ext.name = "Extinguisher_Table";
ext.transform.SetPositionAndRotation(new Vector3(5.85f, 0.79f, -16.05f), Quaternion.Euler(0f, wall.transform.eulerAngles.y, 0f));
Undo.RegisterCreatedObjectUndo(ext, "Extinguisher on table");
log += "extinguisher placed ";

var truck = GameObject.Find("CutsceneTruck");
Undo.RecordObject(truck, "Truck off");
truck.SetActive(false);
log += "truck off ";

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return log + "saved";
