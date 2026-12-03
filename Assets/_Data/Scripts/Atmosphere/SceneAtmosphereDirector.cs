using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Đạo diễn không khí của game "Lost Treasure":
/// - Nhạc nền riêng cho từng vùng đất, chuyển mượt (crossfade) giữa nhạc khám phá / chiến đấu / chiến thắng.
/// - Âm thanh môi trường tổng hợp bằng code (gió, chim, dế, nước nhỏ giọt, tiếng vọng đền cổ...).
/// - Hậu kỳ URP (Bloom, Vignette, Color Adjustments) và màu nền camera theo từng vùng.
/// - Hạt hiệu ứng môi trường, trang trí map và la bàn chỉ mục tiêu.
/// Tự khởi tạo, tồn tại xuyên suốt các scene (giống LostTreasureManager).
/// </summary>
public class SceneAtmosphereDirector : MonoBehaviour
{
    private enum MusicMood { None, Explore, Combat, Victory }

    private const float CrossfadeSeconds = 1.6f;
    private const float CombatDetectRange = 13f;
    private const float CombatReleaseDelay = 3.5f;

    private static SceneAtmosphereDirector instance;
    public static SceneAtmosphereDirector Instance => instance;

    private AtmosphereProfile profile;
    private AudioSource musicA;
    private AudioSource musicB;
    private AudioSource ambience;
    private AudioSource stinger;
    private bool aIsActive = true;
    private Coroutine fadeRoutine;
    private Coroutine ambienceFadeRoutine;
    private LandTheme theme = LandTheme.None;
    private MusicMood mood = MusicMood.None;
    private float lastCombatSeenTime = -100f;
    private float nextCombatCheck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        if (instance != null) return;
        GameObject go = new GameObject("SceneAtmosphereDirector");
        DontDestroyOnLoad(go);
        go.AddComponent<SceneAtmosphereDirector>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        this.profile = AtmosphereProfile.Load();
        this.musicA = this.CreateSource("MusicA", true);
        this.musicB = this.CreateSource("MusicB", true);
        this.ambience = this.CreateSource("Ambience", true);
        this.stinger = this.CreateSource("Stinger", false);
        SceneManager.sceneLoaded += this.OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= this.OnSceneLoaded;
        if (LostTreasureManager.Instance != null) LostTreasureManager.Instance.OnChestUnlockedEvent -= this.PlayVictoryTheme;
        instance = null;
    }

    private AudioSource CreateSource(string sourceName, bool loop)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(transform, false);
        AudioSource source = child.AddComponent<AudioSource>();
        source.loop = loop;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        this.theme = LandThemeResolver.Resolve(scene.name);
        CameraJuice.ResetAll();
        this.mood = MusicMood.None;
        this.lastCombatSeenTime = -100f;

        LostTreasureManager manager = LostTreasureManager.Instance;
        manager.OnChestUnlockedEvent -= this.PlayVictoryTheme;
        manager.OnChestUnlockedEvent += this.PlayVictoryTheme;

        this.PlayExplorationTheme();
        this.StartAmbience();
        StartCoroutine(this.BuildSceneVisuals());
    }

    private IEnumerator BuildSceneVisuals()
    {
        // Chờ 1 frame để camera, player và các đối tượng sinh bằng code (bẫy, mảnh chìa khóa...) khởi tạo xong.
        yield return null;
        if (this.theme == LandTheme.None) yield break;

        Camera cam = Camera.main;
        if (cam == null) cam = FindAnyObjectByType<Camera>();
        AtmosphereLook look = AtmosphereLook.For(this.theme);

        if (cam != null)
        {
            // Chỉ thay nền khi scene đang dùng màu xanh mặc định của Unity (lộ ra ở mép map).
            if (IsUnityDefaultBackground(cam.backgroundColor))
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = look.background;
            }
            UniversalAdditionalCameraData cameraData = cam.GetUniversalAdditionalCameraData();
            if (cameraData != null) cameraData.renderPostProcessing = true;
        }

        CreatePostProcessVolume(look);
        AmbientParticles.Build(this.theme, cam, this.profile != null ? this.profile.spriteMaterial : null);

        if (this.theme == LandTheme.MainMenu) yield break;
        SceneDecorator.Decorate(this.theme, this.profile);
        ObjectiveCompass.Create();
        CinematicOverlay.Create();
        StoryMoments.Create(this.theme);
    }

    private static bool IsUnityDefaultBackground(Color color)
    {
        Color unityDefault = new Color(0.192f, 0.302f, 0.475f);
        return Mathf.Abs(color.r - unityDefault.r) < 0.03f && Mathf.Abs(color.g - unityDefault.g) < 0.03f && Mathf.Abs(color.b - unityDefault.b) < 0.03f;
    }

    public static void CreatePostProcessVolume(AtmosphereLook look)
    {
        GameObject volumeObject = new GameObject("AtmospherePostProcess");
        Volume volume = volumeObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        VolumeProfile volumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = volumeProfile;

        Bloom bloom = volumeProfile.Add<Bloom>(true);
        bloom.threshold.Override(look.bloomThreshold);
        bloom.intensity.Override(look.bloomIntensity);
        bloom.scatter.Override(0.65f);
        bloom.tint.Override(look.bloomTint);

        Vignette vignette = volumeProfile.Add<Vignette>(true);
        vignette.intensity.Override(look.vignette);
        vignette.smoothness.Override(0.45f);
        vignette.color.Override(look.vignetteColor);

        ColorAdjustments color = volumeProfile.Add<ColorAdjustments>(true);
        color.postExposure.Override(look.exposure);
        color.contrast.Override(look.contrast);
        color.saturation.Override(look.saturation);
        color.colorFilter.Override(look.colorFilter);

        if (look.filmGrain > 0f)
        {
            FilmGrain grain = volumeProfile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(look.filmGrain);
        }
    }

    private void Update()
    {
        if (this.theme == LandTheme.None || this.theme == LandTheme.MainMenu || this.mood == MusicMood.Victory) return;
        if (Time.unscaledTime < this.nextCombatCheck) return;
        this.nextCombatCheck = Time.unscaledTime + 0.5f;

        if (this.IsBossFightNearby()) this.lastCombatSeenTime = Time.unscaledTime;
        bool inCombat = Time.unscaledTime - this.lastCombatSeenTime < CombatReleaseDelay;
        if (inCombat) this.PlayCombatTheme();
        else this.PlayExplorationTheme();
    }

    private bool IsBossFightNearby()
    {
        PlayerCtrl player = PlayerCtrl.Instance;
        if (player == null) return false;
        Vector3 p = player.transform.position;

        foreach (BossLevel1 boss in FindObjectsByType<BossLevel1>(FindObjectsSortMode.None))
            if (IsThreat(boss, p, boss.IsDead)) return true;
        foreach (BossBringer boss in FindObjectsByType<BossBringer>(FindObjectsSortMode.None))
            if (IsThreat(boss, p, boss.IsDead)) return true;
        foreach (CursedTempleGuardian boss in FindObjectsByType<CursedTempleGuardian>(FindObjectsSortMode.None))
            if (IsThreat(boss, p, boss.IsDead)) return true;
        foreach (BossCtrl boss in FindObjectsByType<BossCtrl>(FindObjectsSortMode.None))
            if (IsThreat(boss, p, boss.BossDamReceive != null && boss.BossDamReceive.IsDead)) return true;
        return false;
    }

    private static bool IsThreat(Component boss, Vector3 playerPos, bool isDead)
    {
        if (boss == null || isDead || !boss.gameObject.activeInHierarchy) return false;
        return Vector2.Distance(boss.transform.position, playerPos) <= CombatDetectRange;
    }

    public void PlayExplorationTheme()
    {
        if (this.mood == MusicMood.Explore || this.mood == MusicMood.Victory) return;
        LandMusicEntry land = this.profile != null ? this.profile.GetLand(this.theme) : null;
        this.mood = MusicMood.Explore;
        this.CrossfadeTo(land != null ? land.exploreMusic : null, land != null ? land.exploreVolume : 0.4f);
        this.SetAmbienceLevel(1f);
    }

    public void PlayCombatTheme()
    {
        if (this.mood == MusicMood.Combat || this.mood == MusicMood.Victory || this.profile == null) return;
        LandMusicEntry land = this.profile.GetLand(this.theme);
        AudioClip clip = land != null && land.combatMusic != null ? land.combatMusic : this.profile.defaultCombatMusic;
        if (clip == null) return;
        this.mood = MusicMood.Combat;
        this.CrossfadeTo(clip, this.profile.combatVolume);
        this.SetAmbienceLevel(0.35f);
    }

    public void PlayVictoryTheme()
    {
        if (this.mood == MusicMood.Victory || this.profile == null) return;
        this.mood = MusicMood.Victory;
        if (this.profile.victoryStinger != null) this.stinger.PlayOneShot(this.profile.victoryStinger, 0.8f);
        this.CrossfadeTo(this.profile.victoryMusic, 0.45f);
        this.SetAmbienceLevel(0.6f);
    }

    private void CrossfadeTo(AudioClip clip, float volume)
    {
        AudioSource current = this.aIsActive ? this.musicA : this.musicB;
        if (clip != null && current.clip == clip && current.isPlaying)
        {
            if (this.fadeRoutine != null) StopCoroutine(this.fadeRoutine);
            this.fadeRoutine = StartCoroutine(this.FadeSource(current, volume, CrossfadeSeconds * 0.5f, false));
            return;
        }

        AudioSource next = this.aIsActive ? this.musicB : this.musicA;
        this.aIsActive = !this.aIsActive;
        if (this.fadeRoutine != null) StopCoroutine(this.fadeRoutine);
        this.fadeRoutine = StartCoroutine(this.Crossfade(current, next, clip, volume));
    }

    private IEnumerator Crossfade(AudioSource from, AudioSource to, AudioClip clip, float volume)
    {
        to.Stop();
        to.clip = clip;
        to.volume = 0f;
        if (clip != null) to.Play();

        float fromStart = from.volume;
        for (float t = 0f; t < CrossfadeSeconds; t += Time.unscaledDeltaTime)
        {
            float k = t / CrossfadeSeconds;
            from.volume = Mathf.Lerp(fromStart, 0f, k);
            to.volume = Mathf.Lerp(0f, volume, k);
            yield return null;
        }
        from.volume = 0f;
        from.Stop();
        to.volume = volume;
    }

    private IEnumerator FadeSource(AudioSource source, float target, float seconds, bool stopAtEnd)
    {
        float start = source.volume;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.Lerp(start, target, t / seconds);
            yield return null;
        }
        source.volume = target;
        if (stopAtEnd) source.Stop();
    }

    private void StartAmbience()
    {
        AudioClip clip = ProceduralAmbience.Get(this.theme);
        if (this.ambience.clip != clip)
        {
            this.ambience.Stop();
            this.ambience.clip = clip;
            this.ambience.volume = 0f;
            if (clip != null) this.ambience.Play();
        }
        this.SetAmbienceLevel(1f);
    }

    private void SetAmbienceLevel(float level)
    {
        float baseVolume = this.profile != null ? this.profile.ambienceVolume : 0.3f;
        if (this.ambienceFadeRoutine != null) StopCoroutine(this.ambienceFadeRoutine);
        this.ambienceFadeRoutine = StartCoroutine(this.FadeSource(this.ambience, baseVolume * level, CrossfadeSeconds, false));
    }
}

