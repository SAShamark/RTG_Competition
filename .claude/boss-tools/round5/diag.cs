var sb = new System.Text.StringBuilder();
foreach (var pos in new[] { new UnityEngine.Vector3(10.7f, 0f, -17.6f), new UnityEngine.Vector3(8f, 0f, -16f), new UnityEngine.Vector3(4f, 0f, -16f), new UnityEngine.Vector3(0f, 0f, -16f), new UnityEngine.Vector3(-5f, 0f, -16f) })
{
    sb.Append("\n@" + pos + ": ");
    var rings = new float[,] { { 2.3f, 1.7f, 0.6f, 1.5f }, { 4.2f, 2.7f, 0.7f, 0.5f } };
    for (int r = 0; r < 2; r++)
        for (int i = 0; i < 12; i++)
        {
            var dir = UnityEngine.Quaternion.Euler(0f, 30f * i, 0f) * UnityEngine.Vector3.forward;
            foreach (var h in UnityEngine.Physics.SphereCastAll(pos + UnityEngine.Vector3.up * rings[r, 0], rings[r, 2], dir, rings[r, 1] - rings[r, 2] + 0.25f, -6657, UnityEngine.QueryTriggerInteraction.Ignore))
            {
                var bs = h.collider.bounds.size;
                if (h.rigidbody != null && !h.rigidbody.isKinematic) continue;
                if (UnityEngine.Mathf.Max(bs.x, bs.z) < rings[r, 3]) continue;
                string n = h.collider.name + "/" + (h.collider.transform.parent ? h.collider.transform.parent.name : "") + " L" + h.collider.gameObject.layer + " d=" + h.distance.ToString("F1") + " ring" + r + " a" + (30 * i) + " s=" + bs.ToString("F1");
                if (!sb.ToString().Contains(h.collider.name + "/" + (h.collider.transform.parent ? h.collider.transform.parent.name : "") + " L" + h.collider.gameObject.layer + " d=" + h.distance.ToString("F1") + " ring" + r)) sb.Append(n + " | ");
            }
        }
}
return sb.ToString();
