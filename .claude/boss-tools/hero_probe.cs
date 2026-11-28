string dir = (string)System.AppDomain.CurrentDomain.GetData("shotDir");
var marks = new float[] { 0.05f, 0.45f, 0.9f, 1.5f, 2.3f };
int next = 0;
float start = -1f;
var info = new System.Text.StringBuilder();
System.AppDomain.CurrentDomain.SetData("heroInfo", info);
System.Action<string> capture = file =>
{
    var cam = UnityEngine.Camera.main;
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
    System.IO.File.WriteAllBytes(file, UnityEngine.ImageConversion.EncodeToJPG(tex, 80));
    UnityEngine.Object.Destroy(rt);
    UnityEngine.Object.Destroy(tex);
};
UnityEditor.EditorApplication.update += () =>
{
    if (!UnityEngine.Application.isPlaying || next >= marks.Length) return;
    if (start < 0f)
    {
        var arr = UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.BossArrivalCutscene>(); if (arr != null && arr.IsPlaying && UnityEngine.Time.timeScale < 0.6f) { start = UnityEngine.Time.unscaledTime; info.Append("slowmo began t=" + UnityEngine.Time.time.ToString("F2") + "; "); }
        return;
    }
    float since = UnityEngine.Time.unscaledTime - start;
    if (since >= marks[next])
    {
        capture(dir + "/hero" + next + ".jpg");
        info.Append("shot" + next + " at +" + since.ToString("F2") + " ts=" + UnityEngine.Time.timeScale.ToString("F2") + "; ");
        next++;
    }
};
return "hero probe armed";