/// <summary>Thông số hậu kỳ + màu nền cho từng vùng đất.</summary>
public struct AtmosphereLook
{
    public Color background;
    public float exposure;
    public float contrast;
    public float saturation;
    public Color colorFilter;
    public float vignette;
    public Color vignetteColor;
    public float bloomThreshold;
    public float bloomIntensity;
    public Color bloomTint;
    public float filmGrain;

    public static AtmosphereLook For(LandTheme theme)
    {
        AtmosphereLook look = new AtmosphereLook
        {
            background = new Color(0.08f, 0.09f, 0.12f),
            exposure = 0f,
            contrast = 6f,
            saturation = 6f,
            colorFilter = Color.white,
            vignette = 0.28f,
            vignetteColor = Color.black,
            bloomThreshold = 0.88f,
            bloomIntensity = 0.5f,
            bloomTint = Color.white,
            filmGrain = 0f
        };

        switch (theme)
        {
            case LandTheme.ForestStart:
                look.background = new Color(0.13f, 0.24f, 0.13f);
                look.saturation = 12f;
                look.colorFilter = new Color(1f, 0.98f, 0.9f);
                look.vignette = 0.24f;
                look.bloomTint = new Color(1f, 0.95f, 0.8f);
                break;
            case LandTheme.DarkForest:
                look.background = new Color(0.06f, 0.12f, 0.08f);
                look.exposure = -0.3f;
                look.contrast = 14f;
                look.saturation = -12f;
                look.colorFilter = new Color(0.8f, 0.92f, 0.88f);
                look.vignette = 0.42f;
                look.vignetteColor = new Color(0.01f, 0.04f, 0.03f);
                look.bloomThreshold = 0.75f;
                look.bloomIntensity = 0.9f;
                look.bloomTint = new Color(0.85f, 1f, 0.7f);
                break;
            case LandTheme.AncientCave:
                look.background = new Color(0.04f, 0.05f, 0.07f);
                look.exposure = -0.15f;
                look.contrast = 12f;
                look.colorFilter = new Color(0.88f, 0.88f, 1f);
                look.vignette = 0.5f;
                look.bloomThreshold = 0.72f;
                look.bloomIntensity = 1.1f;
                look.bloomTint = new Color(1f, 0.8f, 0.55f);
                look.filmGrain = 0.18f;
                break;
            case LandTheme.GuardianBattlefield:
                look.background = new Color(0.03f, 0.03f, 0.08f);
                look.contrast = 14f;
                look.colorFilter = new Color(1f, 0.92f, 0.86f);
                look.vignette = 0.36f;
                look.vignetteColor = new Color(0.12f, 0.02f, 0.02f);
                look.bloomThreshold = 0.78f;
                look.bloomIntensity = 0.9f;
                look.bloomTint = new Color(1f, 0.75f, 0.55f);
                break;
            case LandTheme.CursedTemple:
                look.background = new Color(0.07f, 0.05f, 0.1f);
                look.exposure = -0.12f;
                look.contrast = 12f;
                look.colorFilter = new Color(0.92f, 0.85f, 1f);
                look.vignette = 0.46f;
                look.vignetteColor = new Color(0.06f, 0.0f, 0.1f);
                look.bloomThreshold = 0.72f;
                look.bloomIntensity = 1.1f;
                look.bloomTint = new Color(0.85f, 0.7f, 1f);
                break;
            case LandTheme.TreasureSanctum:
                look.background = new Color(0.27f, 0.62f, 0.66f);
                look.saturation = 14f;
                look.colorFilter = new Color(1f, 0.97f, 0.88f);
                look.vignette = 0.22f;
                look.bloomThreshold = 0.82f;
                look.bloomIntensity = 0.9f;
                look.bloomTint = new Color(1f, 0.88f, 0.55f);
                break;
            case LandTheme.MainMenu:
                look.vignette = 0.32f;
                look.bloomIntensity = 0.6f;
                break;
        }
        return look;
    }
}
