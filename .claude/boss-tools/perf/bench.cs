var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
var pilot = b.GetComponent<Gameplay.Entities.Characters.Boss.BossPilotControl>();
pilot.SetControlled(false);
b.SetStrafing(true);
string[] names = { "PlayerLoop", "Main Thread", "BehaviourUpdate", "LateBehaviourUpdate", "Instantiate", "Destroy", "Physics.Raycast", "Physics.RaycastNonAlloc", "Physics.SphereCastNonAlloc", "Physics.SphereCast", "Physics.OverlapSphereNonAlloc", "Physics.Simulate", "ParticleSystem.Update", "GC Allocated In Frame", "SetPass Calls Count", "Triangles Count", "Gfx.WaitForPresentOnGfxThread", "ParticleSystem.Draw", "Physics.Processing", "ParticleSystem.EndUpdateAll", "PostLateUpdate.FinishFrameRendering" };
var avail = new System.Collections.Generic.List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(avail);
var recs = new Unity.Profiling.ProfilerRecorder[names.Length];
foreach (var h in avail) { var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h); int idx = System.Array.IndexOf(names, d.Name); if (idx >= 0 && !recs[idx].Valid) recs[idx] = new Unity.Profiling.ProfilerRecorder(h, 1, Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame | Unity.Profiling.ProfilerRecorderOptions.WrapAroundWhenCapacityReached | Unity.Profiling.ProfilerRecorderOptions.StartImmediately); }
string[] phases = { "idle", "meteors", "fireRockets", "cryo", "hose", "all" };
float[] ends = { 6f, 20f, 33f, 48f, 60f, 80f };
int NV = names.Length * 2 + 1;
var data = new System.Collections.Generic.List<float[]>[phases.Length];
var census = new float[phases.Length][];
for (int i = 0; i < phases.Length; i++) { data[i] = new System.Collections.Generic.List<float[]>(); census[i] = new float[8]; }
float start = UnityEngine.Time.time;
int shots = 0; int frame = 0;
var done = new bool[16];
var cam = UnityEngine.Camera.main;
System.Func<float, float, UnityEngine.RaycastHit> aimAt = (vx, vy) => { var ray = cam.ViewportPointToRay(new UnityEngine.Vector3(vx, vy, 0f)); UnityEngine.RaycastHit hit; if (!UnityEngine.Physics.Raycast(ray.origin + ray.direction * 11f, ray.direction, out hit, 90f, -6149, UnityEngine.QueryTriggerInteraction.Ignore)) { hit.point = ray.origin + ray.direction * 40f; hit.normal = UnityEngine.Vector3.up; } return hit; };
float[] vxs = { 0.5f, 0.36f, 0.64f, 0.43f, 0.57f }; float[] vys = { 0.40f, 0.34f, 0.34f, 0.47f, 0.47f };
System.Action<int> fired = g => shots++;
b.Fired += fired;
var log = new System.Text.StringBuilder();
System.AppDomain.CurrentDomain.SetData("benchResult", null);
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!UnityEngine.Application.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    float t = UnityEngine.Time.time - start;
    int ph = 0; while (ph < phases.Length && t >= ends[ph]) ph++;
    if (ph >= phases.Length)
    {
        UnityEditor.EditorApplication.update -= cb; b.Fired -= fired; b.SetTrigger(false);
        var sb = new System.Text.StringBuilder();
        for (int p = 0; p < phases.Length; p++)
        {
            var rows = data[p]; int n = rows.Count; if (n == 0) continue;
            sb.Append("\n## " + phases[p] + " frames=" + n);
            var dts = new System.Collections.Generic.List<float>(); float dsum = 0f; foreach (var r in rows) { dts.Add(r[NV - 1]); dsum += r[NV - 1]; } dts.Sort();
            sb.Append(" dt avg=" + (dsum / n).ToString("F1") + " p95=" + dts[(int)(n * 0.95f)].ToString("F1") + " max=" + dts[n - 1].ToString("F1"));
            for (int k = 0; k < names.Length; k++)
            {
                if (!recs[k].Valid) continue;
                var v = new System.Collections.Generic.List<float>(); float cs = 0f, cm = 0f; foreach (var r in rows) { v.Add(r[k * 2]); cs += r[k * 2 + 1]; cm = UnityEngine.Mathf.Max(cm, r[k * 2 + 1]); } v.Sort();
                float sum = 0f; foreach (float x in v) sum += x;
                sb.Append("\n " + names[k] + ": avg=" + (sum / n).ToString("F2") + " med=" + v[n / 2].ToString("F2") + " p95=" + v[(int)(n * 0.95f)].ToString("F2") + " max=" + v[n - 1].ToString("F2") + " sum=" + sum.ToString("F0") + " calls/f=" + (cs / n).ToString("F1") + " maxcalls=" + cm.ToString("F0"));
            }
            var c = census[p];
            sb.Append("\n census max: psAlive=" + c[0] + " particles=" + c[1] + " lights=" + c[2] + " fires=" + c[3] + " strikes=" + c[4] + " decals=" + c[5] + " frost=" + c[6] + " puddles=" + c[7]);
        }
        sb.Append("\nshots=" + shots + " log=" + log);
        System.AppDomain.CurrentDomain.SetData("benchResult", sb.ToString());
        foreach (var r in recs) if (r.Valid) r.Dispose();
        return;
    }
    System.Action<string> shot = (file) => { var rt = new UnityEngine.RenderTexture(960, 540, 24); var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev; UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null; System.IO.File.WriteAllBytes(@"C:/Users/sasha/AppData/Local/Temp/claude/15f366ea9504bdd8/1f5af149-11f6-4e7b-b6c0-38b7b074912e/scratchpad/shots/" + file, UnityEngine.ImageConversion.EncodeToJPG(tex, 80)); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex); };
    float[] shotAt = { 12f, 18f, 26f, 38f, 55f, 66f, 74f };
    for (int si = 0; si < shotAt.Length; si++) if (t >= shotAt[si] && !done[8 + si]) { done[8 + si] = true; shot("s" + (int)shotAt[si] + ".jpg"); }
    frame++;
    var row = new float[NV];
    for (int k = 0; k < names.Length; k++)
    {
        if (!recs[k].Valid) continue;
        bool isTime = recs[k].UnitType == Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds;
        bool isBytes = recs[k].UnitType == Unity.Profiling.ProfilerMarkerDataUnit.Bytes;
        row[k * 2] = isTime ? recs[k].LastValue / 1e6f : isBytes ? recs[k].LastValue / 1024f : recs[k].LastValue;
        row[k * 2 + 1] = recs[k].Count > 0 ? recs[k].GetSample(0).Count : 0;
    }
    row[NV - 1] = UnityEngine.Time.unscaledDeltaTime * 1000f;
    data[ph].Add(row);
    if (frame % 20 == 0)
    {
        var c = census[ph]; int alive = 0, parts = 0, lights = 0;
        foreach (var ps in UnityEngine.Object.FindObjectsByType<UnityEngine.ParticleSystem>()) { int pc = ps.particleCount; if (pc > 0 || ps.isEmitting) alive++; parts += pc; }
        foreach (var l in UnityEngine.Object.FindObjectsByType<UnityEngine.Light>()) if (l.enabled) lights++;
        c[0] = UnityEngine.Mathf.Max(c[0], alive); c[1] = UnityEngine.Mathf.Max(c[1], parts); c[2] = UnityEngine.Mathf.Max(c[2], lights);
        c[3] = UnityEngine.Mathf.Max(c[3], Gameplay.Entities.Interactive.FireSource.Active.Count);
        c[4] = UnityEngine.Mathf.Max(c[4], UnityEngine.Object.FindObjectsByType<Gameplay.Entities.Characters.Boss.BossAreaStrike>().Length);
        c[5] = UnityEngine.Mathf.Max(c[5], UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Universal.DecalProjector>().Length);
        c[6] = UnityEngine.Mathf.Max(c[6], UnityEngine.Object.FindObjectsByType<Gameplay.Entities.Interactive.Items.FrostField>().Length);
        c[7] = UnityEngine.Mathf.Max(c[7], UnityEngine.Object.FindObjectsByType<Gameplay.Effects.Puddle.PuddleControl>().Length);
    }
    System.Action<int, System.Action> once = (i, a) => { if (!done[i]) { done[i] = true; a(); } };
    var Fire = Gameplay.Entities.Characters.Boss.BossMode.Fire; var Water = Gameplay.Entities.Characters.Boss.BossMode.Water;
    if (t >= 6f && t < 13.2f) { var h = aimAt(vxs[shots % 5], vys[shots % 5]); b.AimAt(h.point); b.SetTrigger(shots < 10); }
    if (t >= 13.2f && t < 20f) b.SetTrigger(false);
    if (t >= 20f) once(0, () => { var h = aimAt(0.5f, 0.4f); log.Append(" fireRockets=" + b.TryLaunchMissiles(h.point, h.normal)); });
    if (t >= 30f) once(1, () => b.SetMode(Water));
    if (t >= 33f) once(2, () => { var h = aimAt(0.45f, 0.42f); log.Append(" cryo=" + b.TryLaunchMissiles(h.point, h.normal)); });
    if (t >= 48f && t < 58f) { var h = aimAt(0.5f + 0.2f * UnityEngine.Mathf.Sin((t - 48f) * 0.6f), 0.36f); b.AimAt(h.point); b.SetTrigger(true); }
    if (t >= 58f && t < 60f) b.SetTrigger(false);
    if (t >= 58.5f) once(3, () => b.SetMode(Fire));
    if (t >= 60f && t < 68f) { var h = aimAt(vxs[shots % 5], vys[shots % 5]); b.AimAt(h.point); b.SetTrigger(true); }
    if (t >= 61f) once(4, () => { var h = aimAt(0.55f, 0.38f); log.Append(" fireRockets2=" + b.TryLaunchMissiles(h.point, h.normal)); });
    if (t >= 68f) once(5, () => b.SetMode(Water));
    if (t >= 68.3f && t < 78f) { var h = aimAt(0.5f + 0.2f * UnityEngine.Mathf.Sin((t - 68f) * 0.6f), 0.36f); b.AimAt(h.point); b.SetTrigger(true); }
    if (t >= 70f) once(6, () => { var h = aimAt(0.5f, 0.42f); log.Append(" cryo2=" + b.TryLaunchMissiles(h.point, h.normal)); });
    if (t >= 78f) b.SetTrigger(false);
};
UnityEditor.EditorApplication.update += cb;
string invalid = ""; for (int k = 0; k < names.Length; k++) if (!recs[k].Valid) invalid += names[k] + ",";
return "bench started; invalid: " + invalid + " cam=" + cam.name + " aim0=" + aimAt(0.5f, 0.4f).point;
