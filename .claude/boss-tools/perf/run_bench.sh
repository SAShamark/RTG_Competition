S="$(dirname "$0")"; source $S/lib.sh; out=$1
r=$(ev 'return "playing=" + UnityEditor.EditorApplication.isPlaying + " marker=" + System.AppDomain.CurrentDomain.GetData("claude");')
if echo "$r" | grep -q "playing=True"; then
  echo "$r" | grep -q "marker=1" || { echo "FOREIGN PLAY SESSION: $r"; exit 1; }
  stop; for i in 1 2 3 4 5 6 7 8 9 10; do sleep 3; ev 'return "p=" + UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode;' | grep -q "p=False" && break; done
fi
bash $S/enter.sh || exit 1
evf bench.cs 4
bash $S/wait.sh $out 82
python - "$S/$out" <<'PY'
import sys,re
t=open(sys.argv[1],encoding='utf-8',errors='replace').read()
keep=("PlayerLoop","BehaviourUpdate","LateBehaviourUpdate","Instantiate","Destroy","Physics.Raycast","Physics.RaycastNonAlloc","Physics.SphereCastNonAlloc","Physics.OverlapSphereNonAlloc","Physics.Simulate","ParticleSystem.Update","GC Allocated","SetPass","Triangles","ParticleSystem.Draw","ParticleSystem.EndUpdateAll","Gfx.Wait")
for line in t.splitlines():
    s=line.strip()
    if s.startswith("##") or s.startswith("census") or s.startswith("shots") or s.startswith("ERRORS") or "xception" in s or any(s.startswith(k+":") for k in keep):
        print(line[:230])
PY
