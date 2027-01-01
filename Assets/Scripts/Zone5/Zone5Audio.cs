using System;
using System.Collections.Generic;
using UnityEngine;

public enum Sfx
{
    PulseShot,
    PierceShot,
    ArcShot,
    Hit,
    WeakHit,
    EnemyDeath,
    PlayerHurt,
    Dodge,
    DodgeAvoid,
    PhaseShift,
    EnemyShot,
    LaserOn,
    Alarm,
    BossStrike,
    CoreOpen,
    BossPhase,
    Checkpoint,
    GameOver,
    ZoneClear,
    UiClick
}

public enum MusicTrack
{
    None,
    Zone,
    Boss
}

[Serializable]
public class SfxEntry
{
    public Sfx id;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
}

// Pusat audio Zona 5. Skrip lain cukup memanggil Zone5Audio.Play(Sfx.Hit) atau Zone5Audio.Music(...).
// Tanpa objek Zone5Audio di scene, semua panggilan diabaikan (tidak error).
//
// Mixer (sesuai GDD): Music -6 dB / SFX 0 dB / UI -3 dB. Dihitung di sini (bukan AudioMixer asset)
// supaya tidak butuh pengaturan manual; ubah nilai dB di Inspector bila perlu.
public class Zone5Audio : MonoBehaviour
{
    public static Zone5Audio Instance { get; private set; }

    [Header("Efek suara")]
    public SfxEntry[] effects;

    [Header("Musik")]
    public AudioClip zoneMusic;
    public AudioClip bossMusic;
    public float fadeTime = 1.2f;

    [Header("Mixer sederhana (dB)")]
    public float musicDb = -6f;
    public float sfxDb = 0f;
    public float uiDb = -3f;

    [Header("Lainnya")]
    public int voices = 16;
    [Tooltip("Efek di luar jarak ini (dari kamera) tidak terdengar")]
    public float hearingDistance = 70f;
    [Range(0f, 0.2f)] public float pitchVariation = 0.05f;

    private readonly Dictionary<Sfx, SfxEntry> map = new Dictionary<Sfx, SfxEntry>();
    private AudioSource[] pool;
    private AudioSource[] music;
    private int nextVoice;
    private int activeMusic = -1;
    private MusicTrack currentTrack = MusicTrack.None;

    private void Awake()
    {
        Instance = this;

        if (effects != null)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                if (effects[i] != null && effects[i].clip != null) map[effects[i].id] = effects[i];
            }
        }

        pool = new AudioSource[Mathf.Max(4, voices)];
        for (int i = 0; i < pool.Length; i++) pool[i] = CreateSource("Sfx" + i, false);

        music = new AudioSource[2];
        for (int i = 0; i < music.Length; i++) music[i] = CreateSource("Music" + i, true);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private AudioSource CreateSource(string sourceName, bool loop)
    {
        GameObject go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);

        AudioSource src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        return src;
    }

    private static float DbToLinear(float db)
    {
        return Mathf.Pow(10f, db / 20f);
    }

    // ---------------------------------------------------------------- API statis

    public static void Play(Sfx id)
    {
        if (Instance != null) Instance.PlayInternal(id, false, Vector3.zero);
    }

    // Versi posisi: makin jauh dari kamera makin pelan
    public static void Play(Sfx id, Vector3 worldPosition)
    {
        if (Instance != null) Instance.PlayInternal(id, true, worldPosition);
    }

    public static void Music(MusicTrack track)
    {
        if (Instance != null) Instance.SetMusic(track);
    }

    // ---------------------------------------------------------------- Efek suara

    private void PlayInternal(Sfx id, bool positional, Vector3 position)
    {
        SfxEntry entry;
        if (!map.TryGetValue(id, out entry)) return;

        float volume = entry.volume * DbToLinear(id == Sfx.UiClick ? uiDb : sfxDb);

        if (positional && Camera.main != null)
        {
            float distance = Mathf.Abs(position.x - Camera.main.transform.position.x);
            volume *= Mathf.Clamp01(1f - distance / hearingDistance);
            if (volume < 0.02f) return;
        }

        AudioSource src = NextFreeSource();
        src.clip = entry.clip;
        src.volume = Mathf.Clamp01(volume);
        src.pitch = UsesPitchVariation(id) ? 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation) : 1f;
        src.Play();
    }

    private static bool UsesPitchVariation(Sfx id)
    {
        switch (id)
        {
            case Sfx.Alarm:
            case Sfx.Checkpoint:
            case Sfx.GameOver:
            case Sfx.ZoneClear:
            case Sfx.UiClick:
            case Sfx.PhaseShift:
                return false;
            default:
                return true;
        }
    }

    private AudioSource NextFreeSource()
    {
        for (int i = 0; i < pool.Length; i++)
        {
            int index = (nextVoice + i) % pool.Length;
            if (!pool[index].isPlaying)
            {
                nextVoice = (index + 1) % pool.Length;
                return pool[index];
            }
        }

        // Semua suara terpakai: ambil alih yang tertua
        AudioSource stolen = pool[nextVoice];
        nextVoice = (nextVoice + 1) % pool.Length;
        return stolen;
    }

    // ---------------------------------------------------------------- Musik

    private void SetMusic(MusicTrack track)
    {
        if (track == currentTrack) return;
        currentTrack = track;

        AudioClip clip = track == MusicTrack.Zone ? zoneMusic : (track == MusicTrack.Boss ? bossMusic : null);

        if (clip == null)
        {
            activeMusic = -1;   // semua sumber memudar hingga senyap
            return;
        }

        int next = activeMusic == 0 ? 1 : 0;
        AudioSource src = music[next];
        src.clip = clip;
        src.volume = 0f;
        src.Play();
        activeMusic = next;
    }

    private void Update()
    {
        float target = DbToLinear(musicDb);
        float step = Time.unscaledDeltaTime / Mathf.Max(0.05f, fadeTime) * target;

        for (int i = 0; i < music.Length; i++)
        {
            AudioSource src = music[i];
            if (!src.isPlaying) continue;

            float goal = i == activeMusic ? target : 0f;
            src.volume = Mathf.MoveTowards(src.volume, goal, step);

            if (i != activeMusic && src.volume <= 0.001f) src.Stop();
        }
    }
}
