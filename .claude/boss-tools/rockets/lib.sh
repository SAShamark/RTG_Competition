#!/bin/bash
S="C:/Users/sasha/AppData/Local/Temp/claude/4101c4681fa7a804/44473eff-c83f-4d25-a05e-71e260885aa9/scratchpad"
cd /c/Repositories/RTG_Competition
G='if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN SESSION";'
ev(){ unity command script eval --caller plugin --skill unity-cli "$1" 2>&1 | grep -a -A 12 "result:\|rror\|message" | head -${2:-14}; }
evf(){ ev "$G $(cat $S/$1)" ${2:-14}; }
errors(){ ev "$G return \"ERRORS: \" + System.AppDomain.CurrentDomain.GetData(\"gameErrors\") + \" | probe: \" + System.AppDomain.CurrentDomain.GetData(\"probeInfo\");" 30; }
stop(){ ev "$G UnityEditor.EditorApplication.isPlaying = false; return \"stopped my session\";"; }
start_game(){
  r=$(ev 'return "playing=" + UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode + " compiling=" + UnityEditor.EditorApplication.isCompiling;')
  echo "$r"
  if ! echo "$r" | grep -q "playing=False compiling=False"; then echo "EDITOR BUSY"; return 1; fi
  ev 'UnityEngine.Application.runInBackground = true; UnityEditor.EditorApplication.isPlaying = true; return "play";'
  sleep 14
  r=$(ev 'if (!UnityEngine.Application.isPlaying || UnityEngine.Time.frameCount < 60) return "NOT READY"; System.AppDomain.CurrentDomain.SetData("claude", "1"); System.AppDomain.CurrentDomain.SetData("shotDir", "'$S'/shots"); var errors = new System.Text.StringBuilder(); System.AppDomain.CurrentDomain.SetData("gameErrors", errors); UnityEngine.Application.logMessageReceived += (m, s, t) => { if ((t == UnityEngine.LogType.Error || t == UnityEngine.LogType.Exception) && errors.Length < 4000) errors.AppendLine(m + " @ " + (s.Length > 300 ? s.Substring(0, 300) : s)); }; UnityEngine.GameObject.Find("Button_NewGame").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); return "new game (my session)";')
  echo "$r"
  if ! echo "$r" | grep -q "my session"; then return 1; fi
  sleep 4
  ev "$G UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.IntroCutscene>().Skip(); return \"intro skipped\";"
  sleep 2
  ev "$G UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.BossArrivalCutscene>().Skip(); return \"arrival skipped\";"
  sleep 6
}
shoot () 
{ 
    ev "$G string kind = \"$1\"; float sideOff = $2f; float px = $3f; float pz = $4f; float camYaw = $5f; float camDist = $6f; float camHeight = $7f; float lookUp = 1f; string tag = \"$8\"; var mode = Gameplay.Entities.Characters.Boss.BossMode.$9; var inMarks = new float[] { ${10} }; $(cat $S/shoot.cs) $(cat $S/probe.cs) return res;" 8
}
start_boss(){
  r=$(ev 'return "playing=" + UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode + " compiling=" + UnityEditor.EditorApplication.isCompiling;'); echo "$r"
  echo "$r" | grep -q "playing=False compiling=False" || { echo "EDITOR BUSY"; return 1; }
  ev 'UnityEngine.Application.runInBackground = true; UnityEditor.EditorApplication.isPlaying = true; return "play";' 3
  ok=0; for i in 1 2 3 4 5 6 7 8; do sleep 6; r=$(ev 'return "state playing=" + UnityEngine.Application.isPlaying + " marker=" + System.AppDomain.CurrentDomain.GetData("claude") + " btn=" + (UnityEngine.GameObject.Find("Button_BossLevel") != null);'); if echo "$r" | grep -q "playing=True marker= btn=True"; then ok=1; break; fi; done
  [ $ok = 1 ] || { echo "NOT READY $r"; return 1; }
  ev 'if (System.AppDomain.CurrentDomain.GetData("claude") != null) return "ALREADY MARKED"; System.AppDomain.CurrentDomain.SetData("claude", "1"); System.AppDomain.CurrentDomain.SetData("shotDir", "'$S'/shots"); var errors = new System.Text.StringBuilder(); System.AppDomain.CurrentDomain.SetData("gameErrors", errors); UnityEngine.Application.logMessageReceived += (m, s, t) => { if ((t == UnityEngine.LogType.Error || t == UnityEngine.LogType.Exception) && errors.Length < 4000) errors.AppendLine(m + " @ " + (s.Length > 300 ? s.Substring(0, 300) : s)); }; UnityEngine.GameObject.Find("Button_BossLevel").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); return "boss level (my session)";' 4; sleep 8
  ev "$G var c = UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.IntroCutscene>(); if (c != null) c.Skip(); var a = UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.BossArrivalCutscene>(); if (a != null) a.Skip(); return \"skipped\";" 4; sleep 7
  ev "$G var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>(); var e = b.GetComponentInChildren<Gameplay.Entities.Characters.Boss.BossCockpitEntry>(); var pl = UnityEngine.GameObject.Find(\"Player\").GetComponent<Gameplay.Entities.Characters.Player.FirstPersonController>(); if (!e.CanInteract) return \"cannot board\"; e.Interact(pl.transform); UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.BossBoardingCutscene>().Skip(); return \"boarded\";" 4; sleep 7
}
