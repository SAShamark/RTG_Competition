var sb = new System.Text.StringBuilder();
foreach (var z in UnityEngine.Object.FindObjectsByType<Gameplay.Entities.Characters.Boss.BossAreaStrike>()) {
  sb.Append(z.name + " pos=" + z.transform.position.ToString("F2") + " up=" + z.transform.up.ToString("F2") + " | ");
  foreach (var f in z.GetComponentsInChildren<Gameplay.Entities.Characters.Boss.BossBlazeFlame>()) sb.Append(f.name + (f.Fire != null ? "@" + f.transform.position.ToString("F1") + " i=" + f.Fire.Intensity.ToString("F2") : "-") + " ");
}
return sb.ToString() + " fires=" + Gameplay.Entities.Interactive.FireSource.Active.Count;
