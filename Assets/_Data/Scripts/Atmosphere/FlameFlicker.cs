using UnityEngine;

/// <summary>Làm ngọn lửa và quầng sáng nhấp nháy tự nhiên.</summary>
public class FlameFlicker : MonoBehaviour
{
    private SpriteRenderer glow;
    private float seed;
    private Vector3 baseScale = Vector3.one;
    private Vector3 glowBaseScale = Vector3.one;
    private float glowBaseAlpha;

    public void Configure(SpriteRenderer glowRenderer, float noiseSeed)
    {
        this.glow = glowRenderer;
        this.seed = noiseSeed;
        this.baseScale = transform.localScale;
        if (this.glow != null)
        {
            this.glowBaseScale = this.glow.transform.localScale;
            this.glowBaseAlpha = this.glow.color.a;
        }
    }

    private void Update()
    {
        float t = Time.time * 7f + this.seed;
        float n = Mathf.PerlinNoise(t, this.seed);
        float sway = Mathf.PerlinNoise(this.seed, t * 0.8f) - 0.5f;
        transform.localScale = new Vector3(this.baseScale.x * (0.85f + n * 0.3f), this.baseScale.y * (0.8f + n * 0.45f), 1f);
        transform.localRotation = Quaternion.Euler(0f, 0f, sway * 14f);

        if (this.glow == null) return;
        this.glow.transform.localScale = this.glowBaseScale * (0.9f + n * 0.2f);
        Color c = this.glow.color;
        c.a = this.glowBaseAlpha * (0.75f + n * 0.5f);
        this.glow.color = c;
    }
}
