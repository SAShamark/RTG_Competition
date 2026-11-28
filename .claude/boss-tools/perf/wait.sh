S="$(dirname "$0")"; source $S/lib.sh; out=$1
sleep ${2:-80}
for i in 1 2 3 4 5 6 7 8; do r=$(ev "$G var r = System.AppDomain.CurrentDomain.GetData(\"benchResult\") as string; if (r == null) return \"RUNNING t=\" + UnityEngine.Time.time; System.IO.File.WriteAllText(@\"$S/$out\", r + \"\nERRORS: \" + System.AppDomain.CurrentDomain.GetData(\"gameErrors\")); return \"saved\";"); echo "$r" | grep -q saved && break; echo "$r" | head -1; sleep 10; done
