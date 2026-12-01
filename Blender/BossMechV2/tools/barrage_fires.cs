using UnityEngine;

// Play Mode check: fire-mode missile volley onto the street, count burning FireSources and grab frames.
if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
var boss = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
boss.SetMode(Gameplay.Entities.Characters.Boss.BossMode.Fire);
Vector3 target = boss.transform.position + boss.transform.forward * 16f;
if (Physics.Raycast(target + Vector3.up * 20f, Vector3.down, out RaycastHit ground, 40f, -6917, QueryTriggerInteraction.Ignore)) target = ground.point;
string dir = (string)System.AppDomain.CurrentDomain.GetData("shotDir");
var log = new System.Text.StringBuilder("launched=" + boss.TryLaunchMissiles(target, Vector3.up) + " ");
int Burning()
{
    int n = 0;
    foreach (var f in Object.FindObjectsByType<Gameplay.Entities.Interactive.FireSource>(FindObjectsSortMode.None))
        if (!f.IsOut && (f.transform.position - target).magnitude < 12f) n++;
    return n;
}
void Shot(string name)
{
    var go = new GameObject("_shot");
    var cam = go.AddComponent<Camera>();
    cam.fieldOfView = 50f;
    cam.transform.position = boss.transform.position - boss.transform.forward * 6f + Vector3.up * 15f;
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
float start = Time.time;
int step = 0;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    float t = Time.time - start;
    if (step == 0 && t > 4f) { log.Append("fires@4s=" + Burning() + " "); Shot("barrage_4"); step = 1; }
    else if (step == 1 && t > 9f)
    {
        log.Append("fires@9s=" + Burning() + " errors: " + System.AppDomain.CurrentDomain.GetData("gameErrors"));
        Shot("barrage_9");
        System.AppDomain.CurrentDomain.SetData("barrageInfo", log.ToString());
        UnityEditor.EditorApplication.update -= cb;
    }
};
UnityEditor.EditorApplication.update += cb;
return "running";
