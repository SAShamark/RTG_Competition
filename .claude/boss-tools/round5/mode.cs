var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
var cp = b.transform.TransformPoint(new UnityEngine.Vector3(3.2f, 5.2f, 8.5f)); var lp = b.transform.TransformPoint(new UnityEngine.Vector3(0f, 3.6f, 0.4f));
System.AppDomain.CurrentDomain.SetData("probeSide", new float[] { cp.x, cp.y, cp.z, lp.x, lp.y, lp.z, 38f });
System.AppDomain.CurrentDomain.SetData("probeMarks", inMarks);
System.AppDomain.CurrentDomain.SetData("probePrefix", tag);
b.SetMode(toMode);
