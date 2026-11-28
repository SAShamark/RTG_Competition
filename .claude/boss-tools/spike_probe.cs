var wanted = new System.Collections.Generic.HashSet<string> { "Shader.CreateGPUProgram", "Shader.CompileGPUProgram", "Shader.Parse", "FixedUpdate.PhysicsFixedUpdate", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate", "PostLateUpdate.UpdateAllRenderers", "PostLateUpdate.ParticleSystemEndUpdateAll", "ParticleSystem.Update", "GC.Collect", "PostLateUpdate.FinishFrameRendering", "PostLateUpdate.UpdateAudio", "Loading.ReadObject", "PreLateUpdate.DirectorUpdateAnimationBegin", "PreLateUpdate.DirectorUpdateAnimationEnd", "Physics.Simulate", "Physics.SyncColliderTransform", "ParticleSystem.Draw", "Gfx.WaitForPresentOnGfxThread", "Mesh.UploadMeshData", "CreateGpuProgram", "Shader.CreateShaderVariant", "ParticleSystem.Collision", "Physics.Interpolation", "Semaphore.WaitForSignal", "EditorLoop", "PlayerLoop" };
var handles = new System.Collections.Generic.List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(handles);
var names = new System.Collections.Generic.List<string>();
var recorders = new System.Collections.Generic.List<Unity.Profiling.ProfilerRecorder>();
foreach (var h in handles)
{
    var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h);
    if (!wanted.Contains(d.Name) || names.Contains(d.Name)) continue;
    names.Add(d.Name);
    recorders.Add(Unity.Profiling.ProfilerRecorder.StartNew(d.Category, d.Name, 1, Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame | Unity.Profiling.ProfilerRecorderOptions.Default));
}
var report = new System.Text.StringBuilder();
System.AppDomain.CurrentDomain.SetData("spikeReport", report);
double worst = 0;
int frame = -1;
UnityEditor.EditorApplication.update += () =>
{
    if (!UnityEngine.Application.isPlaying || frame == UnityEngine.Time.frameCount) return;
    frame = UnityEngine.Time.frameCount;
    var arr = UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.BossArrivalCutscene>();
    if (arr == null || !arr.IsPlaying) return;
    double dt = UnityEngine.Time.unscaledDeltaTime * 1000.0;
    if (dt <= worst || dt < 60.0) return;
    worst = dt;
    report.Clear();
    report.Append("worst=" + dt.ToString("F0") + "ms t=" + UnityEngine.Time.time.ToString("F2") + " ts=" + UnityEngine.Time.timeScale.ToString("F2") + " :: ");
    for (int i = 0; i < recorders.Count; i++)
    {
        double ms = recorders[i].LastValue / 1000000.0;
        if (ms >= 2.0) report.Append(names[i] + "=" + ms.ToString("F0") + "ms ");
    }
};
return "spike probe on, recorders=" + recorders.Count;
