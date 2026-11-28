string fbx = "Assets/Contents/Meshes/BossMech.fbx";
var clips = new System.Collections.Generic.Dictionary<string, UnityEngine.AnimationClip>();
foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbx))
{
    var clip = a as UnityEngine.AnimationClip;
    if (clip != null && !clip.name.StartsWith("__")) clips[clip.name] = clip;
}
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Contents/Animations/Boss")) UnityEditor.AssetDatabase.CreateFolder("Assets/Contents/Animations", "Boss");
string path = "Assets/Contents/Animations/Boss/BossMech.controller";
var ctrl = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path);
if (ctrl == null) ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
while (ctrl.layers.Length > 1) ctrl.RemoveLayer(ctrl.layers.Length - 1);
while (ctrl.parameters.Length > 0) ctrl.RemoveParameter(0);
var baseSm = ctrl.layers[0].stateMachine;
foreach (var st in baseSm.states) baseSm.RemoveState(st.state);
foreach (var tr in baseSm.anyStateTransitions) baseSm.RemoveAnyStateTransition(tr);

ctrl.AddParameter("Moving", UnityEngine.AnimatorControllerParameterType.Bool);
ctrl.AddParameter(new UnityEngine.AnimatorControllerParameter { name = "WalkSpeed", type = UnityEngine.AnimatorControllerParameterType.Float, defaultFloat = 1f });
ctrl.AddParameter(new UnityEngine.AnimatorControllerParameter { name = "Stride", type = UnityEngine.AnimatorControllerParameterType.Float, defaultFloat = 1f });
ctrl.AddParameter("Cockpit", UnityEngine.AnimatorControllerParameterType.Bool);
ctrl.AddParameter("Hatches", UnityEngine.AnimatorControllerParameterType.Bool);
ctrl.AddParameter("FireL", UnityEngine.AnimatorControllerParameterType.Trigger);
ctrl.AddParameter("FireR", UnityEngine.AnimatorControllerParameterType.Trigger);

System.Func<UnityEditor.Animations.AnimatorState, UnityEditor.Animations.AnimatorState, float, bool, UnityEditor.Animations.AnimatorStateTransition> link = (from, to, duration, exit) =>
{
    var t = from.AddTransition(to);
    t.hasFixedDuration = true;
    t.duration = duration;
    t.hasExitTime = exit;
    t.exitTime = 1f;
    return t;
};
var If = UnityEditor.Animations.AnimatorConditionMode.If;
var IfNot = UnityEditor.Animations.AnimatorConditionMode.IfNot;

var idle = baseSm.AddState("Idle"); idle.motion = clips["Idle"];
foreach (var sub in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)) { if (sub is UnityEditor.Animations.BlendTree) UnityEngine.Object.DestroyImmediate(sub, true); }
var tree = new UnityEditor.Animations.BlendTree { name = "WalkStride", blendType = UnityEditor.Animations.BlendTreeType.Simple1D, blendParameter = "Stride", useAutomaticThresholds = false, hideFlags = UnityEngine.HideFlags.HideInHierarchy };
UnityEditor.AssetDatabase.AddObjectToAsset(tree, ctrl);
tree.AddChild(clips["WalkInPlace"], 0f);
tree.AddChild(clips["Walk"], 1f);
var walk = baseSm.AddState("Walk"); walk.motion = tree; walk.speedParameterActive = true; walk.speedParameter = "WalkSpeed";
var open = baseSm.AddState("CockpitOpen"); open.motion = clips["CockpitOpen"];
var wait = baseSm.AddState("CockpitWait"); wait.motion = clips["CockpitWait"];
var close = baseSm.AddState("CockpitClose"); close.motion = clips["CockpitClose"];
baseSm.defaultState = idle;
link(idle, walk, 0.45f, false).AddCondition(If, 0f, "Moving");
link(walk, idle, 0.6f, false).AddCondition(IfNot, 0f, "Moving");
link(idle, open, 0.35f, false).AddCondition(If, 0f, "Cockpit");
link(open, wait, 0.1f, true);
link(wait, close, 0.2f, false).AddCondition(IfNot, 0f, "Cockpit");
link(close, idle, 0.2f, true);

System.Func<string, UnityEditor.Animations.AnimatorStateMachine> additive = name =>
{
    ctrl.AddLayer(name);
    var layers = ctrl.layers;
    var layer = layers[layers.Length - 1];
    layer.blendingMode = UnityEditor.Animations.AnimatorLayerBlendingMode.Additive;
    layer.defaultWeight = 1f;
    ctrl.layers = layers;
    return layer.stateMachine;
};
foreach (var side in new[] { "L", "R" })
{
    var sm = additive("Fire" + side);
    var none = sm.AddState("None");
    var shot = sm.AddState("Fire_" + side); shot.motion = clips["Fire_" + side];
    sm.defaultState = none;
    var any = sm.AddAnyStateTransition(shot);
    any.hasFixedDuration = true; any.duration = 0.02f; any.hasExitTime = false; any.canTransitionToSelf = true;
    any.AddCondition(If, 0f, "Fire" + side);
    link(shot, none, 0.05f, true);
}
var hatch = additive("Hatches");
var closed = hatch.AddState("Closed");
var hatchOpen = hatch.AddState("HatchOpen"); hatchOpen.motion = clips["HatchOpen"];
var hatchClose = hatch.AddState("HatchClose"); hatchClose.motion = clips["HatchClose"];
hatch.defaultState = closed;
link(closed, hatchOpen, 0f, false).AddCondition(If, 0f, "Hatches");
link(hatchOpen, hatchClose, 0f, true).AddCondition(IfNot, 0f, "Hatches");
link(hatchClose, closed, 0f, true);
UnityEditor.EditorUtility.SetDirty(ctrl);
UnityEditor.AssetDatabase.SaveAssets();
return "layers=" + ctrl.layers.Length + " params=" + ctrl.parameters.Length + " clips=" + clips.Count;
