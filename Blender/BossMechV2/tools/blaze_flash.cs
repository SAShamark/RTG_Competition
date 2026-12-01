using UnityEngine;

// Play Mode check: blaze particles of the rocket barrage zone before and after the first missile strike.
if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN";
var boss = Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
boss.SetMode(Gameplay.Entities.Characters.Boss.BossMode.Fire);
Vector3 target = boss.transform.position + boss.transform.forward * 16f;
if (Physics.Raycast(target + Vector3.up * 20f, Vector3.down, out RaycastHit ground, 40f, -6917, QueryTriggerInteraction.Ignore)) target = ground.point;
bool ok = boss.TryLaunchMissiles(target, Vector3.up);
Gameplay.Entities.Characters.Boss.BossAreaStrike zone = null;
foreach (var z in Object.FindObjectsByType<Gameplay.Entities.Characters.Boss.BossAreaStrike>(FindObjectsSortMode.None))
    if ((z.transform.position - target).magnitude < 3f) zone = z;
var blaze = zone.transform.Find("Blaze").GetComponentsInChildren<ParticleSystem>(true);
var fireType = typeof(Gameplay.Entities.Characters.Boss.BossAreaStrike).GetField("_strikes", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
int beforeMax = 0, afterMax = 0, framesBefore = 0;
float start = Time.time;
UnityEditor.EditorApplication.CallbackFunction cb = null;
cb = () =>
{
    if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= cb; return; }
    int count = 0;
    foreach (var ps in blaze) count += ps.particleCount;
    int strikes = (int)fireType.GetValue(zone);
    if (strikes == 0) { beforeMax = Mathf.Max(beforeMax, count); framesBefore++; }
    else afterMax = Mathf.Max(afterMax, count);
    if (Time.time - start > 7f)
    {
        UnityEditor.EditorApplication.update -= cb;
        System.AppDomain.CurrentDomain.SetData("flashInfo", "launched=" + ok + " framesBeforeFirstHit=" + framesBefore + " blazeParticlesBeforeHit(max)=" + beforeMax +
            " afterHit(max)=" + afterMax + " errors: " + System.AppDomain.CurrentDomain.GetData("gameErrors"));
    }
};
UnityEditor.EditorApplication.update += cb;
return "watching";
