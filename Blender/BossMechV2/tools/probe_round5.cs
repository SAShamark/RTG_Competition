using UnityEngine;

// Play Mode check: where the table items ended up, then a frame from the active game camera.
if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
string log = "";
foreach (var name in new[] { "Axe", "Extinguisher_Table" })
{
    var go = GameObject.Find(name);
    log += name + "=" + (go ? go.transform.position.ToString("F2") : "missing") + " ";
}
var cam = Camera.main;
var rt = new RenderTexture(960, 540, 24);
var prev = cam.targetTexture;
cam.targetTexture = rt;
cam.Render();
cam.targetTexture = prev;
RenderTexture.active = rt;
var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
tex.Apply();
RenderTexture.active = null;
string dir = (string)System.AppDomain.CurrentDomain.GetData("shotDir");
string file = (string)System.AppDomain.CurrentDomain.GetData("shotName") ?? "probe";
System.IO.File.WriteAllBytes(dir + "/" + file + ".jpg", ImageConversion.EncodeToJPG(tex, 85));
Object.Destroy(rt);
Object.Destroy(tex);
return log + " cam=" + cam.transform.position.ToString("F1") + " errors: " + System.AppDomain.CurrentDomain.GetData("gameErrors");
