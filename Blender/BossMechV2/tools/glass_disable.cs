using UnityEngine;

// Play Mode check: shatter a window, let its former intact shard expire (destroyed), then disable the glass.
if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
var glass = Object.FindAnyObjectByType<Gameplay.Entities.Interactive.BreakableGlass>();
var errors = new System.Text.StringBuilder();
Application.LogCallback hook = (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) errors.AppendLine(m); };
Application.logMessageReceived += hook;
Vector3 point = glass.GetComponent<Renderer>().bounds.center;
glass.Chop(point, -glass.transform.forward);
var regions = (System.Collections.IList)typeof(Gameplay.Entities.Interactive.BreakableGlass)
    .GetField("_regions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(glass);
int destroyed = 0;
foreach (var region in regions)
{
    var intact = (Component)region.GetType().GetField("Intact").GetValue(region);
    if (intact != null) { Object.DestroyImmediate(intact.gameObject); destroyed++; }
}
glass.gameObject.SetActive(false);
glass.gameObject.SetActive(true);
Application.logMessageReceived -= hook;
return "glass=" + glass.name + " regions=" + regions.Count + " intactDestroyed=" + destroyed + " errors: " + errors;
