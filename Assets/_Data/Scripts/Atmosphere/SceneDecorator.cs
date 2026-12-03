using UnityEngine;

/// <summary>
/// Trang trí thêm cho các map còn trống: chậu lửa, thảm đền, cờ phướn, đá/gốc cây, bụi cây.
/// Mọi vật trang trí đều KHÔNG có collider nên không làm thay đổi đường đi / va chạm đã thiết kế.
/// Toạ độ được chọn theo bố cục thực tế của từng tilemap (tránh bẫy, cổng, bệ chìa khóa).
/// </summary>
public static class SceneDecorator
{
    // Nền tilemap ở layer Default order -10..-8, nhân vật ở order 0 → trang trí nằm giữa để luôn ở dưới chân nhân vật.
    private const int GroundDecorOrder = -6;
    private const int GlowOrder = -5;
    private const int PropOrder = -4;
    private const int FlameOrder = -3;

    public static void Decorate(LandTheme theme, AtmosphereProfile profile)
    {
        GameObject root = new GameObject("SceneDecorations");
        switch (theme)
        {
            case LandTheme.ForestStart: DecorateForestStart(root.transform, profile); break;
            case LandTheme.DarkForest: DecorateDarkForest(root.transform, profile); break;
            case LandTheme.AncientCave: DecorateCave(root.transform); break;
            case LandTheme.GuardianBattlefield: DecorateBattlefield(root.transform); break;
            case LandTheme.CursedTemple: DecorateTemple(root.transform); break;
            case LandTheme.TreasureSanctum: DecorateSanctum(root.transform, profile); break;
        }
    }

    private static void DecorateForestStart(Transform root, AtmosphereProfile profile)
    {
        // Dải cỏ phía trên (y 2.5..6.5) và phía dưới (y -2.5..-8.5) con đường đất; chừa khu NPC/bảng tin (x -13..-8).
        Sprite[] props = profile != null ? profile.forestProps : null;
        Vector2[] spots =
        {
            new Vector2(-17.5f, 5.8f), new Vector2(-5.5f, 5.6f), new Vector2(-1.8f, 3.2f), new Vector2(3.5f, 6f),
            new Vector2(8.2f, 4.2f), new Vector2(12.6f, 5.9f), new Vector2(-18f, -3.4f), new Vector2(-14.2f, -6.8f),
            new Vector2(-9.6f, -4.1f), new Vector2(-4.2f, -7.6f), new Vector2(0.8f, -4.4f), new Vector2(5.6f, -6.9f),
            new Vector2(9.4f, -3.6f), new Vector2(13.8f, -7.2f)
        };
        ScatterProps(root, props, spots, 11);
    }

    private static void DecorateDarkForest(Transform root, AtmosphereProfile profile)
    {
        // Bãi cỏ trống rộng giữa map (x -20..68, y -15..12) và cao nguyên phía Bắc trước hang (x 18..68, y 13..24).
        Sprite[] props = profile != null ? profile.forestProps : null;
        Vector2[] spots =
        {
            new Vector2(-13f, 9.8f), new Vector2(-12.5f, 5.5f), new Vector2(-9f, -11f), new Vector2(-6.5f, -12.5f),
            new Vector2(2.5f, -9f), new Vector2(7.5f, 5.5f), new Vector2(13.5f, -12.8f), new Vector2(22f, -7.5f),
            new Vector2(24.5f, 8f), new Vector2(31f, -12f), new Vector2(40f, -4.5f), new Vector2(44.5f, 6.5f),
            new Vector2(50f, -10f), new Vector2(55.5f, 2.5f), new Vector2(60.5f, -6f), new Vector2(64f, 10.5f),
            new Vector2(22.5f, 19.5f), new Vector2(29f, 15.5f), new Vector2(51f, 19.5f), new Vector2(58f, 15f),
            new Vector2(63.5f, 22f), new Vector2(47f, 13f)
        };
        ScatterProps(root, props, spots, 23);

        // Lửa trại nhỏ dọc lối mòn dẫn lên cổng hang — vừa đẹp vừa chỉ đường trong rừng tối.
        Vector2[] torches =
        {
            new Vector2(12.2f, 10.5f), new Vector2(16.8f, 13.5f), new Vector2(12.2f, 17f), new Vector2(16.8f, 20.5f),
            new Vector2(21f, 26.6f), new Vector2(29f, 26.6f), new Vector2(37f, 21.4f), new Vector2(47f, 24.4f)
        };
        foreach (Vector2 p in torches) CreateBrazier(root, p, new Color(1f, 0.6f, 0.25f, 1f), 0.9f);
    }

