using UnityEngine;

/// <summary>Chạy hoạt ảnh từ một dãy sprite (dùng cho bụi cây Tiny Swords đung đưa).</summary>
public class SpriteFrameAnimator : MonoBehaviour
{
    private Sprite[] frames;
    private float fps = 8f;
    private float offset;
    private SpriteRenderer spriteRenderer;

    public void Configure(Sprite[] animationFrames, float framesPerSecond, float timeOffset)
    {
        this.frames = animationFrames;
        this.fps = framesPerSecond;
        this.offset = timeOffset;
        this.spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (this.frames == null || this.frames.Length == 0 || this.spriteRenderer == null) return;
        int index = Mathf.FloorToInt((Time.time + this.offset) * this.fps) % this.frames.Length;
        this.spriteRenderer.sprite = this.frames[index];
    }
}
