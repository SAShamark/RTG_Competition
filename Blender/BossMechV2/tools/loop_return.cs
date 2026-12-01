using UnityEngine;

// Play Mode check: switch off every burning fire (what the pool does) and see that its sound loops go home without errors.
if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
var audio = Services.Audio.AudioService.Instance;
var loops = (AudioSource[])typeof(Services.Audio.AudioService).GetField("_loopSources", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(audio);
int Away()
{
    int n = 0;
    foreach (var s in loops) if (s != null && s.transform.parent != audio.transform) n++;
    return n;
}
var fires = Object.FindObjectsByType<Gameplay.Entities.Interactive.FireSource>(FindObjectsSortMode.None);
int awayBefore = Away();
foreach (var f in fires) f.gameObject.SetActive(false);
int frames = 0;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    if (++frames < 3) return;
    UnityEditor.EditorApplication.update -= cb;
    foreach (var f in fires) f.gameObject.SetActive(true);
    System.AppDomain.CurrentDomain.SetData("loopInfo", "fires=" + fires.Length + " loopsUnderFiresBefore=" + awayBefore + " after=" + Away() +
        " errors: " + System.AppDomain.CurrentDomain.GetData("gameErrors"));
};
UnityEditor.EditorApplication.update += cb;
return "disabled " + fires.Length;
