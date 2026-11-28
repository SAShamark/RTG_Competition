if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING - abort";
const string Path = "Assets/Contents/Prefabs/Characters/BossMech.prefab";
const int Mask = -6145;
System.Func<UnityEngine.Transform, string, UnityEngine.Transform> find = null;
find = (t, n) => { if (t.name == n) return t; foreach (UnityEngine.Transform c in t) { var r = find(c, n); if (r != null) return r; } return null; };
var log = new System.Text.StringBuilder();

var rt = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.RenderTexture>("Assets/Contents/Textures/BossMech/BossMonitor.renderTexture");
if (rt == null)
{
    rt = new UnityEngine.RenderTexture(768, 432, 24) { name = "BossMonitor", antiAliasing = 1 };
    UnityEditor.AssetDatabase.CreateAsset(rt, "Assets/Contents/Textures/BossMech/BossMonitor.renderTexture");
}
var frameMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Contents/Materials/M_BossMonitor_Frame.mat");
if (frameMat == null)
{
    frameMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
    frameMat.SetColor("_BaseColor", new UnityEngine.Color(0.07f, 0.07f, 0.08f));
    frameMat.SetFloat("_Metallic", 0.7f);
    frameMat.SetFloat("_Smoothness", 0.45f);
    UnityEditor.AssetDatabase.CreateAsset(frameMat, "Assets/Contents/Materials/M_BossMonitor_Frame.mat");
}
var screenMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Contents/Materials/M_BossMonitor_Screen.mat");
if (screenMat == null)
{
    screenMat = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit"));
    screenMat.SetTexture("_BaseMap", rt);
    UnityEditor.AssetDatabase.CreateAsset(screenMat, "Assets/Contents/Materials/M_BossMonitor_Screen.mat");
}
var fireMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Contents/Materials/M_BossFireParticle.mat");
var player = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Characters/Player.prefab");
var armMat = find(player.transform, "Arm_R").GetComponent<UnityEngine.Renderer>().sharedMaterial;
var shell = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Boss/BossMeteorShell.prefab").GetComponent<Gameplay.Entities.Characters.Boss.BossProjectile>();

var root = UnityEditor.PrefabUtility.LoadPrefabContents(Path);
var body = find(root.transform, "Body");
var smoke = find(root.transform, "MissileSmoke").GetComponent<UnityEngine.ParticleSystem>();
var control = root.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>();

// ---------- missiles
var missiles = new System.Collections.Generic.List<Gameplay.Entities.Characters.Boss.BossMissile>();
foreach (var side in new[] { "L", "R" })
{
    for (int k = 0; k < 6; k++)
    {
        var t = find(body, "Missile_" + side + "_" + k);
        var m = t.GetComponent<Gameplay.Entities.Characters.Boss.BossMissile>();
        if (m == null) m = t.gameObject.AddComponent<Gameplay.Entities.Characters.Boss.BossMissile>();
        var old = t.Find("Exhaust"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        old = t.Find("Trail"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var exGo = new UnityEngine.GameObject("Exhaust", typeof(UnityEngine.ParticleSystem));
        exGo.transform.SetParent(t, false);
        exGo.transform.localRotation = UnityEngine.Quaternion.Euler(180f, 0f, 0f);
        var ex = exGo.GetComponent<UnityEngine.ParticleSystem>();
        ex.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ex.main;
        main.loop = true; main.playOnAwake = false; main.duration = 1f;
        main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.1f, 0.2f);
        main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(3f, 5.5f);
        main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.2f, 0.34f);
        main.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(1f, 0.9f, 0.5f), new UnityEngine.Color(1f, 0.5f, 0.15f));
        main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
        main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 40;
        var em = ex.emission; em.rateOverTime = 110f;
        var sh = ex.shape; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.03f;
        var sz = ex.sizeOverLifetime; sz.enabled = true; sz.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        var col = ex.colorOverLifetime; col.enabled = true;
        var g = new UnityEngine.Gradient();
        g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) }, new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(0f, 1f) });
        col.color = g;
        var exR = exGo.GetComponent<UnityEngine.ParticleSystemRenderer>();
        exR.sharedMaterial = fireMat;
        exR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var trGo = new UnityEngine.GameObject("Trail", typeof(UnityEngine.TrailRenderer));
        trGo.transform.SetParent(t, false);
        var tr = trGo.GetComponent<UnityEngine.TrailRenderer>();
        tr.time = 0.55f;
        tr.widthMultiplier = 1f;
        tr.widthCurve = new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.26f), new UnityEngine.Keyframe(1f, 0.03f));
        var tg = new UnityEngine.Gradient();
        tg.SetKeys(new[] { new UnityEngine.GradientColorKey(new UnityEngine.Color(1f, 0.95f, 0.7f), 0f), new UnityEngine.GradientColorKey(new UnityEngine.Color(1f, 0.55f, 0.15f), 0.3f), new UnityEngine.GradientColorKey(new UnityEngine.Color(0.6f, 0.3f, 0.15f), 1f) }, new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(0.8f, 0.3f), new UnityEngine.GradientAlphaKey(0f, 1f) });
        tr.colorGradient = tg;
        tr.sharedMaterial = fireMat;
        tr.minVertexDistance = 0.12f;
        tr.emitting = false;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows = false;
        tr.numCapVertices = 2;

        var mso = new UnityEditor.SerializedObject(m);
        mso.FindProperty("_renderer").objectReferenceValue = t.GetComponent<UnityEngine.Renderer>();
        mso.FindProperty("_exhaust").objectReferenceValue = ex;
        mso.FindProperty("_trail").objectReferenceValue = tr;
        mso.FindProperty("_smoke").objectReferenceValue = smoke;
        mso.FindProperty("_hitMask").intValue = Mask;
        mso.ApplyModifiedPropertiesWithoutUndo();
        missiles.Add(m);
    }
}

