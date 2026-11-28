if (UnityEditor.EditorApplication.isPlaying) return "PLAYING - abort";
if (UnityEditor.EditorUtility.scriptCompilationFailed) return "COMPILE FAILED";
string sfx = "Assets/Contents/Audio/SFX/";
var config = UnityEditor.AssetDatabase.LoadAssetAtPath<Services.Audio.AudioConfig>("Assets/Contents/Data/AudioConfig.asset");
var so = new UnityEditor.SerializedObject(config);
var sounds = so.FindProperty("_sounds");
var entries = new[]
{
    new { type = 90, clips = new[] { "Boss_Step_0", "Boss_Step_1", "Boss_Step_2" }, volume = 1f, pitch = new UnityEngine.Vector2(0.9f, 1.08f), distance = 70f },
    new { type = 91, clips = new[] { "Boss_Engine_Loop" }, volume = 0.45f, pitch = UnityEngine.Vector2.one, distance = 45f },
    new { type = 92, clips = new[] { "Boss_Shot_Fire" }, volume = 0.9f, pitch = new UnityEngine.Vector2(0.95f, 1.05f), distance = 90f },
    new { type = 93, clips = new[] { "Boss_Shot_Water" }, volume = 0.85f, pitch = new UnityEngine.Vector2(0.95f, 1.05f), distance = 90f },
    new { type = 94, clips = new[] { "Boss_Mode_Switch" }, volume = 0.8f, pitch = UnityEngine.Vector2.one, distance = 60f },
    new { type = 95, clips = new[] { "Boss_Cockpit_Open" }, volume = 0.9f, pitch = UnityEngine.Vector2.one, distance = 60f },
    new { type = 96, clips = new[] { "Boss_Cockpit_Close" }, volume = 0.9f, pitch = UnityEngine.Vector2.one, distance = 60f },
    new { type = 97, clips = new[] { "Boss_Smash_0", "Boss_Smash_1" }, volume = 1f, pitch = new UnityEngine.Vector2(0.9f, 1.1f), distance = 80f },
    new { type = 98, clips = new[] { "Boss_Horn" }, volume = 0.7f, pitch = UnityEngine.Vector2.one, distance = 150f },
};
int added = 0;
foreach (var e in entries)
{
    UnityEditor.SerializedProperty el = null;
    for (int i = 0; i < sounds.arraySize; i++)
    {
        if (sounds.GetArrayElementAtIndex(i).FindPropertyRelative("_type").intValue == e.type) el = sounds.GetArrayElementAtIndex(i);
    }
    if (el == null)
    {
        sounds.arraySize++;
        el = sounds.GetArrayElementAtIndex(sounds.arraySize - 1);
        added++;
    }
    el.FindPropertyRelative("_type").intValue = e.type;
    var clips = el.FindPropertyRelative("_clips");
    clips.arraySize = e.clips.Length;
    for (int i = 0; i < e.clips.Length; i++)
    {
        var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>(sfx + e.clips[i] + ".wav");
        if (clip == null) return "missing clip " + e.clips[i];
        clips.GetArrayElementAtIndex(i).objectReferenceValue = clip;
    }
    el.FindPropertyRelative("_volume").floatValue = e.volume;
    el.FindPropertyRelative("_pitch").vector2Value = e.pitch;
    el.FindPropertyRelative("_spatialBlend").floatValue = 1f;
    el.FindPropertyRelative("_maxDistance").floatValue = e.distance;
}
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(config);

string prefabPath = "Assets/Contents/Prefabs/Characters/BossMech.prefab";
var go = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
var cso = new UnityEditor.SerializedObject(go.GetComponent<Gameplay.Entities.Characters.Boss.BossMechControl>());
cso.FindProperty("_footsteps._sound").intValue = 90;
cso.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(go);

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
int smash = 0;
if (scene.name == "Location")
{
    foreach (var s in UnityEngine.Object.FindObjectsByType<Gameplay.Entities.Characters.Boss.BossSmashable>(UnityEngine.FindObjectsInactive.Include))
    {
        var sso = new UnityEditor.SerializedObject(s);
        sso.FindProperty("_sound").intValue = 97;
        sso.ApplyModifiedPropertiesWithoutUndo();
        smash++;
    }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
}
UnityEditor.AssetDatabase.SaveAssets();
return "audio config entries added=" + added + " total=" + sounds.arraySize + " smashables=" + smash + " scene=" + scene.name;
