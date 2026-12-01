using UnityEngine;
using UnityEditor;

// Give the rocket barrage the meteor's visual blaze: a copy of BossMeteorImpact/SmokeColumn/Blaze, spread to the
// volley radius, wired into BossAreaStrike._blaze so its emission follows the barrage fires (water still douses it).
if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
const string barragePath = "Assets/Contents/Prefabs/Boss/BossRocketBarrage.prefab";
const float spreadScale = 1.45f;
var meteor = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Contents/Prefabs/Boss/BossMeteorImpact.prefab");
Transform source = meteor.transform.Find("SmokeColumn/Blaze");
var root = PrefabUtility.LoadPrefabContents(barragePath);
var old = root.transform.Find("Blaze");
if (old != null) Object.DestroyImmediate(old.gameObject);
var blaze = Object.Instantiate(source.gameObject, root.transform);
blaze.name = "Blaze";
Matrix4x4 rel = meteor.transform.worldToLocalMatrix * source.localToWorldMatrix;
blaze.transform.localPosition = Vector3.zero;
blaze.transform.localRotation = rel.rotation;
blaze.transform.localScale = source.lossyScale;
foreach (Transform flame in blaze.transform)
    flame.localPosition = new Vector3(flame.localPosition.x * spreadScale, flame.localPosition.y, flame.localPosition.z * spreadScale);
var systems = blaze.GetComponentsInChildren<ParticleSystem>(true);
var strike = root.GetComponent<Gameplay.Entities.Characters.Boss.BossAreaStrike>();
var so = new SerializedObject(strike);
var list = so.FindProperty("_blaze");
list.arraySize = systems.Length;
for (int i = 0; i < systems.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = systems[i];
so.ApplyModifiedPropertiesWithoutUndo();
PrefabUtility.SaveAsPrefabAsset(root, barragePath);
PrefabUtility.UnloadPrefabContents(root);
return "blaze systems=" + systems.Length + " rot=" + rel.rotation.eulerAngles.ToString("F0");
