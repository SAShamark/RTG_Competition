if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING - abort";
var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/Contents/Materials/M_BossFireParticle.mat");
const string P = "Assets/Contents/Materials/M_BossFrostParticle.mat";
var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(P);
if (m == null) { m = new UnityEngine.Material(src); UnityEditor.AssetDatabase.CreateAsset(m, P); }
string info = "base=" + src.GetColor("_BaseColor") + " tex=" + (src.GetTexture("_BaseMap") ? src.GetTexture("_BaseMap").name : "none") + " emis=" + (src.HasProperty("_EmissionColor") ? src.GetColor("_EmissionColor").ToString() : "-") + " blend=" + (src.HasProperty("_Blend") ? src.GetFloat("_Blend").ToString() : "-");
var c = src.GetColor("_BaseColor");
m.SetColor("_BaseColor", new UnityEngine.Color(c.b * 0.5f + 0.25f, (c.g + c.r) * 0.5f, UnityEngine.Mathf.Max(c.r, c.b) * 1.2f, c.a));
if (src.HasProperty("_EmissionColor")) { var e = src.GetColor("_EmissionColor"); m.SetColor("_EmissionColor", new UnityEngine.Color(e.b * 0.5f, (e.g + e.r) * 0.5f, UnityEngine.Mathf.Max(e.r, e.b) * 1.2f, e.a)); }
UnityEditor.EditorUtility.SetDirty(m);
var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Contents/Prefabs/Characters/BossMech.prefab");
var white = new UnityEngine.Gradient();
white.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(new UnityEngine.Color(0.75f, 0.9f, 1f), 1f) }, new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(0.85f, 0.4f), new UnityEngine.GradientAlphaKey(0f, 1f) });
foreach (var ms in root.GetComponentsInChildren<Gameplay.Entities.Characters.Boss.BossMissile>(true)) { var so = new UnityEditor.SerializedObject(ms); so.FindProperty("_frostMaterial").objectReferenceValue = m; so.FindProperty("_frostTrail").gradientValue = white; so.FindProperty("_frostExhaust").colorValue = UnityEngine.Color.white; so.ApplyModifiedPropertiesWithoutUndo(); }
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, "Assets/Contents/Prefabs/Characters/BossMech.prefab"); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
UnityEditor.AssetDatabase.SaveAssets();
return info;
