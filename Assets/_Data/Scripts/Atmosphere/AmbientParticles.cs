using UnityEngine;

/// <summary>
/// Hạt hiệu ứng môi trường bám theo camera: đom đóm, lá rơi, sương mù, bụi hang, tàn lửa, linh hồn đền cổ, ánh vàng kho báu.
/// Hạt được mô phỏng trong không gian thế giới nên khi người chơi di chuyển chúng vẫn "đứng" trong map.
/// </summary>
public class AmbientParticles : MonoBehaviour
{
    private enum Kind { Fireflies, Leaves, Fog, Dust, Embers, Wisps, Sparkles }

    private Camera targetCamera;

    public static AmbientParticles Build(LandTheme theme, Camera camera, Material baseMaterial)
    {
        if (camera == null) return null;
        GameObject root = new GameObject("AmbientParticles");
        AmbientParticles ambient = root.AddComponent<AmbientParticles>();
        ambient.targetCamera = camera;
        ambient.Follow();

        switch (theme)
        {
            case LandTheme.MainMenu:
                ambient.Add(Kind.Sparkles, baseMaterial, 6f, new Color(1f, 0.85f, 0.45f, 0.8f));
                break;
            case LandTheme.ForestStart:
                ambient.Add(Kind.Leaves, baseMaterial, 3f, new Color(0.62f, 0.78f, 0.3f, 0.9f));
                ambient.Add(Kind.Fireflies, baseMaterial, 4f, new Color(1f, 0.95f, 0.55f, 0.9f));
                break;
            case LandTheme.DarkForest:
                ambient.Add(Kind.Fog, baseMaterial, 1.4f, new Color(0.7f, 0.85f, 0.8f, 0.09f));
                ambient.Add(Kind.Fireflies, baseMaterial, 9f, new Color(0.7f, 1f, 0.45f, 1f));
                ambient.Add(Kind.Leaves, baseMaterial, 2f, new Color(0.55f, 0.45f, 0.22f, 0.85f));
                break;
            case LandTheme.AncientCave:
                ambient.Add(Kind.Dust, baseMaterial, 10f, new Color(0.85f, 0.9f, 1f, 0.45f));
                ambient.Add(Kind.Fog, baseMaterial, 0.8f, new Color(0.45f, 0.5f, 0.7f, 0.07f));
                break;
            case LandTheme.GuardianBattlefield:
                ambient.Add(Kind.Embers, baseMaterial, 12f, new Color(1f, 0.55f, 0.18f, 1f));
                ambient.Add(Kind.Dust, baseMaterial, 5f, new Color(0.9f, 0.75f, 0.55f, 0.35f));
                break;
            case LandTheme.CursedTemple:
                ambient.Add(Kind.Wisps, baseMaterial, 6f, new Color(0.65f, 0.45f, 1f, 0.85f));
                ambient.Add(Kind.Dust, baseMaterial, 6f, new Color(0.8f, 0.75f, 1f, 0.35f));
                ambient.Add(Kind.Fog, baseMaterial, 0.8f, new Color(0.45f, 0.3f, 0.65f, 0.08f));
                break;
            case LandTheme.TreasureSanctum:
                ambient.Add(Kind.Sparkles, baseMaterial, 9f, new Color(1f, 0.86f, 0.4f, 1f));
                ambient.Add(Kind.Leaves, baseMaterial, 1.5f, new Color(0.95f, 0.75f, 0.85f, 0.85f));
                break;
        }

        return ambient;
    }

    private void LateUpdate()
    {
        this.Follow();
    }

    private void Follow()
    {
        if (this.targetCamera == null) this.targetCamera = Camera.main;
        if (this.targetCamera == null) return;
        Vector3 pos = this.targetCamera.transform.position;
        transform.position = new Vector3(pos.x, pos.y, 0f);
    }

    private Vector2 ViewSize()
    {
        Camera cam = this.targetCamera;
        float height = cam != null && cam.orthographic ? cam.orthographicSize * 2f : 14f;
        float aspect = cam != null ? Mathf.Max(1f, cam.aspect) : 16f / 9f;
        return new Vector2(height * aspect, height);
    }

