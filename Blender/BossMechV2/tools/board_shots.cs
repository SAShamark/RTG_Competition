using UnityEngine;

// Play Mode test: start the boarding cutscene and grab Camera.main frames while the camera is inside the cabin.
if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
var boss = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
var entry = boss.GetComponentInChildren<Gameplay.Entities.Characters.Boss.BossCockpitEntry>(true);
var player = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Player.FirstPersonController>();
if (!entry.CanInteract) return "cannot board open=" + boss.IsCockpitOpen;
string dir = (string)System.AppDomain.CurrentDomain.GetData("shotDir");
entry.Interact(player.transform);
float start = Time.time;
var times = new[] { 2.5f, 4.0f, 5.5f, 7.0f, 8.5f };
int next = 0;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    if (next >= times.Length) { UnityEditor.EditorApplication.update -= cb; return; }
    if (Time.time - start < times[next]) return;
    var cam = Camera.main;
    var rt = new RenderTexture(800, 450, 24);
    var prev = cam.targetTexture;
    cam.targetTexture = rt;
    cam.Render();
    cam.targetTexture = prev;
    RenderTexture.active = rt;
    var tex = new Texture2D(800, 450, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, 800, 450), 0, 0);
    tex.Apply();
    RenderTexture.active = null;
    System.IO.File.WriteAllBytes(dir + "/board_" + next + ".jpg", ImageConversion.EncodeToJPG(tex, 85));
    Object.Destroy(rt);
    Object.Destroy(tex);
    next++;
};
UnityEditor.EditorApplication.update += cb;
return "boarding";
