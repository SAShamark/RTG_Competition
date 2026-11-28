#!/bin/bash
S="C:/Users/sasha/AppData/Local/Temp/claude/52c6e6caa8a89bc3/11f31218-b03e-48fb-b811-2193cb62f401/scratchpad"
ev(){ unity command script eval --caller plugin --skill unity-cli "$1" 2>&1 | grep -a -A 8 "result:\|rror\|message" | head -14; }
ev 'if (UnityEditor.EditorApplication.isPlaying) { UnityEditor.EditorApplication.isPlaying = false; return "stopping"; } return "idle";'
sleep 5
unity status --until-ready >/dev/null 2>&1
ev 'UnityEngine.Application.runInBackground = true; UnityEditor.EditorApplication.isPlaying = true; return "play";'
sleep 12
ev 'var errors = new System.Text.StringBuilder(); System.AppDomain.CurrentDomain.SetData("gameErrors", errors); UnityEngine.Application.logMessageReceived += (m, s, t) => { if ((t == UnityEngine.LogType.Error || t == UnityEngine.LogType.Exception) && errors.Length < 3000) errors.AppendLine(m + " @ " + (s.Length > 300 ? s.Substring(0, 300) : s)); }; var b = UnityEngine.GameObject.Find("Button_NewGame"); if (b == null) return "no Button_NewGame"; b.GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); return "new game clicked";'
sleep 5
ev 'var intro = UnityEngine.Object.FindAnyObjectByType<Gameplay.Cinematics.IntroCutscene>(); intro.Skip(); return "intro skipped";'
