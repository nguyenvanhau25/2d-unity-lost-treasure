using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Vùng đất (chủ đề không khí) của từng scene trong hành trình truy tìm kho báu.</summary>
public enum LandTheme
{
    None,
    MainMenu,
    ForestStart,
    DarkForest,
    AncientCave,
    GuardianBattlefield,
    CursedTemple,
    TreasureSanctum
}

public static class LandThemeResolver
{
    public static LandTheme Resolve(string sceneName)
    {
        if (sceneName == "MainMenu" || sceneName == "BeginScreen") return LandTheme.MainMenu;
        if (LostTreasureSceneHelper.IsForestStart(sceneName)) return LandTheme.ForestStart;
        if (LostTreasureSceneHelper.IsDarkForest(sceneName)) return LandTheme.DarkForest;
        if (LostTreasureSceneHelper.IsAncientCave(sceneName)) return LandTheme.AncientCave;
        if (LostTreasureSceneHelper.IsGuardianBattlefield(sceneName)) return LandTheme.GuardianBattlefield;
        if (LostTreasureSceneHelper.IsCursedTemple(sceneName)) return LandTheme.CursedTemple;
        if (LostTreasureSceneHelper.IsTreasureSanctum(sceneName)) return LandTheme.TreasureSanctum;
        return LandTheme.None;
    }

    public static LandTheme Current => Resolve(SceneManager.GetActiveScene().name);

    /// <summary>Cổng dẫn tới vùng đất tiếp theo trong cốt truyện (không phải cổng quay lui hay về menu).</summary>
    public static bool IsForwardExit(SceneTransition exit)
    {
        if (exit == null) return false;
        LandTheme destination = Resolve(exit.DestinationSceneName);
        return destination > LandTheme.MainMenu && destination > Current;
    }
}

[Serializable]
public class LandMusicEntry
{
    public LandTheme theme;
    public AudioClip exploreMusic;
    [Range(0f, 1f)] public float exploreVolume = 0.45f;
    [Tooltip("Để trống để dùng nhạc chiến đấu mặc định")]
    public AudioClip combatMusic;
}

/// <summary>
/// Dữ liệu âm thanh + hình ảnh môi trường cho toàn bộ game.
/// Tạo/cập nhật bằng menu "Lost Treasure/Build Atmosphere Profile" và nằm trong Resources/Atmosphere.
/// </summary>
[CreateAssetMenu(fileName = "AtmosphereProfile", menuName = "Lost Treasure/Atmosphere Profile")]
public class AtmosphereProfile : ScriptableObject
{
    public const string ResourcePath = "Atmosphere/AtmosphereProfile";

    [Header("Music")]
    public LandMusicEntry[] lands = new LandMusicEntry[0];
    public AudioClip defaultCombatMusic;
    [Range(0f, 1f)] public float combatVolume = 0.5f;
    public AudioClip victoryStinger;
    public AudioClip victoryMusic;
    [Range(0f, 1f)] public float ambienceVolume = 0.35f;
    [Tooltip("Hiệu ứng âm thanh dự phòng khi AudioManager của scene thiếu clip")]
    public Sound[] sfxLibrary = new Sound[0];

    [Header("Rendering")]
    [Tooltip("Material sprite unlit của URP 2D dùng cho particle & đồ trang trí")]
    public Material spriteMaterial;

    [Header("Decoration Sprites")]
    public Sprite[] forestProps = new Sprite[0];
    public Sprite[] sanctumRocks = new Sprite[0];
    public Sprite[] sanctumBushFrames = new Sprite[0];

    private static AtmosphereProfile cached;

    public static AtmosphereProfile Load()
    {
        if (cached == null) cached = Resources.Load<AtmosphereProfile>(ResourcePath);
        return cached;
    }

    public LandMusicEntry GetLand(LandTheme theme)
    {
        if (this.lands == null) return null;
        return Array.Find(this.lands, entry => entry != null && entry.theme == theme);
    }
}
