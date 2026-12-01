var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Contents/Prefabs/Boss/BossMeteorImpact.prefab");
UnityEngine.Vector3 p = b.transform.position - b.transform.forward * 14f;
UnityEngine.Physics.Raycast(p + UnityEngine.Vector3.up * 3f, UnityEngine.Vector3.down, out UnityEngine.RaycastHit h, 30f, -6149, UnityEngine.QueryTriggerInteraction.Ignore);
Services.PrefabPool.Take(prefab, h.point, UnityEngine.Quaternion.FromToRotation(UnityEngine.Vector3.up, h.normal));
UnityEngine.Vector3 camPos = h.point + b.transform.right * 12f + UnityEngine.Vector3.up * 6f;
System.AppDomain.CurrentDomain.SetData("probeSide", new float[] { camPos.x, camPos.y, camPos.z, h.point.x, h.point.y + 1.5f, h.point.z, 60f });
System.AppDomain.CurrentDomain.SetData("probeMarks", new float[] { 2f, 6f });
System.AppDomain.CurrentDomain.SetData("probePrefix", "m");
