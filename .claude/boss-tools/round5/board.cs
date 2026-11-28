var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
var e = b.GetComponentInChildren<Gameplay.Entities.Characters.Boss.BossCockpitEntry>();
var pl = UnityEngine.GameObject.Find("Player").GetComponent<Gameplay.Entities.Characters.Player.FirstPersonController>();
if (!e.CanInteract) return "cannot board open=" + b.IsCockpitOpen;
System.AppDomain.CurrentDomain.SetData("probeSide", null);
System.AppDomain.CurrentDomain.SetData("probeMarks", inMarks);
System.AppDomain.CurrentDomain.SetData("probePrefix", "board");
e.Interact(pl.transform);
