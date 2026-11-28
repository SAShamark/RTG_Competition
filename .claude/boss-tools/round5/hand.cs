var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
b.SetPilotView(1f, 1f);
var main = UnityEngine.Camera.main;
var cam = new UnityEngine.GameObject("ClaudeHandCam").AddComponent<UnityEngine.Camera>();
cam.CopyFrom(main); cam.enabled = false; cam.nearClipPlane = 0.03f; cam.fieldOfView = 55f;
var rig = b.transform.Find("Model/Rig/Body/PilotRig");
string dir = (string)System.AppDomain.CurrentDomain.GetData("shotDir");
var views = new[] { new UnityEngine.Vector3(0.05f, 0.42f, 0.0f), new UnityEngine.Vector3(0.75f, 0.2f, 0.45f), new UnityEngine.Vector3(0.35f, 0.5f, 0.44f) };
for (int i = 0; i < views.Length; i++)
{
    cam.transform.position = rig.TransformPoint(views[i]);
    cam.transform.LookAt(rig.TransformPoint(new UnityEngine.Vector3(0.35f, -0.02f, 0.43f)), i == 2 ? rig.forward : UnityEngine.Vector3.up);
    var rt = new UnityEngine.RenderTexture(640, 480, 24);
    cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(640, 480, UnityEngine.TextureFormat.RGB24, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, 640, 480), 0, 0); tex.Apply();
    UnityEngine.RenderTexture.active = null;
    System.IO.File.WriteAllBytes(dir + "/hand" + i + ".jpg", UnityEngine.ImageConversion.EncodeToJPG(tex, 85));
    UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
}
UnityEngine.Object.Destroy(cam.gameObject);
b.SetPilotView(0f, 0f);
return "hand shots";
