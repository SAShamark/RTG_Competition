using UnityEngine;
using UnityEditor;

// Rocket fires must build up: hits barely feed nearby fires, and the blaze systems have no start bursts.
if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
const string path = "Assets/Contents/Prefabs/Boss/BossRocketBarrage.prefab";
var root = PrefabUtility.LoadPrefabContents(path);
var so = new SerializedObject(root.GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>());
so.FindProperty("_firePower").floatValue = 0.03f;
so.ApplyModifiedPropertiesWithoutUndo();
int bursts = 0;
foreach (var ps in root.transform.Find("Blaze").GetComponentsInChildren<ParticleSystem>(true))
{
    var emission = ps.emission;
    bursts += emission.burstCount;
    emission.SetBursts(new ParticleSystem.Burst[0]);
}
PrefabUtility.SaveAsPrefabAsset(root, path);
PrefabUtility.UnloadPrefabContents(root);
return "firePower=0.03 bursts removed=" + bursts;
