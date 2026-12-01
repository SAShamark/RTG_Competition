var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
UnityEngine.Vector3 bp = b.transform.position;
UnityEngine.Vector3 aim = UnityEngine.Vector3.zero; UnityEngine.Vector3 n = UnityEngine.Vector3.up; string what = "none";
int mask = -6149;
if (kind == "ground") {
  UnityEngine.Vector3 p = bp + b.transform.forward * 16f + b.transform.right * sideOff;
  if (UnityEngine.Physics.Raycast(p + UnityEngine.Vector3.up * 3f, UnityEngine.Vector3.down, out UnityEngine.RaycastHit h, 30f, mask, UnityEngine.QueryTriggerInteraction.Ignore)) { aim = h.point; n = h.normal; what = h.collider.name; }
} else if (kind == "car") {
  float best = 1e9f;
  foreach (var c in UnityEngine.Object.FindObjectsByType<Gameplay.Entities.Characters.Boss.BossCrushable>()) {
    float d = (c.transform.position - bp).magnitude; if (d < 8f || d > best) continue;
    var r = c.GetComponentInChildren<UnityEngine.Renderer>(); if (r == null) continue;
    UnityEngine.Vector3 top = r.bounds.center + UnityEngine.Vector3.up * (r.bounds.extents.y + 2f);
    if (UnityEngine.Physics.Raycast(top, UnityEngine.Vector3.down, out UnityEngine.RaycastHit h, 6f, mask, UnityEngine.QueryTriggerInteraction.Ignore)) { best = d; aim = h.point; n = h.normal; what = c.name + "/" + h.collider.name; }
  }
} else if (kind == "point") {
  if (UnityEngine.Physics.Raycast(new UnityEngine.Vector3(px, 25f, pz), UnityEngine.Vector3.down, out UnityEngine.RaycastHit h, 60f, mask, UnityEngine.QueryTriggerInteraction.Ignore)) { aim = h.point; n = h.normal; what = h.collider.name; }
} else if (kind == "wall") {
  float best = 1e9f;
  for (int i = 0; i < 24; i++) {
    UnityEngine.Vector3 dir = UnityEngine.Quaternion.Euler(0f, i * 15f, 0f) * UnityEngine.Vector3.forward;
    if (UnityEngine.Physics.Raycast(bp + UnityEngine.Vector3.up * 7f, dir, out UnityEngine.RaycastHit h, 60f, mask, UnityEngine.QueryTriggerInteraction.Ignore) && h.distance > 12f && h.distance < best && UnityEngine.Mathf.Abs(h.normal.y) < 0.2f) { best = h.distance; aim = h.point; n = h.normal; what = h.collider.name; }
  }
}
if (what == "none") return "NO TARGET";
UnityEngine.Vector3 back = (bp - aim); back.y = 0f; back = UnityEngine.Quaternion.Euler(0f, camYaw, 0f) * back.normalized;
UnityEngine.Vector3 camPos = aim + back * camDist + UnityEngine.Vector3.up * camHeight;
if (kind == "wall") camPos = aim + n * camDist + UnityEngine.Vector3.up * 2f + UnityEngine.Vector3.Cross(n, UnityEngine.Vector3.up) * 5f;
UnityEngine.Vector3 look = aim + UnityEngine.Vector3.up * lookUp;
System.AppDomain.CurrentDomain.SetData("probeSide", new float[] { camPos.x, camPos.y, camPos.z, look.x, look.y, look.z, 60f });
System.AppDomain.CurrentDomain.SetData("probeMarks", inMarks);
System.AppDomain.CurrentDomain.SetData("probePrefix", tag);
b.SetMode(mode);
bool ok = b.TryLaunchMissiles(aim, n);
string res = tag + " ok=" + ok + " aim=" + aim.ToString("F1") + " n=" + n.ToString("F2") + " hit=" + what + " boss=" + bp.ToString("F1");
