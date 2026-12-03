using UnityEngine;

/// <summary>
/// Vòng rune dưới chân cổng sang vùng đất mới.
/// Khi chưa có mảnh chìa khóa của vùng: vòng đỏ sẫm quay chậm (cổng bị phong ấn).
/// Khi đã có mảnh: cổng "thức tỉnh" — vòng vàng quay nhanh, toả sáng, xoáy hạt năng lượng.
/// </summary>
public class PortalAwakening : MonoBehaviour
{
    private static readonly Color LockedColor = new Color(0.85f, 0.18f, 0.2f, 0.45f);
    private static readonly Color AwakeColor = new Color(1f, 0.82f, 0.32f, 0.95f);

    private SpriteRenderer outerRing;
    private SpriteRenderer innerRing;
    private SpriteRenderer glow;
    private ParticleSystem swirl;
    private int requiredFragment;
    private bool awake;
    private float awakenBlend;

    public static void AttachTo(SceneTransition exit)
    {
        if (exit == null || exit.GetComponentInChildren<PortalAwakening>(true) != null) return;
        GameObject go = new GameObject("PortalAwakening");
        go.transform.SetParent(exit.transform, false);
        go.transform.localPosition = Vector3.zero;
        // Giữ kích thước thế giới cố định dù cổng cha có scale khác nhau.
        Vector3 parentScale = exit.transform.lossyScale;
        go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, Mathf.Abs(parentScale.x)), 1f / Mathf.Max(0.01f, Mathf.Abs(parentScale.y)), 1f);
        go.AddComponent<PortalAwakening>().Build();
    }

    private void Build()
    {
        this.requiredFragment = LostTreasureManager.GetCurrentSceneFragmentIndex();

        this.glow = this.CreateLayer("Glow", AtmosphereSprites.SoftCircle, 4.2f, -5);
        this.outerRing = this.CreateLayer("OuterRing", AtmosphereSprites.RuneRing, 1.45f, -4);
        this.innerRing = this.CreateLayer("InnerRing", AtmosphereSprites.RuneRing, 0.85f, -4);

        this.swirl = gameObject.AddComponent<ParticleSystem>();
        this.swirl.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = this.swirl.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
        main.startColor = new Color(1f, 0.85f, 0.4f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 80;
        ParticleSystem.EmissionModule emission = this.swirl.emission;
        emission.rateOverTime = 0f;
        ParticleSystem.ShapeModule shape = this.swirl.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.3f;
        shape.radiusThickness = 0.1f;
        ParticleSystem.VelocityOverLifetimeModule velocity = this.swirl.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.orbitalZ = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
        velocity.radial = new ParticleSystem.MinMaxCurve(-0.9f, -0.5f);
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        ParticleSystem.ColorOverLifetimeModule color = this.swirl.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;
        ParticleSystemRenderer renderer = GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = 18;
        AtmosphereProfile profile = AtmosphereProfile.Load();
        Material material = profile != null && profile.spriteMaterial != null
            ? new Material(profile.spriteMaterial)
            : new Material(Shader.Find("Sprites/Default"));
        material.mainTexture = AtmosphereSprites.SoftCircleTexture;
        renderer.material = material;
        this.swirl.Play();

        this.awake = this.IsUnlocked();
        this.awakenBlend = this.awake ? 1f : 0f;
    }

    private SpriteRenderer CreateLayer(string layerName, Sprite sprite, float scale, int order)
    {
        // Khung cha bị ép dẹt (phối cảnh mặt đất), sprite con quay đều bên trong.
        GameObject holder = new GameObject(layerName);
        holder.transform.SetParent(transform, false);
        holder.transform.localScale = new Vector3(scale, scale * 0.6f, 1f);
        GameObject go = new GameObject("Sprite");
        go.transform.SetParent(holder.transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    private bool IsUnlocked()
    {
        return this.requiredFragment < 0 || LostTreasureManager.Instance.HasFragment(this.requiredFragment);
    }

    private void Update()
    {
        if (!this.awake && this.IsUnlocked())
        {
            this.awake = true;
            CombatFeedbackVfx.SpawnPickupBurst(transform.position, AwakeColor);
            CameraJuice.Shake(0.1f, 0.5f);
        }

        this.awakenBlend = Mathf.MoveTowards(this.awakenBlend, this.awake ? 1f : 0f, Time.deltaTime * 0.8f);
        Color ringColor = Color.Lerp(LockedColor, AwakeColor, this.awakenBlend);
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (this.awake ? 4f : 1.5f));
        float spin = Mathf.Lerp(20f, 110f, this.awakenBlend);

        // Hai vòng quay ngược chiều nhau.
        this.outerRing.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * spin);
        this.innerRing.transform.localRotation = Quaternion.Euler(0f, 0f, -Time.time * spin * 1.4f);
        this.outerRing.color = ringColor;
        Color inner = ringColor;
        inner.a *= 0.75f + 0.25f * pulse;
        this.innerRing.color = inner;
        Color glowColor = ringColor;
        glowColor.a = Mathf.Lerp(0.12f, 0.4f, this.awakenBlend) * (0.7f + 0.3f * pulse);
        this.glow.color = glowColor;

        ParticleSystem.EmissionModule emission = this.swirl.emission;
        emission.rateOverTime = Mathf.Lerp(0f, 26f, this.awakenBlend);
    }
}
