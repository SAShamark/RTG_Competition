#!/bin/bash
S="C:/Users/sasha/AppData/Local/Temp/claude/52c6e6caa8a89bc3/11f31218-b03e-48fb-b811-2193cb62f401/scratchpad"
G='if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN SESSION";'
ev(){ unity command script eval --caller plugin --skill unity-cli "$1" 2>&1 | grep -a -A 8 "result:\|rror\|message" | head -12; }
shot(){ ev "$G System.AppDomain.CurrentDomain.SetData(\"shotFile\", \"$S/$1\"); $(cat $S/game_shot.cs)" | cut -c1-150; }
for i in $(seq 1 40); do r=$(ev 'return "playing=" + UnityEditor.EditorApplication.isPlaying;'); if echo "$r" | grep -q "playing=False"; then break; fi; sleep 15; done
ev 'UnityEngine.Application.runInBackground = true; UnityEditor.EditorApplication.isPlaying = true; return "play";'
sleep 12
ev 'System.AppDomain.CurrentDomain.SetData("claude", "1"); var errors = new System.Text.StringBuilder(); System.AppDomain.CurrentDomain.SetData("gameErrors", errors); UnityEngine.Application.logMessageReceived += (m, s, t) => { if ((t == UnityEngine.LogType.Error || t == UnityEngine.LogType.Exception) && errors.Length < 3000) errors.AppendLine(m + " @ " + (s.Length > 250 ? s.Substring(0, 250) : s)); }; UnityEngine.GameObject.Find("Button_NewGame").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); return "new game (my session)";'
sleep 4
ev "$G UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.IntroCutscene>().Skip(); return \"intro skipped\";"
sleep 2
ev "$G UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.BossArrivalCutscene>().Skip(); return \"arrival skipped\";"
sleep 6
ev "$G var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>(); var e = b.GetComponentInChildren<Gameplay.Entities.Characters.Boss.BossCockpitEntry>(); var pl = UnityEngine.GameObject.Find(\"Player\").GetComponent<Gameplay.Entities.Characters.Player.FirstPersonController>(); if (!e.CanInteract) return \"cannot board open=\" + b.IsCockpitOpen; e.Interact(pl.transform); UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.BossBoardingCutscene>().Skip(); return \"boarded\";"
sleep 5
ev "$G var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>(); var p = b.GetComponent<Gameplay.Entities.Characters.Boss.BossPilotControl>(); string s = \"piloting=\" + p.IsActive + \" busy=\" + b.IsCockpitBusy + \" yaw=\" + b.transform.eulerAngles.y.ToString(\"F0\"); p.SetControlled(false); b.SetStrafing(true); b.Face(UnityEngine.Vector3.left); b.Move(UnityEngine.Vector3.forward); System.AppDomain.CurrentDomain.SetData(\"strafeStart\", b.transform.position); return s;"
sleep 6
ev "$G var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>(); var start = (UnityEngine.Vector3)System.AppDomain.CurrentDomain.GetData(\"strafeStart\"); var d = b.transform.position - start; string s = \"facing -X, input +Z (sideways): moved=\" + d.ToString(\"F1\") + \" yaw=\" + b.transform.eulerAngles.y.ToString(\"F0\") + \" blocked=\" + b.IsBlocked; b.Move(UnityEngine.Vector3.right); System.AppDomain.CurrentDomain.SetData(\"strafeStart\", b.transform.position); return s;"
sleep 5
ev "$G var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>(); var start = (UnityEngine.Vector3)System.AppDomain.CurrentDomain.GetData(\"strafeStart\"); var d = b.transform.position - start; string s = \"facing -X, input +X (backward): moved=\" + d.ToString(\"F1\") + \" yaw=\" + b.transform.eulerAngles.y.ToString(\"F0\") + \" blocked=\" + b.IsBlocked; b.Stop(); var target = b.transform.position + new UnityEngine.Vector3(-16f, 0f, 3f); target.y = 0f; b.AimAt(target); System.AppDomain.CurrentDomain.SetData(\"aimPoint\", target); return s + \" fire=\" + b.TryFire();"
shot h_meteor.jpg
ev "$G var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>(); var target = (UnityEngine.Vector3)System.AppDomain.CurrentDomain.GetData(\"aimPoint\"); return \"missiles=\" + b.TryLaunchMissiles(target);"
shot h_launch.jpg
sleep 2
shot h_barrage.jpg
sleep 5
ev "$G var target = (UnityEngine.Vector3)System.AppDomain.CurrentDomain.GetData(\"aimPoint\"); int fires = 0; foreach (var f in Gameplay.Entities.Interactive.FireSource.Active) if (!f.IsOut && (f.transform.position - target).magnitude < 9f) fires++; return \"fires near target=\" + fires + \" | ERRORS: \" + System.AppDomain.CurrentDomain.GetData(\"gameErrors\");"
shot h_fire.jpg
ev "$G UnityEditor.EditorApplication.isPlaying = false; return \"stopped my session\";"