// ---------- cockpit rig
var oldRig = body.Find("PilotRig"); if (oldRig != null) UnityEngine.Object.DestroyImmediate(oldRig.gameObject);
var rig = new UnityEngine.GameObject("PilotRig").transform;
rig.SetParent(body, false);
rig.rotation = root.transform.rotation;
var arms = new UnityEngine.Transform[2];
for (int i = 0; i < 2; i++)
{
    float sx = i == 0 ? -1f : 1f;
    string n = i == 0 ? "L" : "R";
    var go = new UnityEngine.GameObject("Arm_" + n, typeof(UnityEngine.MeshFilter), typeof(UnityEngine.MeshRenderer));
    go.transform.SetParent(rig, false);
    go.GetComponent<UnityEngine.MeshFilter>().sharedMesh = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>("Assets/Contents/Prefabs/Characters/FP_Arm_" + n + ".asset");
    var r = go.GetComponent<UnityEngine.MeshRenderer>();
    r.sharedMaterial = armMat;
    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    var rot = UnityEngine.Quaternion.Euler(12f, -sx * 8f, -sx * 90f);
    var fist = new UnityEngine.Vector3(-sx * 0.08f, -0.03f, 0.345f);
    var target = new UnityEngine.Vector3(sx * 0.35f, -0.014f, 0.434f);
    go.transform.localRotation = rot;
    go.transform.localPosition = target - rot * fist;
    arms[i] = go.transform;
}
var monitor = new UnityEngine.GameObject("Monitor").transform;
monitor.SetParent(rig, false);
monitor.localPosition = new UnityEngine.Vector3(0f, 0.382f, 0.62f);
System.Func<UnityEngine.PrimitiveType, string, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Material, UnityEngine.GameObject> part = (type, name, pos, scale, mat) =>
{
    var go = UnityEngine.GameObject.CreatePrimitive(type);
    go.name = name;
    UnityEngine.Object.DestroyImmediate(go.GetComponent<UnityEngine.Collider>());
    go.transform.SetParent(monitor, false);
    go.transform.localPosition = pos;
    go.transform.localScale = scale;
    var r = go.GetComponent<UnityEngine.MeshRenderer>();
    r.sharedMaterial = mat;
    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    return go;
};
part(UnityEngine.PrimitiveType.Cube, "Frame", UnityEngine.Vector3.zero, new UnityEngine.Vector3(0.6f, 0.36f, 0.035f), frameMat);
part(UnityEngine.PrimitiveType.Cube, "Neck", new UnityEngine.Vector3(0f, 0.22f, 0.005f), new UnityEngine.Vector3(0.07f, 0.1f, 0.03f), frameMat);
part(UnityEngine.PrimitiveType.Quad, "Screen", new UnityEngine.Vector3(0f, 0f, -0.019f), new UnityEngine.Vector3(0.55f, 0.31f, 1f), screenMat);

var camGo = new UnityEngine.GameObject("MonitorCamera", typeof(UnityEngine.Camera));
camGo.transform.SetParent(rig, false);
camGo.transform.localPosition = new UnityEngine.Vector3(0f, 1.45f, 1.8f);
camGo.transform.localRotation = UnityEngine.Quaternion.Euler(8f, 0f, 0f);
var cam = camGo.GetComponent<UnityEngine.Camera>();
cam.fieldOfView = 62f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 200f; cam.targetTexture = rt; cam.enabled = false; cam.depth = -5f;
var camData = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
camData.renderPostProcessing = false;
camData.renderShadows = false;

// ---------- serialized wiring
var so = new UnityEditor.SerializedObject(control);
var arr = so.FindProperty("_missiles._missiles");
arr.arraySize = missiles.Count;
for (int i = 0; i < missiles.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = missiles[i];
so.FindProperty("_missiles._groundMask").intValue = Mask;
so.FindProperty("_weapons._fire._projectile").objectReferenceValue = shell;
var armsProp = so.FindProperty("_seat._arms");
armsProp.arraySize = 2;
armsProp.GetArrayElementAtIndex(0).objectReferenceValue = arms[0];
armsProp.GetArrayElementAtIndex(1).objectReferenceValue = arms[1];
so.FindProperty("_seat._monitor").objectReferenceValue = monitor;
so.FindProperty("_seat._monitorCamera").objectReferenceValue = cam;
so.ApplyModifiedPropertiesWithoutUndo();
var pso = new UnityEditor.SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossPilotControl>());
pso.FindProperty("_pivotHeight").floatValue = 5.6f;
pso.ApplyModifiedPropertiesWithoutUndo();
log.Append("missiles=" + missiles.Count + " rigWorldRot=" + rig.rotation.eulerAngles + " armR=" + arms[1].position.ToString("F3") + " monitor=" + monitor.position.ToString("F3") + " cam=" + camGo.transform.position.ToString("F3") + " lobMin=" + so.FindProperty("_weapons._minLobTime").floatValue);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, Path);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
