using UnityEngine;

/// <summary>
/// Cột sáng vàng vươn lên từ mảnh chìa khóa chưa nhặt — nhìn thấy từ xa, vừa đẹp vừa dẫn đường.
/// </summary>
public class FragmentBeacon : MonoBehaviour
{
    private SpriteRenderer beam;
    private SpriteRenderer core;
    private float seed;

    public static void AttachTo(KeyFragmentPickup fragment)
    {
        if (fragment == null || fragment.GetComponentInChildren<FragmentBeacon>(true) != null) return;
        GameObject go = new GameObject("FragmentBeacon");
        go.transform.SetParent(fragment.transform, false);
        go.transform.localPosition = new Vector3(0f, -0.3f, 0f);
        go.AddComponent<FragmentBeacon>().Build();
    }

    private void Build()
    {
        this.seed = Random.value * 10f;

        GameObject beamObject = new GameObject("Beam");
        beamObject.transform.SetParent(transform, false);
        beamObject.transform.localScale = new Vector3(1.4f, 1.1f, 1f);
        this.beam = beamObject.AddComponent<SpriteRenderer>();
        this.beam.sprite = AtmosphereSprites.LightBeam;
        this.beam.color = new Color(1f, 0.85f, 0.35f, 0.4f);
        this.beam.sortingLayerName = "Effects";
        this.beam.sortingOrder = 20;

        GameObject coreObject = new GameObject("BeamCore");
        coreObject.transform.SetParent(transform, false);
        coreObject.transform.localScale = new Vector3(0.45f, 1.25f, 1f);
        this.core = coreObject.AddComponent<SpriteRenderer>();
        this.core.sprite = AtmosphereSprites.LightBeam;
        this.core.color = new Color(1f, 0.97f, 0.8f, 0.5f);
        this.core.sortingLayerName = "Effects";
        this.core.sortingOrder = 21;

        ParticleSystem ps = gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.startColor = new Color(1f, 0.88f, 0.45f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 14f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.6f;
        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        velocity.y = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;
        ParticleSystemRenderer renderer = GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = 22;
        AtmosphereProfile profile = AtmosphereProfile.Load();
        Material material = profile != null && profile.spriteMaterial != null
            ? new Material(profile.spriteMaterial)
            : new Material(Shader.Find("Sprites/Default"));
        material.mainTexture = AtmosphereSprites.SoftCircleTexture;
        renderer.material = material;
        ps.Play();
    }

    private void Update()
    {
        float t = Time.time * 2.2f + this.seed;
        float pulse = 0.5f + 0.5f * Mathf.Sin(t);
        if (this.beam != null) this.beam.color = new Color(1f, 0.85f, 0.35f, 0.28f + 0.18f * pulse);
        if (this.core != null) this.core.color = new Color(1f, 0.97f, 0.8f, 0.35f + 0.25f * pulse);
    }
}
