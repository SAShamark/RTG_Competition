using UnityEngine;

// Play Mode check: fire the missile volley at the nearest building facade and report how the zone ring is oriented.
if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
var boss = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
Vector3 origin = boss.transform.position + Vector3.up * 6f;
string log = "";
RaycastHit best = default;
float bestDist = float.MaxValue;
for (int i = 0; i < 36; i++)
{
    Vector3 dir = Quaternion.Euler(0f, i * 10f, 0f) * Vector3.forward;
    if (Physics.Raycast(origin, dir, out RaycastHit hit, 60f, -6917, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.normal.y) < 0.3f && hit.collider.bounds.size.y > 8f && hit.collider.GetComponentInParent<MeshRenderer>() != null && hit.collider.gameObject.layer != 2 && hit.distance < bestDist)
    {
        best = hit;
        bestDist = hit.distance;
    }
}
if (bestDist == float.MaxValue) return "no facade found";
log += "facade=" + best.collider.name + " d=" + bestDist.ToString("F1") + " n=" + best.normal.ToString("F2") + " ";
bool ok = boss.TryLaunchMissiles(best.point, best.normal);
var zone = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossAreaStrike>();
log += "launched=" + ok + (zone ? " zoneUp=" + zone.transform.up.ToString("F2") + " zonePos=" + zone.transform.position.ToString("F1") + " hitPos=" + best.point.ToString("F1") : " no zone");
float start = Time.time;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    if (Time.time - start < 1.5f) return;
    UnityEditor.EditorApplication.update -= cb;
var go = new GameObject("_shot");
    var cam = go.AddComponent<Camera>();
    cam.fieldOfView = 50f;
    cam.transform.position = best.point + best.normal * 12f + Vector3.up * 2f;
    cam.transform.LookAt(best.point);
    var rt = new RenderTexture(900, 600, 24);
    cam.targetTexture = rt;
    cam.Render();
    RenderTexture.active = rt;
    var tex = new Texture2D(900, 600, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, 900, 600), 0, 0);
    tex.Apply();
    RenderTexture.active = null;
    System.IO.File.WriteAllBytes((string)System.AppDomain.CurrentDomain.GetData("shotDir") + "/wall.jpg", ImageConversion.EncodeToJPG(tex, 85));
    Object.Destroy(rt);
    Object.Destroy(tex);
    Object.Destroy(go);
    };
UnityEditor.EditorApplication.update += cb;
return log + " errors: " + System.AppDomain.CurrentDomain.GetData("gameErrors");
