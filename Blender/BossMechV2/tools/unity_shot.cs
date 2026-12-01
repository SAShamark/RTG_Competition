using UnityEngine;

if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
var boss = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>(FindObjectsInactive.Include);
var src = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Contents/Prefabs/Characters/BossMech.prefab");
var clone = (GameObject)Object.Instantiate(src, boss.transform.position, boss.transform.rotation);
clone.hideFlags = HideFlags.HideAndDontSave;
clone.SetActive(true);
var t = clone.transform;
var go = new GameObject("_ClaudeShotCam");
go.hideFlags = HideFlags.HideAndDontSave;
var cam = go.AddComponent<Camera>();
cam.fieldOfView = 34f;
cam.nearClipPlane = 0.1f;
string dir = (string)System.AppDomain.CurrentDomain.GetData("shotDir");
var views = new[] { new Vector3(0.9f, 3.2f, 12.5f), new Vector3(-8.5f, 4.5f, 8.5f), new Vector3(7.5f, 5.5f, -8.0f) };
string log = "boss=" + t.position.ToString("F1");
for (int i = 0; i < views.Length; i++)
{
    cam.transform.position = t.TransformPoint(views[i]);
    cam.transform.LookAt(t.TransformPoint(new Vector3(0, 2.4f, 0)));
    var rt = new RenderTexture(1100, 800, 24);
    cam.targetTexture = rt;
    cam.Render();
    RenderTexture.active = rt;
    var tex = new Texture2D(1100, 800, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, 1100, 800), 0, 0);
    tex.Apply();
    RenderTexture.active = null;
    cam.targetTexture = null;
    System.IO.File.WriteAllBytes(dir + "/unity_" + i + ".jpg", ImageConversion.EncodeToJPG(tex, 85));
    Object.DestroyImmediate(rt);
    Object.DestroyImmediate(tex);
}
Object.DestroyImmediate(go);
Object.DestroyImmediate(clone);
return log + " dirty=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
