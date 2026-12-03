using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Điều phối các khoảnh khắc kịch tính trong một scene:
/// thẻ tiêu đề vùng đất, lời thì thầm theo vị trí, màn ra mắt / gục ngã của Boss,
/// và cảnh nhặt mảnh chìa khóa (slow-motion + zoom + chớp vàng).
/// </summary>
public class StoryMoments : MonoBehaviour
{
    private const float BossIntroRange = 11f;
    private const float BossRefreshInterval = 0.5f;

    private class TrackedBoss
    {
        public Component component;
        public bool introduced;
        public bool defeated;
    }

    private LandTheme theme;
    private LandLore.WhisperPoint[] whispers;
    private bool[] whisperPlayed;
    private readonly List<TrackedBoss> bosses = new List<TrackedBoss>();
    private float nextBossRefresh;
    private float nextIntroAllowed;

    public static StoryMoments Create(LandTheme theme)
    {
        GameObject go = new GameObject("StoryMoments");
        StoryMoments moments = go.AddComponent<StoryMoments>();
        moments.theme = theme;
        return moments;
    }

    private void Start()
    {
        this.whispers = LandLore.GetWhispers(this.theme);
        this.whisperPlayed = new bool[this.whispers.Length];
        LostTreasureManager.Instance.OnFragmentCollectedEvent += this.OnFragmentCollected;
        LostTreasureManager.Instance.OnChestUnlockedEvent += this.OnChestUnlocked;
        StartCoroutine(this.ShowLandTitle());
    }

    private void OnDestroy()
    {
        if (LostTreasureManager.Instance == null) return;
        LostTreasureManager.Instance.OnFragmentCollectedEvent -= this.OnFragmentCollected;
        LostTreasureManager.Instance.OnChestUnlockedEvent -= this.OnChestUnlocked;
    }

    private IEnumerator ShowLandTitle()
    {
        yield return new WaitForSecondsRealtime(0.3f);
        if (!LandLore.TryGetTitle(this.theme, out LandLore.TitleCard card)) yield break;
        CinematicOverlay overlay = CinematicOverlay.Instance;
        if (overlay != null) overlay.ShowTitle(card.chapter, card.title, card.subtitle, card.accent, 2.4f);
        // Không cho Boss "cướp" khung tiêu đề ngay khi vừa vào màn.
        this.nextIntroAllowed = Time.unscaledTime + 3.8f;
    }

    private void Update()
    {
        PlayerCtrl player = PlayerCtrl.Instance;
        if (player == null) return;
        Vector2 playerPos = player.transform.position;

        this.UpdateWhispers(playerPos);
        this.UpdateBosses(playerPos);
    }

    private void UpdateWhispers(Vector2 playerPos)
    {
        for (int i = 0; i < this.whispers.Length; i++)
        {
            if (this.whisperPlayed[i]) continue;
            if (Vector2.Distance(playerPos, this.whispers[i].position) > this.whispers[i].radius) continue;
            this.whisperPlayed[i] = true;
            CinematicOverlay.Instance?.Whisper(this.whispers[i].text);
            if (this.whispers[i].ominous)
            {
                AudioManagerr.Instance?.PlaySFX("MonsterBreath", 0.9f);
                CameraJuice.Shake(0.12f, 0.6f);
            }
        }
    }

    private void UpdateBosses(Vector2 playerPos)
    {
        if (Time.unscaledTime >= this.nextBossRefresh)
        {
            this.nextBossRefresh = Time.unscaledTime + BossRefreshInterval;
            this.RefreshBossList();
            this.DecorateObjectives();
        }

        for (int i = 0; i < this.bosses.Count; i++)
        {
            TrackedBoss boss = this.bosses[i];
            if (boss.component == null || boss.defeated) continue;
            bool dead = IsBossDead(boss.component);

            if (!boss.introduced && !dead && boss.component.gameObject.activeInHierarchy
                && Time.unscaledTime >= this.nextIntroAllowed
                && Vector2.Distance(playerPos, boss.component.transform.position) <= BossIntroRange)
            {
                boss.introduced = true;
                this.nextIntroAllowed = Time.unscaledTime + 3.5f;
                this.PlayBossIntro(boss.component);
            }

            if (boss.introduced && dead)
            {
                boss.defeated = true;
                this.PlayBossDefeated(boss.component);
            }
        }
    }

