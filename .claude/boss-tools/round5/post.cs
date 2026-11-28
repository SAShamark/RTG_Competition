var aim = (UnityEngine.Vector3)System.AppDomain.CurrentDomain.GetData("aimPoint");
var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Gameplay.Entities.Characters.Boss.BossAreaStrike>(UnityEngine.FindObjectsSortMode.None))
{
    var vp = UnityEngine.Camera.main.WorldToViewportPoint(s.transform.position);
    sb.Append(s.name + " pos=" + s.transform.position.ToString("F1") + " up=" + s.transform.up.ToString("F1") + " vp=" + vp.ToString("F2") + " dAim=" + (s.transform.position - aim).magnitude.ToString("F2") + "; ");
}
int fires = 0; float maxI = 0f;
foreach (var f in Gameplay.Entities.Interactive.FireSource.Active) if (!f.IsOut && (f.transform.position - aim).magnitude < 9f) { fires++; maxI = UnityEngine.Mathf.Max(maxI, f.Intensity); sb.Append("fire@" + f.transform.position.ToString("F1") + " i=" + f.Intensity.ToString("F2") + "; "); }
int flying = 0; foreach (var m in UnityEngine.Object.FindObjectsByType<Gameplay.Entities.Characters.Boss.BossMissile>(UnityEngine.FindObjectsSortMode.None)) if (m.IsFlying) flying++;
return sb + " fires=" + fires + " flying=" + flying + " | probe: " + System.AppDomain.CurrentDomain.GetData("probeInfo") + " | ERRORS: " + System.AppDomain.CurrentDomain.GetData("gameErrors");
