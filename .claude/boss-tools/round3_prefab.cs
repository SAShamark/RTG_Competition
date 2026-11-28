if (UnityEditor.EditorApplication.isPlaying) return "PLAYING - abort";
if (UnityEditor.EditorUtility.scriptCompilationFailed) return "COMPILE FAILED";
string sfx = "Assets/Contents/Audio/SFX/";
var config = UnityEditor.AssetDatabase.LoadAssetAtPath<Services.Audio.AudioConfig>("Assets/Contents/Data/AudioConfig.asset");
var aso = new UnityEditor.SerializedObject(config);
var sounds = aso.FindProperty("_sounds");
System.Action<int, string[], float, float, float> entry = (type, paths, volume, spatial, distance) =>
{
    UnityEditor.SerializedProperty el = null;
    for (int i = 0; i < sounds.arraySize; i++) if (sounds.GetArrayElementAtIndex(i).FindPropertyRelative("_type").intValue == type) el = sounds.GetArrayElementAtIndex(i);
    if (el == null) { sounds.arraySize++; el = sounds.GetArrayElementAtIndex(sounds.arraySize - 1); el.FindPropertyRelative("_pitch").vector2Value = UnityEngine.Vector2.one; }
    el.FindPropertyRelative("_type").intValue = type;
    var clips = el.FindPropertyRelative("_clips");
    clips.arraySize = paths.Length;
    for (int i = 0; i < paths.Length; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>(paths[i]);
    el.FindPropertyRelative("_volume").floatValue = volume;
    el.FindPropertyRelative("_spatialBlend").floatValue = spatial;
    el.FindPropertyRelative("_maxDistance").floatValue = distance;
};
entry(97, new[] { sfx + "Boss_Smash_0.wav", sfx + "Boss_Smash_1.wav", sfx + "Boss_Smash_2.wav" }, 1f, 1f, 90f);
entry(99, new[] { sfx + "Boss_Hero_Stomp.wav" }, 1f, 0.3f, 200f);
entry(100, new[] { "Assets/Contents/Audio/Cutscene/SFX_SlowMoWhoosh.wav" }, 0.9f, 0f, 200f);
aso.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(config);

string prefabPath = "Assets/Contents/Prefabs/Characters/BossMech.prefab";
var go = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
var control = go.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>();
var so = new UnityEditor.SerializedObject(control);
so.FindProperty("_locomotion._turnSpeed").floatValue = 70f;
so.FindProperty("_locomotion._clipTurnRate").floatValue = 42f;
so.FindProperty("_locomotion._maxCycleSpeed").floatValue = 2f;
so.FindProperty("_legs._maxLockDrift").floatValue = 1.5f;
so.FindProperty("_footsteps._dentLifetime").floatValue = 12f;
so.FindProperty("_footsteps._dentFadeOut").floatValue = 4f;
so.FindProperty("_footsteps._bodyReach").floatValue = 2.3f;
var steps = go.transform.Find("Footsteps");
var dentList = new System.Collections.Generic.List<UnityEngine.Rendering.Universal.DecalProjector>(steps.GetComponentsInChildren<UnityEngine.Rendering.Universal.DecalProjector>(true));
int wanted = 48;
while (dentList.Count < wanted)
{
    var clone = UnityEngine.Object.Instantiate(dentList[0].gameObject, steps);
    clone.name = "Dent_" + dentList.Count;
    clone.SetActive(false);
    dentList.Add(clone.GetComponent<UnityEngine.Rendering.Universal.DecalProjector>());
}
var dents = so.FindProperty("_footsteps._dents");
dents.arraySize = dentList.Count;
for (int i = 0; i < dentList.Count; i++) dents.GetArrayElementAtIndex(i).objectReferenceValue = dentList[i];
so.ApplyModifiedPropertiesWithoutUndo();
int dust = 0;
foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
{
    if (!ps.name.StartsWith("Dust_")) continue;
    var main = ps.main;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(1.2f, 2.1f);
    main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(0.7f, 2f);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.7f, 1.3f);
    main.maxParticles = 40;
    var em = ps.emission;
    em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)7) });
    var sh = ps.shape; sh.radius = 0.55f;
    dust++;
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(go);
UnityEditor.AssetDatabase.SaveAssets();
return "prefab: dents=" + dentList.Count + " dust=" + dust + " sounds=" + sounds.arraySize;
