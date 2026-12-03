using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tạo / cập nhật Resources/Atmosphere/AtmosphereProfile.asset từ các tài nguyên sẵn có trong project.
/// Menu: Lost Treasure/Build Atmosphere Profile. Batchmode: -executeMethod AtmosphereProfileBuilder.BuildFromCommandLine
/// </summary>
public static class AtmosphereProfileBuilder
{
    private const string AssetPath = "Assets/_Data/Resources/Atmosphere/AtmosphereProfile.asset";
    private const string MusicRoot = "Assets/xDeviruchi/8-bit Fantasy & Adventure Music/Separated Files/";
    private const string UnlitSpriteMaterialGuid = "9dfc825aed78fcd4ba02077103263b40";

    [MenuItem("Lost Treasure/Build Atmosphere Profile")]
    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
        AtmosphereProfile profile = AssetDatabase.LoadAssetAtPath<AtmosphereProfile>(AssetPath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<AtmosphereProfile>();
            AssetDatabase.CreateAsset(profile, AssetPath);
        }

        profile.lands = new[]
        {
            Land(LandTheme.MainMenu, Loop("Title Theme"), 0.45f),
            Land(LandTheme.ForestStart, Loop("And The Journey Begins"), 0.42f),
            Land(LandTheme.DarkForest, Loop("Exploring The Unknown"), 0.4f),
            Land(LandTheme.AncientCave, Clip("Assets/Audio/Music/Skywalk 8 Bit.wav"), 0.38f),
            Land(LandTheme.GuardianBattlefield, Loop("Prepare for Battle!"), 0.42f),
            Land(LandTheme.CursedTemple, Loop("The Icy Cave"), 0.4f),
            Land(LandTheme.TreasureSanctum, Loop("Prepare for Battle!"), 0.42f)
        };
        profile.defaultCombatMusic = Loop("Decisive Battle");
        profile.victoryStinger = Clip("Assets/_Data/Audios/Victory.mp3");
        profile.victoryMusic = Loop("Take some rest and eat some food!");
        profile.sfxLibrary = new[]
        {
            Sfx(SelectSound.Victory, "Assets/_Data/Audios/Victory.mp3"),
            Sfx(SelectSound.ClickBtn, "Assets/_Data/Audios/SFX_UI_Click_Designed_Liquid_Generic_1.wav"),
            Sfx(SelectSound.Pickup, "Assets/_Data/Audios/Pickup.mp3"),
            Sfx(SelectSound.ResonanceSkill, "Assets/_Data/Audios/c311.mp3")
        };

        profile.spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(UnlitSpriteMaterialGuid));
        profile.forestProps = Slices("Assets/_Data/Sprites/Map/Sprite/RocksnStumps.png");
        profile.sanctumRocks = new[]
        {
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Data/Tiny Swords/Terrain/Decorations/Rocks/Rock1.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Data/Tiny Swords/Terrain/Decorations/Rocks/Rock2.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Data/Tiny Swords/Terrain/Decorations/Rocks/Rock3.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Data/Tiny Swords/Terrain/Decorations/Rocks/Rock4.png")
        }.Where(s => s != null).ToArray();
        profile.sanctumBushFrames = Slices("Assets/_Data/Tiny Swords/Terrain/Decorations/Bushes/Bush 1.png");

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Atmosphere] Profile saved: {AssetPath} (lands={profile.lands.Length}, forestProps={profile.forestProps.Length}, bushFrames={profile.sanctumBushFrames.Length}, material={(profile.spriteMaterial != null ? profile.spriteMaterial.name : "null")})");
        foreach (LandMusicEntry land in profile.lands)
            Debug.Log($"[Atmosphere] {land.theme}: {(land.exploreMusic != null ? land.exploreMusic.name : "MISSING")}");
    }

    public static void BuildFromCommandLine()
    {
        Build();
        EditorApplication.Exit(0);
    }

    private static LandMusicEntry Land(LandTheme theme, AudioClip music, float volume)
    {
        return new LandMusicEntry { theme = theme, exploreMusic = music, exploreVolume = volume };
    }

    private static AudioClip Loop(string track)
    {
        return Clip($"{MusicRoot}{track}/xDeviruchi - {track} (Loop).wav");
    }

    private static AudioClip Clip(string path)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning($"[Atmosphere] Missing audio clip: {path}");
        return clip;
    }

    private static Sound Sfx(SelectSound name, string path)
    {
        return new Sound { soundName = name, clip = Clip(path) };
    }

    private static Sprite[] Slices(string texturePath)
    {
        List<Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().ToList();
        // Sắp xếp theo số thứ tự cuối tên ("Bush 1_0", "Bush 1_1", ...) để hoạt ảnh chạy đúng thứ tự.
        sprites.Sort((a, b) => SliceIndex(a.name).CompareTo(SliceIndex(b.name)));
        return sprites.ToArray();
    }

    private static int SliceIndex(string spriteName)
    {
        int underscore = spriteName.LastIndexOf('_');
        return underscore >= 0 && int.TryParse(spriteName.Substring(underscore + 1), out int index) ? index : 0;
    }
}
