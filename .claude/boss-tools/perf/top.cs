var avail = new System.Collections.Generic.List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(avail);
var recs = new System.Collections.Generic.List<Unity.Profiling.ProfilerRecorder>();
var names = new System.Collections.Generic.List<string>();
foreach (var h in avail)
{
    var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h);
    if (d.UnitType != Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds) continue;
    string c = d.Category.Name;
    if (c == "Physics2D" || c == "Loading" || c == "FileIO" || c == "Network" || c == "VR" || c == "Input" && false) continue;
    if (d.Name.StartsWith("Editor") || d.Name.Contains("GUI.Repaint") || d.Name.StartsWith("PhysicsCore2D")) continue;
    recs.Add(new Unity.Profiling.ProfilerRecorder(h, 1, Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame | Unity.Profiling.ProfilerRecorderOptions.WrapAroundWhenCapacityReached | Unity.Profiling.ProfilerRecorderOptions.StartImmediately | Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread));
    names.Add(c + "/" + d.Name);
}
var sums = new double[recs.Count]; var calls = new double[recs.Count];
int frames = 0; int skip = 5;
System.AppDomain.CurrentDomain.SetData("topResult", null);
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!UnityEngine.Application.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    if (skip-- > 0) return;
    for (int i = 0; i < recs.Count; i++) { sums[i] += recs[i].LastValue / 1e6; calls[i] += recs[i].Count > 0 ? recs[i].GetSample(0).Count : 0; }
    frames++;
    if (frames < 150) return;
    UnityEditor.EditorApplication.update -= cb;
    var order = new System.Collections.Generic.List<int>(); for (int i = 0; i < recs.Count; i++) order.Add(i);
    order.Sort((a, b) => sums[b].CompareTo(sums[a]));
    var sb = new System.Text.StringBuilder("markers=" + recs.Count + " frames=" + frames + "\n");
    for (int k = 0; k < 90 && k < order.Count; k++) { int i = order[k]; sb.Append((sums[i] / frames).ToString("F2") + " ms  x" + (calls[i] / frames).ToString("F0") + "  " + names[i] + "\n"); }
    System.AppDomain.CurrentDomain.SetData("topResult", sb.ToString());
    foreach (var r in recs) r.Dispose();
};
UnityEditor.EditorApplication.update += cb;
return "top started markers=" + recs.Count;
