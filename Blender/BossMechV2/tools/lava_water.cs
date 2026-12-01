using UnityEngine;

// Play Mode check: meteor in fire mode, then hose water onto the same spot; frames before and after, plus the
// render queues of the lava sheet and the water actually on screen.
if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
var boss = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
Vector3 target = boss.transform.position + boss.transform.forward * 14f;
if (Physics.Raycast(target + Vector3.up * 20f, Vector3.down, out RaycastHit ground, 40f, -6917, QueryTriggerInteraction.Ignore)) target = ground.point;
string dir = (string)System.AppDomain.CurrentDomain.GetData("shotDir");
var log = new System.Text.StringBuilder();
void Shot(string name)
{
    var go = new GameObject("_shot");
    var cam = go.AddComponent<Camera>();
    cam.fieldOfView = 45f;
    cam.transform.position = boss.transform.position - boss.transform.forward * 7f + Vector3.up * 15f;
    cam.transform.LookAt(target);
    var rt = new RenderTexture(960, 600, 24);
    cam.targetTexture = rt;
    cam.Render();
    RenderTexture.active = rt;
    var tex = new Texture2D(960, 600, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, 960, 600), 0, 0);
    tex.Apply();
    RenderTexture.active = null;
    System.IO.File.WriteAllBytes(dir + "/" + name + ".jpg", ImageConversion.EncodeToJPG(tex, 85));
    Object.Destroy(rt);
    Object.Destroy(tex);
    Object.Destroy(go);
}
boss.SetMode(Gameplay.Entities.Characters.Boss.BossMode.Fire);
boss.AimAt(target);
float start = Time.time;
int step = 0;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    float t = Time.time - start;
    boss.AimAt(target);
    if (step == 0 && t > 1.0f) { log.Append("fire=" + boss.TryFire() + " "); step = 1; }
    else if (step == 1 && t > 4.5f) { Shot("lava_only"); boss.SetMode(Gameplay.Entities.Characters.Boss.BossMode.Water); step = 2; }
    else if (step == 2 && t > 6.5f) { boss.SetTrigger(true); step = 3; }
    else if (step == 3 && t > 6.8f) { Shot("water_07"); step = 4; }
    else if (step == 4 && t > 7.2f) { Shot("water_15"); step = 5; }
    else if (step == 5 && t > 11.5f)
    {
        Shot("lava_water");
        boss.SetTrigger(false);
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.isVisible || (r.transform.position - target).magnitude > 8f) continue;
            var m = r.sharedMaterial;
            if (m == null) continue;
            string n = m.name;
            if (n.Contains("Lava") || n.Contains("Puddle") || n.Contains("Water") || n.Contains("Stream"))
                log.Append(r.name + ":" + n + "@" + m.renderQueue + "/o" + r.sortingOrder + " ");
        }
        log.Append(" errors: " + System.AppDomain.CurrentDomain.GetData("gameErrors"));
        System.AppDomain.CurrentDomain.SetData("lavaInfo", log.ToString());
        UnityEditor.EditorApplication.update -= cb;
    }
};
UnityEditor.EditorApplication.update += cb;
return "running target=" + target.ToString("F1");