    private void Add(Kind kind, Material baseMaterial, float rate, Color color)
    {
        GameObject go = new GameObject($"Ambient_{kind}");
        go.transform.SetParent(transform, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        Vector2 view = this.ViewSize() + new Vector2(6f, 6f);

        ParticleSystem.MainModule main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.maxParticles = 300;
        main.startColor = color;
        main.gravityModifier = 0f;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = rate;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(view.x, view.y, 0.1f);

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeInOut(0.2f, 0.75f);

        ParticleSystem.NoiseModule noise = ps.noise;
        Sprite sprite = AtmosphereSprites.SoftCircle;
        int sortingOrder = 40;

        switch (kind)
        {
            case Kind.Fireflies:
                main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
                noise.enabled = true;
                noise.strength = 0.6f;
                noise.frequency = 0.35f;
                noise.scrollSpeed = 0.25f;
                ParticleSystem.SizeOverLifetimeModule pulse = ps.sizeOverLifetime;
                pulse.enabled = true;
                pulse.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1.2f), new Keyframe(0.5f, 0.7f), new Keyframe(0.75f, 1.15f), new Keyframe(1f, 0.6f)));
                break;
            case Kind.Leaves:
                sprite = AtmosphereSprites.Leaf;
                main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
                main.startSpeed = 0f;
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                ParticleSystem.VelocityOverLifetimeModule fall = ps.velocityOverLifetime;
                fall.enabled = true;
                fall.space = ParticleSystemSimulationSpace.World;
                fall.x = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
                fall.y = new ParticleSystem.MinMaxCurve(-0.7f, -0.35f);
                fall.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                ParticleSystem.RotationOverLifetimeModule spin = ps.rotationOverLifetime;
                spin.enabled = true;
                spin.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
                noise.enabled = true;
                noise.strength = 0.35f;
                noise.frequency = 0.5f;
                break;
            case Kind.Fog:
                main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
                main.startSize = new ParticleSystem.MinMaxCurve(5f, 9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.18f);
                main.maxParticles = 40;
                col.color = FadeInOut(0.3f, 0.6f);
                sortingOrder = 35;
                break;
            case Kind.Dust:
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
                noise.enabled = true;
                noise.strength = 0.25f;
                noise.frequency = 0.3f;
                break;
            case Kind.Embers:
                main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
                main.startSpeed = 0f;
                ParticleSystem.VelocityOverLifetimeModule rise = ps.velocityOverLifetime;
                rise.enabled = true;
                rise.space = ParticleSystemSimulationSpace.World;
                rise.x = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
                rise.y = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
                rise.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                noise.enabled = true;
                noise.strength = 0.5f;
                noise.frequency = 0.8f;
                ParticleSystem.ColorOverLifetimeModule heat = ps.colorOverLifetime;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.9f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 0.5f), new GradientColorKey(new Color(0.6f, 0.1f, 0.05f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
                heat.color = g;
                main.startColor = Color.white;
                break;
            case Kind.Wisps:
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.4f);
                main.startSpeed = 0f;
                ParticleSystem.VelocityOverLifetimeModule drift = ps.velocityOverLifetime;
                drift.enabled = true;
                drift.space = ParticleSystemSimulationSpace.World;
                drift.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
                drift.y = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
                drift.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                noise.enabled = true;
                noise.strength = 0.45f;
                noise.frequency = 0.4f;
                main.startColor = new ParticleSystem.MinMaxGradient(color, new Color(0.35f, 0.9f, 1f, color.a));
                break;
            case Kind.Sparkles:
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.15f);
                ParticleSystem.SizeOverLifetimeModule twinkle = ps.sizeOverLifetime;
                twinkle.enabled = true;
                twinkle.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0f), new Keyframe(0.3f, 1.3f), new Keyframe(0.55f, 0.5f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));
                break;
        }

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = sortingOrder;
        renderer.material = CreateMaterial(baseMaterial, sprite.texture);

        ps.Play(true);
    }

    private static Gradient FadeInOut(float fadeIn, float fadeOutStart)
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, fadeOutStart), new GradientAlphaKey(0f, 1f) });
        return gradient;
    }

    private static Material CreateMaterial(Material baseMaterial, Texture texture)
    {
        Material material;
        if (baseMaterial != null)
        {
            material = new Material(baseMaterial);
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            material = new Material(shader);
        }
        material.mainTexture = texture;
        return material;
    }
}
