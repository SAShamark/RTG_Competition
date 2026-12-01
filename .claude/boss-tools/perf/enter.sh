S="$(dirname "$0")"; source $S/lib.sh
r=$(ev 'return "playing=" + UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode + " compiling=" + UnityEditor.EditorApplication.isCompiling;'); echo "$r"
echo "$r" | grep -q "playing=False compiling=False" || { echo "EDITOR BUSY"; exit 1; }
ev 'UnityEngine.Application.runInBackground = true; UnityEditor.EditorApplication.isPlaying = true; return "play";'
sleep 12
ok=0; for i in 1 2 3 4 5 6 7 8; do r=$(ev 'return "state playing=" + UnityEngine.Application.isPlaying + " frames=" + UnityEngine.Time.frameCount + " marker=" + System.AppDomain.CurrentDomain.GetData("claude") + " btn=" + (UnityEngine.GameObject.Find("Button_BossLevel") != null);'); if echo "$r" | grep -q "playing=True.*btn=True"; then ok=1; break; fi; sleep 6; done
[ $ok = 1 ] || { echo "NOT READY"; exit 1; }
bash $S/enter2.sh
