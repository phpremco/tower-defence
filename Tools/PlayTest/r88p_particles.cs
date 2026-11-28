// Round 88p: the strike view's particle systems, as they are right now (count, bounds, the first particle), for a diagnosis.
var sb = new System.Text.StringBuilder();
var buffer = new UnityEngine.ParticleSystem.Particle[64];
foreach (var system in UnityEngine.Object.FindObjectsByType<UnityEngine.ParticleSystem>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    if (!system.name.StartsWith("Strike") && system.name != "Impact") continue;
    var r = system.GetComponent<UnityEngine.ParticleSystemRenderer>();
    int n = system.GetParticles(buffer);
    var tsa = system.textureSheetAnimation;
    sb.Append(system.name).Append(" n=").Append(n).Append(" visible=").Append(r.isVisible).Append(" bounds ").Append(r.bounds.center.ToString("0.0")).Append(r.bounds.size.ToString("0.0"))
      .Append(" mat=").Append(r.sharedMaterial != null ? r.sharedMaterial.name : "null").Append(" tsa=").Append(tsa.enabled).Append(" ").Append(tsa.numTilesX).Append("x").Append(tsa.numTilesY)
      .Append(" streams=").Append(r.activeVertexStreamsCount).Append(" parent=").Append(system.transform.parent.name).Append(" pscale=").Append(system.transform.lossyScale.ToString("0.00")).Append(" cull=").Append(system.main.cullingMode);
    if (n > 0) sb.Append(" p0 pos ").Append(buffer[0].position.ToString("0.00")).Append(" size ").Append(buffer[0].GetCurrentSize(system).ToString("0.000"));
    sb.Append(" | ");
}
return sb.ToString();
