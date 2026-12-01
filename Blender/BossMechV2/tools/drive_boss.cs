using UnityEngine;

if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
var boss = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
if (boss == null) return "no boss scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
var feet = new System.Collections.Generic.List<Transform>();
foreach (var t in boss.GetComponentsInChildren<Transform>(true))
    if (t.name.StartsWith("Foot_")) feet.Add(t);
int mask = ~((1 << 11) | (1 << 12) | (1 << 2));
float start = Time.time;
float minGap = 99f, maxGapPlanted = -99f, maxLift = 0f;
int frames = 0;
string dir = (string)System.AppDomain.CurrentDomain.GetData("shotDir");
bool shot1 = false, shot2 = false, jumped = false;
Vector3 p0 = boss.transform.position;
UnityEditor.EditorApplication.CallbackFunction cb = null;
System.Action<string> shoot = name =>
{
    var go = new GameObject("_shot");
    var cam = go.AddComponent<Camera>();
    cam.fieldOfView = 40f;
    var t = boss.transform;
    cam.transform.position = t.TransformPoint(new Vector3(7f, 3.5f, 9f));
    cam.transform.LookAt(t.TransformPoint(new Vector3(0, 2.2f, 0)));
    var rt = new RenderTexture(960, 700, 24);
    cam.targetTexture = rt;
    cam.Render();
    RenderTexture.active = rt;
    var tex = new Texture2D(960, 700, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, 960, 700), 0, 0);
    tex.Apply();
    RenderTexture.active = null;
    System.IO.File.WriteAllBytes(dir + "/" + name + ".jpg", ImageConversion.EncodeToJPG(tex, 85));
    Object.Destroy(rt); Object.Destroy(tex); Object.Destroy(go);
};
cb = () =>
{
    if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    float e = Time.time - start;
    if (e < 6f) boss.Move(boss.transform.forward);
    else boss.Stop();
    if (e > 6.5f && !jumped) { jumped = boss.TryJump(); }
    frames++;
    foreach (var f in feet)
    {
        if (!Physics.Raycast(f.position + Vector3.up * 0.2f, Vector3.down, out var hit, 6f, mask, QueryTriggerInteraction.Ignore)) continue;
        float gap = f.position.y - 0.378f - hit.point.y;
        minGap = Mathf.Min(minGap, gap);
        if (e < 6f) maxLift = Mathf.Max(maxLift, gap);
    }
    if (!shot1 && e > 3f) { shot1 = true; shoot("walk"); }
    if (!shot2 && jumped && e > 7.6f) { shot2 = true; shoot("jump"); }
    if (e > 11f)
    {
        UnityEditor.EditorApplication.update -= cb;
        System.AppDomain.CurrentDomain.SetData("driveInfo", "frames=" + frames + " moved=" + (boss.transform.position - p0).magnitude.ToString("F2") +
            " minGap=" + minGap.ToString("F2") + " maxLift=" + maxLift.ToString("F2") + " jumped=" + jumped);
    }
};
UnityEditor.EditorApplication.update += cb;
return "driving open=" + boss.IsCockpitOpen;