    private static void DecorateCave(Transform root)
    {
        // Đuốc treo dọc mép trên của 3 tầng hành lang và phòng chứa mảnh chìa khóa.
        float[] tierWallY = { 10.1f, 20.1f, 30.1f };
        float[] xs = { -3f, 7f, 17f, 26f };
        foreach (float y in tierWallY)
            foreach (float x in xs)
                CreateBrazier(root, new Vector2(x, y), new Color(1f, 0.62f, 0.28f, 1f), 0.8f);

        CreateBrazier(root, new Vector2(35f, 31.6f), new Color(1f, 0.82f, 0.35f, 1f), 1.1f);
        CreateBrazier(root, new Vector2(39.8f, 31.6f), new Color(1f, 0.82f, 0.35f, 1f), 1.1f);
        CreateBrazier(root, new Vector2(-6.5f, -4f), new Color(1f, 0.62f, 0.28f, 1f), 0.8f);
    }

    private static void DecorateBattlefield(Transform root)
    {
        Color warFire = new Color(1f, 0.5f, 0.2f, 1f);
        // Hành lang dẫn vào đấu trường
        for (float x = -42f; x <= -16f; x += 8.5f)
            CreateBrazier(root, new Vector2(x, -1.6f), warFire, 0.85f);
        // 4 góc đấu trường + 2 bên cổng phía Bắc
        Vector2[] arena = { new Vector2(-9.5f, 6.2f), new Vector2(22f, 6.2f), new Vector2(-9.5f, -9.6f), new Vector2(22f, -9.6f), new Vector2(3.2f, 7f), new Vector2(8.8f, 7f) };
        foreach (Vector2 p in arena) CreateBrazier(root, p, warFire, 1.15f);
    }

    private static void DecorateTemple(Transform root)
    {
        // Thảm đỏ viền vàng chạy dọc trục Nam - Bắc, từ cửa vào tới Bệ Thờ.
        Sprite carpet = AtmosphereSprites.CreateCarpet(15);
        SpriteRenderer carpetRenderer = CreateSprite(root, "TempleCarpet", carpet, new Vector2(0f, -2.9f), GroundDecorOrder);
        carpetRenderer.color = new Color(1f, 1f, 1f, 0.92f);

        // Chậu lửa tím ma mị hai bên sảnh đền (tránh 6 bẫy chông ở x ±3.6..7.4)
        Color cursedFire = new Color(0.7f, 0.45f, 1f, 1f);
        Vector2[] braziers =
        {
            new Vector2(-11.5f, -1.5f), new Vector2(11.5f, -1.5f), new Vector2(-11.5f, 3.5f), new Vector2(11.5f, 3.5f),
            new Vector2(-11.5f, 8.5f), new Vector2(11.5f, 8.5f), new Vector2(-2.6f, 9.2f), new Vector2(2.6f, 9.2f)
        };
        foreach (Vector2 p in braziers) CreateBrazier(root, p, cursedFire, 1.05f);

        // Cờ phướn trên bức tường phía Bắc
        Sprite red = AtmosphereSprites.CreateBanner(new Color(0.5f, 0.08f, 0.12f, 1f));
        Sprite violet = AtmosphereSprites.CreateBanner(new Color(0.3f, 0.12f, 0.48f, 1f));
        float[] bannerX = { -7.5f, -4.5f, 4.5f, 7.5f };
        for (int i = 0; i < bannerX.Length; i++)
            CreateSprite(root, "TempleBanner", i % 2 == 0 ? red : violet, new Vector2(bannerX[i], 14f), PropOrder);
    }

