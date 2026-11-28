if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING - abort";
UnityEditor.AssetDatabase.Refresh();
string fbx = "Assets/Contents/Meshes/BossMech.fbx";
var model = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(fbx);
string take = model.defaultClipAnimations[0].takeName;
var names = new[] { "Idle", "Walk", "CockpitOpen", "CockpitWait", "CockpitClose", "Fire_L", "Fire_R", "HatchOpen", "HatchClose", "WalkInPlace", "ModeToWater", "ModeToFire" };
var starts = new[] { 10, 140, 200, 320, 420, 540, 570, 600, 640, 690, 770, 820 };
var ends = new[] { 130, 194, 310, 410, 530, 564, 594, 630, 670, 744, 812, 862 };
var loops = new[] { true, true, false, true, false, false, false, false, false, true, false, false };
var clips = new UnityEditor.ModelImporterClipAnimation[names.Length];
for (int i = 0; i < names.Length; i++)
{
    var c = new UnityEditor.ModelImporterClipAnimation();
    c.name = names[i]; c.takeName = take; c.firstFrame = starts[i]; c.lastFrame = ends[i]; c.loopTime = loops[i]; c.loop = loops[i];
    c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true;
    c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
    if (names[i].StartsWith("Mode") || names[i].StartsWith("Hatch")) { c.hasAdditiveReferencePose = true; c.additiveReferencePoseFrame = 0f; }
    clips[i] = c;
}
model.clipAnimations = clips;
model.SaveAndReimport();
var found = new System.Collections.Generic.Dictionary<string, UnityEngine.AnimationClip>();
foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbx)) { var clip = a as UnityEngine.AnimationClip; if (clip != null && !clip.name.StartsWith("__")) found[clip.name] = clip; }

// controller: add the Mode layer only
var ctrl = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Contents/Animations/Boss/BossMech.controller");
string log = "clips=" + found.Count;
bool hasParam = false; foreach (var p in ctrl.parameters) if (p.name == "Water") hasParam = true;
if (!hasParam) ctrl.AddParameter("Water", UnityEngine.AnimatorControllerParameterType.Bool);
int idx = -1; for (int i = 0; i < ctrl.layers.Length; i++) if (ctrl.layers[i].name == "Mode") idx = i;
if (idx >= 0) ctrl.RemoveLayer(idx);
ctrl.AddLayer("Mode");
var layers = ctrl.layers;
var layer = layers[layers.Length - 1];
layer.blendingMode = UnityEditor.Animations.AnimatorLayerBlendingMode.Additive;
layer.defaultWeight = 1f;
ctrl.layers = layers;
var sm = layer.stateMachine;
var fire = sm.AddState("Fire");
var toWater = sm.AddState("ModeToWater"); toWater.motion = found["ModeToWater"];
var toFire = sm.AddState("ModeToFire"); toFire.motion = found["ModeToFire"];
sm.defaultState = fire;
System.Func<UnityEditor.Animations.AnimatorState, UnityEditor.Animations.AnimatorState, float, bool, UnityEditor.Animations.AnimatorStateTransition> link = (from, to, duration, exit) => { var t = from.AddTransition(to); t.hasFixedDuration = true; t.duration = duration; t.hasExitTime = exit; t.exitTime = 1f; return t; };
link(fire, toWater, 0f, false).AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Water");
link(toWater, toFire, 0.1f, false).AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0f, "Water");
link(toFire, toWater, 0.1f, false).AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Water");
link(toFire, fire, 0f, true).AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0f, "Water");
UnityEditor.EditorUtility.SetDirty(ctrl);

// prefab: drop the visor, register the new renderers for the mode colour
System.Func<UnityEngine.Transform, string, UnityEngine.Transform> find = null;
find = (t, n) => { if (t.name == n) return t; foreach (UnityEngine.Transform c in t) { var r = find(c, n); if (r != null) return r; } return null; };
var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Contents/Prefabs/Characters/BossMech.prefab");
var face = find(root.transform, "FaceRig"); if (face != null) UnityEngine.Object.DestroyImmediate(face.gameObject);
var so = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>());
var arr = so.FindProperty("_modeVisual._renderers");
var have = new System.Collections.Generic.HashSet<UnityEngine.Object>(); for (int i = 0; i < arr.arraySize; i++) have.Add(arr.GetArrayElementAtIndex(i).objectReferenceValue);
var shared = ((UnityEngine.Renderer)arr.GetArrayElementAtIndex(0).objectReferenceValue).sharedMaterial;
int added = 0;
foreach (var r in find(root.transform, "Model").GetComponentsInChildren<UnityEngine.MeshRenderer>(true))
{
    if (!(r.name.StartsWith("Nozzle_") || r.name.StartsWith("ModeFlap_") || r.name.StartsWith("ModeTank_")) || have.Contains(r)) continue;
    r.sharedMaterial = shared;
    arr.arraySize++; arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = r; added++;
}
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, "Assets/Contents/Prefabs/Characters/BossMech.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
UnityEditor.AssetDatabase.DeleteAsset("Assets/Contents/Materials/M_BossVisor_Eye.mat");
UnityEditor.AssetDatabase.SaveAssets();
return log + " layers=" + ctrl.layers.Length + " renderersAdded=" + added + " mat=" + shared.name;
