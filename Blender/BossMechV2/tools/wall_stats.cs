using UnityEngine;

// Edit mode: shoot rays at building facades around the level and compare the old wall rule (4/4 probes, 0.5 deep)
// with the new one (3/4 probes, 1.5 deep). Also checks that thin props (posts, cars) are still rejected.
int mask = -6917;
bool Probe(Vector3 point, Vector3 normal, float depth, int need)
{
    var frame = Quaternion.FromToRotation(Vector3.up, normal);
    int hits = 0;
    for (int i = 0; i < 4; i++)
    {
        Vector3 offset = frame * (Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward * 2f);
        if (Physics.Raycast(point + offset + normal * depth, -normal, depth * 2f, mask, QueryTriggerInteraction.Ignore)) hits++;
    }
    return hits >= need;
}
int facades = 0, oldOk = 0, newOk = 0, props = 0, propsWall = 0;
var names = new System.Collections.Generic.Dictionary<string, int>();
for (float x = -60f; x <= 80f; x += 6f)
for (float z = -80f; z <= 40f; z += 6f)
for (int a = 0; a < 8; a++)
for (float y = 2f; y <= 12f; y += 3f)
{
    Vector3 o = new Vector3(x, y, z);
    Vector3 dir = Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward;
    if (!Physics.Raycast(o, dir, out RaycastHit hit, 15f, mask, QueryTriggerInteraction.Ignore)) continue;
    if (Mathf.Abs(hit.normal.y) > 0.3f || hit.collider.gameObject.layer == 2) continue;
    float h = hit.collider.bounds.size.y;
    if (h > 8f)
    {
        facades++;
        if (Probe(hit.point, hit.normal, 0.5f, 4)) oldOk++;
        if (Probe(hit.point, hit.normal, 1.5f, 3)) newOk++;
    }
    else if (h < 3f && Mathf.Min(hit.collider.bounds.size.x, hit.collider.bounds.size.z) < 2.5f)
    {
        props++;
        if (Probe(hit.point, hit.normal, 1.5f, 3)) { propsWall++; names[hit.collider.name] = names.TryGetValue(hit.collider.name, out int n) ? n + 1 : 1; }
    }
}
string top = "";
foreach (var kv in names) top += kv.Key + ":" + kv.Value + " ";
return "facade hits=" + facades + " old rule wall=" + oldOk + " new rule wall=" + newOk + " | small props=" + props + " counted as wall=" + propsWall + " " + top;