    private void RefreshBossList()
    {
        this.Track(FindObjectsByType<BossLevel1>(FindObjectsSortMode.None));
        this.Track(FindObjectsByType<BossBringer>(FindObjectsSortMode.None));
        this.Track(FindObjectsByType<CursedTempleGuardian>(FindObjectsSortMode.None));
        this.Track(FindObjectsByType<BossCtrl>(FindObjectsSortMode.None));
    }

    private void DecorateObjectives()
    {
        LostTreasureManager manager = LostTreasureManager.Instance;
        foreach (KeyFragmentPickup fragment in FindObjectsByType<KeyFragmentPickup>(FindObjectsSortMode.None))
            if (!manager.HasFragment(fragment.FragmentIndex)) FragmentBeacon.AttachTo(fragment);

        foreach (SceneTransition exit in FindObjectsByType<SceneTransition>(FindObjectsSortMode.None))
            if (LandThemeResolver.IsForwardExit(exit)) PortalAwakening.AttachTo(exit);
    }

    private void Track(Component[] found)
    {
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i] == null || this.bosses.Exists(b => b.component == found[i])) continue;
            this.bosses.Add(new TrackedBoss { component = found[i] });
        }
    }

    public static bool IsBossDead(Component boss)
    {
        switch (boss)
        {
            case BossLevel1 level1: return level1.IsDead;
            case DamageReceiver receiver: return receiver.IsDead;
            case BossCtrl ctrl: return ctrl.BossDamReceive != null && ctrl.BossDamReceive.IsDead;
        }
        return false;
    }

    private void PlayBossIntro(Component boss)
    {
        string name = LandLore.GetBossName(boss, out string epithet);
        CinematicOverlay.Instance?.ShowTitle("— TRÙM CANH GIỮ XUẤT HIỆN —", name, epithet, new Color(1f, 0.35f, 0.3f), 1.6f);
        AudioManagerr.Instance?.PlaySFX("MonsterBreath", 1.2f);
        CameraJuice.SlowMotion(0.35f, 0.9f);
        CameraJuice.ZoomPunch(0.86f, 1.6f);
        CameraJuice.Shake(0.22f, 0.7f);
    }

    private void PlayBossDefeated(Component boss)
    {
        string name = LandLore.GetBossName(boss, out _);
        CameraJuice.SlowMotion(0.25f, 1.1f);
        CameraJuice.Shake(0.35f, 0.7f);
        CinematicOverlay.Instance?.Flash(new Color(1f, 0.95f, 0.8f, 0.65f), 0.7f);
        CinematicOverlay.Instance?.Whisper($"{Capitalize(name)} đã gục ngã!");
    }

    private void OnFragmentCollected(int index, string fragmentName)
    {
        CameraJuice.SlowMotion(0.3f, 0.9f);
        CameraJuice.ZoomPunch(0.8f, 1.5f);
        CameraJuice.Shake(0.12f, 0.4f);
        CinematicOverlay.Instance?.Flash(new Color(1f, 0.85f, 0.35f, 0.55f), 0.9f);
        if (LostTreasureManager.Instance.TotalCollectedCount < LostTreasureManager.TotalRequiredFragments)
            CinematicOverlay.Instance?.Whisper("Cánh cổng phía trước đã thức tỉnh... hãy tiến về vùng đất tiếp theo!");
    }

    private void OnChestUnlocked()
    {
        CameraJuice.SlowMotion(0.4f, 1.2f);
        CameraJuice.Shake(0.2f, 0.9f);
        CinematicOverlay.Instance?.Flash(new Color(1f, 0.9f, 0.5f, 0.75f), 1.4f);
    }

    private static string Capitalize(string upper)
    {
        string lower = upper.ToLower();
        string[] words = lower.Split(' ');
        for (int i = 0; i < words.Length; i++)
            if (words[i].Length > 0) words[i] = char.ToUpper(words[i][0]) + words[i].Substring(1);
        return string.Join(" ", words);
    }
}
