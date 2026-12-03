using System.Collections;
using UnityEngine;

/// <summary>
/// Lightweight procedural VFX helper for combat hits, weapon switches, and pickups.
/// Requires no prefab references and cleans itself up automatically.
/// </summary>
public static class CombatFeedbackVfx
{
    private static Sprite softCircleSprite;
    private static Sprite ringSprite;

    public static void SpawnHitSpark(Vector3 position, Color color, float scale = 0.7f)
    {
        SpawnBurst(position, color, scale, 0.24f, 4, false);
    }

    public static void SpawnSlashImpact(Vector3 position)
    {
        SpawnBurst(position + new Vector3(0f, 0.35f, 0f), new Color(1f, 0.85f, 0.32f, 0.95f), 1.05f, 0.28f, 6, true);
        // Hit-stop + rung nhẹ để mỗi nhát chém có "lực".
        CameraJuice.HitStop(0.045f);
        CameraJuice.Shake(0.07f, 0.12f);
    }

    public static void SpawnArrowImpact(Vector3 position)
    {
        SpawnBurst(position + new Vector3(0f, 0.3f, 0f), new Color(0.45f, 0.94f, 1f, 0.95f), 0.85f, 0.25f, 5, true);
        CameraJuice.Shake(0.04f, 0.1f);
    }

    public static void SpawnWeaponSwitchFlash(Vector3 position, bool isBow)
    {
        Color color = isBow ? new Color(0.4f, 0.92f, 1f, 0.9f) : new Color(1f, 0.78f, 0.28f, 0.9f);
        SpawnBurst(position + new Vector3(0f, 0.25f, 0f), color, 0.85f, 0.28f, 5, false);
    }

    public static void SpawnPickupBurst(Vector3 position, Color color)
    {
        SpawnBurst(position, color, 1.1f, 0.38f, 6, true);
    }

    private static void SpawnBurst(Vector3 position, Color color, float scale, float duration, int particleCount, bool includeShockwaveRing)
    {
        EnsureSprites();
        GameObject root = new GameObject("CombatFeedbackVfx");
        root.transform.position = position;
        VfxRunner runner = root.AddComponent<VfxRunner>();
        runner.Play(softCircleSprite, includeShockwaveRing ? ringSprite : null, color, scale, duration, particleCount);
    }

    private static void EnsureSprites()
    {
        if (softCircleSprite == null)
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxDist = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / maxDist;
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha *= alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            softCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        if (ringSprite == null)
        {
            const int size = 48;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxDist = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / maxDist;
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(dist - 0.78f) / 0.18f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, ring));
                }
            }
            tex.Apply();
            ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }
    }

    private sealed class VfxRunner : MonoBehaviour
    {
        public void Play(Sprite circle, Sprite ring, Color color, float scale, float duration, int particleCount)
        {
            StartCoroutine(AnimateBurst(circle, ring, color, scale, duration, particleCount));
        }

        private IEnumerator AnimateBurst(Sprite circle, Sprite ring, Color color, float scale, float duration, int particleCount)
        {
            SpriteRenderer[] renderers = new SpriteRenderer[particleCount + 1];
            Vector3[] dirs = new Vector3[particleCount + 1];

            renderers[0] = CreateParticle(circle, color, scale * 0.85f, 35);
            dirs[0] = Vector3.zero;

            SpriteRenderer ringRenderer = ring != null ? CreateParticle(ring, color, scale * 0.5f, 34) : null;

            for (int i = 1; i <= particleCount; i++)
            {
                float angle = (360f / particleCount) * (i - 1) * Mathf.Deg2Rad + Random.Range(-0.25f, 0.25f);
                dirs[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Random.Range(1.3f, 2.4f);
                renderers[i] = CreateParticle(circle, color, scale * 0.38f, 36);
            }

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float progress = t / duration;
                float alpha = (1f - progress) * color.a;

                if (renderers[0] != null)
                {
                    renderers[0].color = new Color(color.r, color.g, color.b, alpha * 0.85f);
                    renderers[0].transform.localScale = Vector3.one * (scale * (0.65f + progress * 1.15f));
                }

                if (ringRenderer != null)
                {
                    ringRenderer.color = new Color(color.r, color.g, color.b, alpha * 0.85f);
                    ringRenderer.transform.localScale = Vector3.one * (scale * (0.45f + progress * 1.45f));
                }

                for (int i = 1; i <= particleCount; i++)
                {
                    if (renderers[i] == null) continue;
                    renderers[i].transform.localPosition = dirs[i] * (progress * scale);
                    renderers[i].transform.localScale = Vector3.one * (scale * 0.38f * (1f - progress * 0.6f));
                    renderers[i].color = new Color(color.r, color.g, color.b, alpha);
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        private SpriteRenderer CreateParticle(Sprite sprite, Color color, float initialScale, int sortingOrder)
        {
            GameObject obj = new GameObject("P");
            obj.transform.SetParent(transform, false);
            obj.transform.localScale = Vector3.one * initialScale;
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = "Effects";
            sr.sortingOrder = sortingOrder;
            return sr;
        }
    }
}
