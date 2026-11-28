if (UnityEditor.EditorApplication.isPlaying) return "PLAYING - abort";
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.name != "Location") return "active scene is " + scene.name;
var busStop = UnityEngine.GameObject.Find("BusStop").transform;
var shelter = busStop.Find("bus-stop").gameObject;
var sign = busStop.Find("bus-stop-sign").gameObject;
var smash = UnityEngine.GameObject.Find("Smash_BusStop").GetComponent<Gameplay.Entities.Characters.Boss.BossSmashable>();
var mesh = shelter.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
var materials = shelter.GetComponent<UnityEngine.MeshRenderer>().sharedMaterials;
var verts = mesh.vertices; var normals = mesh.normals; var uvs = mesh.uv;
bool hasUv = uvs.Length == verts.Length;

// weld by position and find connected islands
var weld = new System.Collections.Generic.Dictionary<UnityEngine.Vector3Int, int>();
var welded = new int[verts.Length];
for (int i = 0; i < verts.Length; i++)
{
    var key = UnityEngine.Vector3Int.RoundToInt(verts[i] * 2000f);
    if (!weld.TryGetValue(key, out int id)) { id = weld.Count; weld[key] = id; }
    welded[i] = id;
}
var parent = new int[weld.Count];
for (int i = 0; i < parent.Length; i++) parent[i] = i;
System.Func<int, int> find = null;
find = x => { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; };
var tris = new System.Collections.Generic.List<int[]>();
for (int s = 0; s < mesh.subMeshCount; s++)
{
    var t = mesh.GetTriangles(s);
    for (int i = 0; i < t.Length; i += 3)
    {
        tris.Add(new[] { t[i], t[i + 1], t[i + 2], s });
        int a = find(welded[t[i]]), b = find(welded[t[i + 1]]), c = find(welded[t[i + 2]]);
        parent[b] = a; parent[find(c)] = a;
    }
}
float cell = 1.15f;
var groups = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<int[]>>();
var islandBounds = new System.Collections.Generic.Dictionary<int, UnityEngine.Bounds>();
foreach (var t in tris)
{
    int island = find(welded[t[0]]);
    var b = islandBounds.ContainsKey(island) ? islandBounds[island] : new UnityEngine.Bounds(verts[t[0]], UnityEngine.Vector3.zero);
    b.Encapsulate(verts[t[0]]); b.Encapsulate(verts[t[1]]); b.Encapsulate(verts[t[2]]);
    islandBounds[island] = b;
}
foreach (var t in tris)
{
    int island = find(welded[t[0]]);
    var b = islandBounds[island];
    var c = (verts[t[0]] + verts[t[1]] + verts[t[2]]) / 3f;
    string key = island.ToString();
    if (b.size.x > 1.6f) key += "x" + UnityEngine.Mathf.FloorToInt((c.x - b.min.x) / cell);
    if (b.size.y > 1.6f) key += "y" + UnityEngine.Mathf.FloorToInt((c.y - b.min.y) / cell);
    if (b.size.z > 1.6f) key += "z" + UnityEngine.Mathf.FloorToInt((c.z - b.min.z) / cell);
    if (!groups.ContainsKey(key)) groups[key] = new System.Collections.Generic.List<int[]>();
    groups[key].Add(t);
}
// merge tiny groups into the nearest larger one
var list = new System.Collections.Generic.List<System.Collections.Generic.List<int[]>>(groups.Values);
System.Func<System.Collections.Generic.List<int[]>, UnityEngine.Bounds> boundsOf = g =>
{
    var b = new UnityEngine.Bounds(verts[g[0][0]], UnityEngine.Vector3.zero);
    foreach (var t in g) { b.Encapsulate(verts[t[0]]); b.Encapsulate(verts[t[1]]); b.Encapsulate(verts[t[2]]); }
    return b;
};
list.Sort((a, b) => boundsOf(b).size.magnitude.CompareTo(boundsOf(a).size.magnitude));
int maxPieces = 22;
while (list.Count > maxPieces || (list.Count > 1 && boundsOf(list[list.Count - 1]).size.magnitude < 0.25f))
{
    var small = list[list.Count - 1];
    list.RemoveAt(list.Count - 1);
    var sc = boundsOf(small).center;
    int best = 0; float bestDist = float.MaxValue;
    for (int i = 0; i < list.Count; i++)
    {
        float d = boundsOf(list[i]).SqrDistance(sc);
        if (d < bestDist) { bestDist = d; best = i; }
    }
    list[best].AddRange(small);
}

