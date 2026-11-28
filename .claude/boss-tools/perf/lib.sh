#!/bin/bash
S="C:/Users/sasha/AppData/Local/Temp/claude/52c6e6caa8a89bc3/036580aa-5711-4c27-8e0b-469d5cf5761a/scratchpad"
cd /c/Repositories/RTG_Competition
G='if (System.AppDomain.CurrentDomain.GetData("claude") == null || !UnityEditor.EditorApplication.isPlaying) return "FOREIGN SESSION";'
ev(){ unity command script eval --caller plugin --skill unity-cli "$1" 2>&1 | grep -a -A 12 "result:\|rror\|message" | grep -av "^diagnostics" | head -${2:-14}; }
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
