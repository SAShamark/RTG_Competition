string dir = (string)System.AppDomain.CurrentDomain.GetData("shotDir");
string prefix = (string)System.AppDomain.CurrentDomain.GetData("probePrefix");
var marks = (float[])System.AppDomain.CurrentDomain.GetData("probeMarks");
var side = System.AppDomain.CurrentDomain.GetData("probeSide") as float[];
int next = 0;
float start = UnityEngine.Time.time;
var info = new System.Text.StringBuilder();
System.AppDomain.CurrentDomain.SetData("probeInfo", info);
UnityEngine.Camera sideCam = null;
System.Action<UnityEngine.Camera, string> capture = (cam, file) =>
{
    var rt = new UnityEngine.RenderTexture(960, 540, 24);
    var prev = cam.targetTexture;
    cam.targetTexture = rt;
    cam.Render();
    cam.targetTexture = prev;
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0);
    tex.Apply();
    UnityEngine.RenderTexture.active = null;
    System.IO.File.WriteAllBytes(file, UnityEngine.ImageConversion.EncodeToJPG(tex, 82));
    UnityEngine.Object.Destroy(rt);
    UnityEngine.Object.Destroy(tex);
};
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!UnityEngine.Application.isPlaying || next >= marks.Length)
    {
        UnityEditor.EditorApplication.update -= cb;
        if (sideCam != null) UnityEngine.Object.Destroy(sideCam.gameObject);
        return;
    }
    float since = UnityEngine.Time.time - start;
    if (since < marks[next]) return;
    var main = UnityEngine.Camera.main;
    capture(main, dir + "/" + prefix + next + ".jpg");
    if (side != null)
    {
        if (sideCam == null)
        {
            sideCam = new UnityEngine.GameObject("ClaudeProbeCam").AddComponent<UnityEngine.Camera>();
            sideCam.CopyFrom(main);
            sideCam.enabled = false;
            sideCam.fieldOfView = side.Length > 6 ? side[6] : 55f;
        }
        sideCam.transform.position = new UnityEngine.Vector3(side[0], side[1], side[2]);
        sideCam.transform.LookAt(new UnityEngine.Vector3(side[3], side[4], side[5]));
        capture(sideCam, dir + "/" + prefix + next + "_s.jpg");
    }
    info.Append(prefix + next + "@" + since.ToString("F2") + " ");
    next++;
};
UnityEditor.EditorApplication.update += cb;
