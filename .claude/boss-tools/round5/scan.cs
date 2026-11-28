var b = UnityEngine.Object.FindAnyObjectByType<Gameplay.Entities.Characters.Boss.BossMechControl>();
var p = b.GetComponent<Gameplay.Entities.Characters.Boss.BossPilotControl>();
var sb = new System.Text.StringBuilder();
sb.Append("pilot=" + p.IsActive + " busy=" + b.IsCockpitBusy + " pos=" + b.transform.position.ToString("F1") + " yaw=" + b.transform.eulerAngles.y.ToString("F0") + " cam=" + UnityEngine.Camera.main.transform.position.ToString("F1") + "\n");
UnityEngine.Vector3 pivot = b.transform.position + UnityEngine.Vector3.up * 5.6f;
for (int yaw = 0; yaw < 360; yaw += 20)
{
    sb.Append("yaw " + yaw + ":");
    foreach (float pitch in new[] { -6f, 4f, 14f })
    {
        var dir = UnityEngine.Quaternion.Euler(pitch, yaw, 0f) * UnityEngine.Vector3.forward;
        if (UnityEngine.Physics.Raycast(pivot, dir, out UnityEngine.RaycastHit hit, 90f, -6917, UnityEngine.QueryTriggerInteraction.Ignore)) sb.Append(" [" + pitch + ": " + hit.collider.name + " d=" + hit.distance.ToString("F0") + " ny=" + hit.normal.y.ToString("F1") + "]");
        else sb.Append(" [" + pitch + ": -]");
    }
    sb.Append("\n");
}
System.IO.File.WriteAllText((string)System.AppDomain.CurrentDomain.GetData("shotDir") + "/scan.txt", sb.ToString());
return "scan done";
