UnityEditor.AssetDatabase.Refresh();
string fbx = "Assets/Contents/Meshes/BossMech.fbx";
var model = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(fbx);
model.bakeAxisConversion = false;
model.animationType = UnityEditor.ModelImporterAnimationType.Generic;
model.avatarSetup = UnityEditor.ModelImporterAvatarSetup.NoAvatar;
model.importAnimation = true;
model.animationCompression = UnityEditor.ModelImporterAnimationCompression.Off;
model.resampleCurves = true;
model.SaveAndReimport();
model = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(fbx);
string take = model.defaultClipAnimations[0].takeName;
var names = new[] { "Idle", "Walk", "CockpitOpen", "CockpitWait", "CockpitClose", "Fire_L", "Fire_R", "HatchOpen", "HatchClose", "WalkInPlace" };
var starts = new[] { 10, 140, 200, 320, 420, 540, 570, 600, 640, 690 };
var ends = new[] { 130, 194, 310, 410, 530, 564, 594, 630, 670, 744 };
var loops = new[] { true, true, false, true, false, false, false, false, false, true };
var clips = new UnityEditor.ModelImporterClipAnimation[names.Length];
for (int i = 0; i < names.Length; i++)
{
    var c = new UnityEditor.ModelImporterClipAnimation();
    c.name = names[i];
    c.takeName = take;
    c.firstFrame = starts[i];
    c.lastFrame = ends[i];
    c.loopTime = loops[i];
    c.loop = loops[i];
    c.lockRootRotation = true;
    c.lockRootHeightY = true;
    c.lockRootPositionXZ = true;
    c.keepOriginalOrientation = true;
    c.keepOriginalPositionY = true;
    c.keepOriginalPositionXZ = true;
    clips[i] = c;
}
model.clipAnimations = clips;
model.SaveAndReimport();
var sb = new System.Text.StringBuilder("take=" + take + " ");
foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbx))
{
    var clip = a as UnityEngine.AnimationClip;
    if (clip != null && !clip.name.StartsWith("__"))
    {
        sb.Append(clip.name + ":" + clip.length.ToString("F2") + "s/" + UnityEditor.AnimationUtility.GetCurveBindings(clip).Length + " ");
    }
}
var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(fbx);
sb.Append("| root=" + go.transform.eulerAngles + " kids=" + go.transform.childCount + " rend=" + go.GetComponentsInChildren<UnityEngine.Renderer>().Length);
foreach (var n in new[] { "Rig", "Body", "Head", "Hip_FR", "Foot_FR", "Ladder" })
{
    foreach (var t in go.GetComponentsInChildren<UnityEngine.Transform>())
    {
        if (t.name == n) sb.Append(" " + n + "=" + t.position + "/" + t.parent.name);
    }
}
return sb.ToString();