string assetPath = "Assets/Contents/Meshes/BusStopPieces.asset";
UnityEditor.AssetDatabase.DeleteAsset(assetPath);
var holder = smash.transform.Find("Pieces");
if (holder != null) UnityEngine.Object.DestroyImmediate(holder.gameObject);
holder = new UnityEngine.GameObject("Pieces").transform;
holder.SetParent(smash.transform, false);
int debrisLayer = UnityEngine.LayerMask.NameToLayer("Debris");
var bodies = new System.Collections.Generic.List<UnityEngine.Rigidbody>();
for (int p = 0; p < list.Count; p++)
{
    var g = list[p];
    var gb = boundsOf(g);
    var map = new System.Collections.Generic.Dictionary<int, int>();
    var pv = new System.Collections.Generic.List<UnityEngine.Vector3>();
    var pn = new System.Collections.Generic.List<UnityEngine.Vector3>();
    var pu = new System.Collections.Generic.List<UnityEngine.Vector2>();
    var subs = new System.Collections.Generic.SortedDictionary<int, System.Collections.Generic.List<int>>();
    foreach (var t in g)
    {
        if (!subs.ContainsKey(t[3])) subs[t[3]] = new System.Collections.Generic.List<int>();
        for (int k = 0; k < 3; k++)
        {
            if (!map.TryGetValue(t[k], out int idx))
            {
                idx = pv.Count; map[t[k]] = idx;
                pv.Add(verts[t[k]] - gb.center); pn.Add(normals[t[k]]);
                pu.Add(hasUv ? uvs[t[k]] : UnityEngine.Vector2.zero);
            }
            subs[t[3]].Add(idx);
        }
    }
    var pm = new UnityEngine.Mesh { name = "BusStopPiece_" + p };
    pm.SetVertices(pv); pm.SetNormals(pn); pm.SetUVs(0, pu);
    pm.subMeshCount = subs.Count;
    var mats = new UnityEngine.Material[subs.Count];
    int si = 0;
    foreach (var kv in subs) { pm.SetTriangles(kv.Value, si); mats[si] = materials[kv.Key]; si++; }
    pm.RecalculateBounds();
    if (p == 0) UnityEditor.AssetDatabase.CreateAsset(pm, assetPath); else UnityEditor.AssetDatabase.AddObjectToAsset(pm, assetPath);
    var pg = new UnityEngine.GameObject("Piece_" + p);
    pg.transform.SetParent(holder, false);
    pg.transform.SetPositionAndRotation(shelter.transform.TransformPoint(gb.center), shelter.transform.rotation);
    pg.transform.localScale = shelter.transform.lossyScale;
    pg.AddComponent<UnityEngine.MeshFilter>().sharedMesh = pm;
    pg.AddComponent<UnityEngine.MeshRenderer>().sharedMaterials = mats;
    var body = pg.AddComponent<UnityEngine.Rigidbody>();
    body.isKinematic = true;
    body.mass = UnityEngine.Mathf.Clamp(gb.size.x * gb.size.y * gb.size.z * 300f + 4f, 4f, 120f);
    var cg = new UnityEngine.GameObject("DebrisCollider");
    cg.layer = debrisLayer;
    cg.transform.SetParent(pg.transform, false);
    var box = cg.AddComponent<UnityEngine.BoxCollider>();
    box.size = UnityEngine.Vector3.Max(pm.bounds.size, UnityEngine.Vector3.one * 0.05f);
    box.center = pm.bounds.center;
    pg.SetActive(false);
    bodies.Add(body);
}
// the intact shelter is no longer a flying piece itself
var shelterBody = shelter.GetComponent<UnityEngine.Rigidbody>();
if (shelterBody != null) UnityEngine.Object.DestroyImmediate(shelterBody);
var oldCollider = shelter.transform.Find("DebrisCollider");
if (oldCollider != null) UnityEngine.Object.DestroyImmediate(oldCollider.gameObject);
bodies.Add(sign.GetComponent<UnityEngine.Rigidbody>());

var so = new UnityEditor.SerializedObject(smash);
var pieces = so.FindProperty("_pieces");
pieces.arraySize = bodies.Count;
for (int i = 0; i < bodies.Count; i++) pieces.GetArrayElementAtIndex(i).objectReferenceValue = bodies[i];
var intact = so.FindProperty("_intactParts");
intact.arraySize = 1;
intact.GetArrayElementAtIndex(0).objectReferenceValue = shelter;
so.FindProperty("_push").floatValue = 5.5f;
so.FindProperty("_lift").floatValue = 4f;
so.FindProperty("_scatter").floatValue = 2.2f;
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "islands=" + islandBounds.Count + " pieces=" + list.Count + " tris=" + tris.Count;