    private static void DecorateSanctum(Transform root, AtmosphereProfile profile)
    {
        // Bãi cỏ quanh Tháp Kho Báu (x -18..18, y -12..20); tháp ở x -3.5..4.3, y 14.3..19.8.
        Color royalFire = new Color(1f, 0.8f, 0.3f, 1f);
        // Hai hàng đuốc vàng tạo "đại lộ" dẫn thẳng lên cổng tháp
        for (float y = -8f; y <= 11f; y += 4.75f)
        {
            CreateBrazier(root, new Vector2(-3.2f, y), royalFire, 1f);
            CreateBrazier(root, new Vector2(3.9f, y), royalFire, 1f);
        }

        if (profile == null) return;
        Vector2[] rockSpots =
        {
            new Vector2(-16f, 17.5f), new Vector2(-10.5f, 18.5f), new Vector2(10.5f, 18.2f), new Vector2(15.5f, 16.5f),
            new Vector2(-16.5f, -10f), new Vector2(15.8f, -9.5f), new Vector2(-12f, 3f), new Vector2(12.5f, 1.5f),
            new Vector2(-7.5f, -10.8f), new Vector2(8.5f, -11f)
        };
        ScatterProps(root, profile.sanctumRocks, rockSpots, 41);

        Sprite[] bushFrames = profile.sanctumBushFrames;
        if (bushFrames == null || bushFrames.Length == 0) return;
        Vector2[] bushSpots =
        {
            new Vector2(-14f, 14f), new Vector2(13.5f, 13f), new Vector2(-16.5f, 6f), new Vector2(16.5f, 7.5f),
            new Vector2(-15f, -3.5f), new Vector2(15f, -4f), new Vector2(-9f, 9.5f), new Vector2(9.5f, 9f),
            new Vector2(-11f, -7f), new Vector2(11f, -6.5f), new Vector2(0.4f, -11.2f)
        };
        for (int i = 0; i < bushSpots.Length; i++)
        {
            SpriteRenderer bush = CreateSprite(root, "SanctumBush", bushFrames[0], bushSpots[i], PropOrder);
            SpriteFrameAnimator animator = bush.gameObject.AddComponent<SpriteFrameAnimator>();
            animator.Configure(bushFrames, 8f, i * 0.37f);
        }
    }

    private static void ScatterProps(Transform root, Sprite[] props, Vector2[] spots, int seed)
    {
        if (props == null || props.Length == 0) return;
        System.Random rng = new System.Random(seed);
        for (int i = 0; i < spots.Length; i++)
        {
            Sprite sprite = props[rng.Next(props.Length)];
            if (sprite == null) continue;
            SpriteRenderer sr = CreateSprite(root, "Prop", sprite, spots[i], PropOrder);
            sr.flipX = rng.Next(2) == 0;
        }
    }

    private static SpriteRenderer CreateSprite(Transform root, string name, Sprite sprite, Vector2 position, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    private static void CreateBrazier(Transform root, Vector2 position, Color fireColor, float scale)
    {
        SpriteRenderer stand = CreateSprite(root, "Brazier", AtmosphereSprites.Brazier, position, PropOrder);
        stand.transform.localScale = Vector3.one * scale;

        GameObject glow = new GameObject("Glow");
        glow.transform.SetParent(stand.transform, false);
        glow.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        glow.transform.localScale = Vector3.one * 2.6f;
        SpriteRenderer glowRenderer = glow.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = AtmosphereSprites.SoftCircle;
        Color glowColor = fireColor;
        glowColor.a = 0.28f;
        glowRenderer.color = glowColor;
        glowRenderer.sortingOrder = GlowOrder;

        GameObject flame = new GameObject("Flame");
        flame.transform.SetParent(stand.transform, false);
        flame.transform.localPosition = new Vector3(0f, 0.78f, 0f);
        SpriteRenderer flameRenderer = flame.AddComponent<SpriteRenderer>();
        flameRenderer.sprite = AtmosphereSprites.Flame;
        flameRenderer.color = Color.Lerp(Color.white, fireColor, 0.45f);
        flameRenderer.sortingOrder = FlameOrder;

        FlameFlicker flicker = flame.AddComponent<FlameFlicker>();
        flicker.Configure(glowRenderer, position.x * 1.37f + position.y * 0.71f);
    }
}
