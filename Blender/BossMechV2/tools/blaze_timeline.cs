using UnityEngine;

// Play Mode check: how the rocket barrage fire builds up after the first hit (fire intensity, blaze particles, frames).
if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
var boss = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
boss.SetMode(Gameplay.Entities.Characters.Boss.BossMode.Fire);
Vector3 target = boss.transform.position + boss.transform.forward * 16f;
if (Physics.Raycast(target + Vector3.up * 20f, Vector3.down, out RaycastHit ground, 40f, -6917, QueryTriggerInteraction.Ignore)) target = ground.point;
Gameplay.Entities.Characters.Boss.BossAreaStrike zone = null;
ParticleSystem[] blaze = null;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var strikesField = typeof(Gameplay.Entities.Characters.Boss.BossAreaStrike).GetField("_strikes", flags);
var firesField = typeof(Gameplay.Entities.Characters.Boss.BossAreaStrike).GetField("_fires", flags);
string dir = (string)System.AppDomain.CurrentDomain.GetData("shotDir");
var log = new System.Text.StringBuilder();
float firstHit = -1f;
int next = 0;
var marks = new[] { 0.5f, 1f, 2f, 3f, 5f, 7f };
void Shot(string name)
{
    var go = new GameObject("_shot");
    var cam = go.AddComponent<Camera>();
    cam.fieldOfView = 45f;
    cam.transform.position = boss.transform.position - boss.transform.forward * 5f + Vector3.up * 13f;
    cam.transform.LookAt(target);
    var rt = new RenderTexture(800, 520, 24);
    cam.targetTexture = rt;
    cam.Render();
    RenderTexture.active = rt;
    var tex = new Texture2D(800, 520, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, 800, 520), 0, 0);
    tex.Apply();
    RenderTexture.active = null;
    System.IO.File.WriteAllBytes(dir + "/" + name + ".jpg", ImageConversion.EncodeToJPG(tex, 85));
    Object.Destroy(rt);
    Object.Destroy(tex);
    Object.Destroy(go);
}
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    if (zone == null)
    {
        // the volley waits until the cockpit and hatches are free
        if (boss.IsCockpitOpen) boss.CloseCockpit();
        if (!boss.TryLaunchMissiles(target, Vector3.up)) return;
        foreach (var z in Object.FindObjectsByType<Gameplay.Entities.Characters.Boss.BossAreaStrike>(FindObjectsSortMode.None))
            if ((z.transform.position - target).magnitude < 3f) zone = z;
        blaze = zone.transform.Find("Blaze").GetComponentsInChildren<ParticleSystem>(true);
        return;
    }
    if (firstHit < 0f)
    {
        if ((int)strikesField.GetValue(zone) > 0) firstHit = Time.time;
        return;
    }
    float t = Time.time - firstHit;
    if (next < marks.Length && t >= marks[next])
    {
        var fires = (System.Collections.IList)firesField.GetValue(zone);
        float sum = 0f;
        foreach (Gameplay.Entities.Interactive.FireSource f in fires) sum += f.Intensity;
        int particles = 0;
        foreach (var ps in blaze) particles += ps.particleCount;
        log.Append("t=" + marks[next] + "s fires=" + fires.Count + " avg=" + (fires.Count > 0 ? sum / fires.Count : 0f).ToString("F2") + " blaze=" + particles + " | ");
        if (marks[next] == 1f || marks[next] == 5f) Shot("rise_" + marks[next]);
        next++;
    }
    if (next >= marks.Length)
    {
        UnityEditor.EditorApplication.update -= cb;
        System.AppDomain.CurrentDomain.SetData("riseInfo", log + " errors: " + System.AppDomain.CurrentDomain.GetData("gameErrors"));
    }
};
UnityEditor.EditorApplication.update += cb;
return "watching";
