var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
var p = b.GetComponent<Gameplay.Entities.Characters.Boss.BossPilotControl>();
var fl = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
typeof(Gameplay.Entities.Characters.Boss.BossPilotControl).GetField("_yaw", fl).SetValue(p, viewYaw);
typeof(Gameplay.Entities.Characters.Boss.BossPilotControl).GetField("_pitch", fl).SetValue(p, viewPitch);
return "view set " + viewYaw + "/" + viewPitch;
