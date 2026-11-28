var data = new double[6];
System.AppDomain.CurrentDomain.SetData("frameProbe", data);
int frame = -1;
UnityEditor.EditorApplication.update += () =>
{
    if (!UnityEngine.Application.isPlaying || frame == UnityEngine.Time.frameCount) return;
    frame = UnityEngine.Time.frameCount;
    var arr = UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.BossArrivalCutscene>();
    if (arr == null || !arr.IsPlaying) return;
    double dt = UnityEngine.Time.unscaledDeltaTime * 1000.0;
    data[0]++;
    data[1] += dt;
    if (dt > data[2]) { data[2] = dt; data[3] = UnityEngine.Time.time; data[4] = UnityEngine.Time.timeScale; }
    if (dt > 50.0) data[5]++;
};
return "frame probe on";
