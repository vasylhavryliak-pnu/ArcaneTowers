using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Music Clips")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip battleNormalMusic;
    [SerializeField] private AudioClip battleDoubleManaMusic;
    [SerializeField] private AudioClip victoryMusic;
    [SerializeField] private AudioClip defeatMusic;
    [SerializeField] private AudioClip drawMusic;

    [Header("Mode & Timing")]
    [SerializeField] private bool startInMenuMode = false;
    [SerializeField] private float doubleManaStartTime = 180f;
    [SerializeField] private float musicFadeDuration = 0.8f;
    [SerializeField] private float menuMusicAfterJingleDelay = 0f;

    [Header("Volumes")]
    [SerializeField, Range(0f, 1f)] private float masterMusicVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float masterSfxVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float resultJingleVolume = 0.7f;

    [Header("SFX Polish")]
    [SerializeField, Range(0f, 0.15f)] private float sfxPitchJitter = 0.05f;
    [SerializeField] private float minSfxRepeatInterval = 0.06f;
    [SerializeField] private int sfxPoolSize = 12;

    public float MasterSfxVolume => masterSfxVolume;

    private AudioSource musicSource;
    private AudioSource jingleSource;
    private readonly List<AudioSource> sfxPool = new List<AudioSource>();
    private int[] poolTokens;
    private int nextPoolIndex;

    private readonly Dictionary<AudioClip, float> lastPlayedTimes = new Dictionary<AudioClip, float>();

    private Coroutine musicFadeCoroutine;
    private Coroutine postMatchMusicCoroutine;
    private float elapsedMatchTime;
    private bool inMenuMode;
    private bool doubleManaMusicStarted;
    private bool matchEndMusicPlayed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        musicSource = CreateAudioSource("MusicSource", true, masterMusicVolume);
        jingleSource = CreateAudioSource("JingleSource", false, resultJingleVolume);

        int count = Mathf.Max(1, sfxPoolSize);
        poolTokens = new int[count];
        for (int i = 0; i < count; i++)
        {
            sfxPool.Add(CreateAudioSource($"SfxSource_{i}", false, masterSfxVolume));
        }
    }

    private void Start()
    {
        elapsedMatchTime = 0f;
        doubleManaMusicStarted = false;
        matchEndMusicPlayed = false;
        inMenuMode = startInMenuMode;

        if (inMenuMode)
            PlayMusicImmediate(menuMusic);
        else
            PlayMusicImmediate(battleNormalMusic);
    }

    private void OnDestroy()
    {
        StopPostMatchRoutine();

        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (inMenuMode || matchEndMusicPlayed) return;

        MatchManager mm = MatchManager.Instance;
        if (mm == null) return;

        if (mm.IsMatchOver)
        {
            PlayMatchEndMusic(mm.PlayerScore, mm.EnemyScore);
            return;
        }

        elapsedMatchTime += Time.deltaTime;
        if (!doubleManaMusicStarted && elapsedMatchTime >= doubleManaStartTime)
        {
            doubleManaMusicStarted = true;
            if (battleDoubleManaMusic != null)
                CrossFadeToMusic(battleDoubleManaMusic);
        }
    }

    public void PlayMenuMusic()
    {
        StopPostMatchRoutine();
        inMenuMode = true;
        CrossFadeToMusic(menuMusic);
    }

    public void StartBattleMusic()
    {
        StopPostMatchRoutine();
        jingleSource.Stop();

        inMenuMode = false;
        elapsedMatchTime = 0f;
        doubleManaMusicStarted = false;
        matchEndMusicPlayed = false;
        CrossFadeToMusic(battleNormalMusic);
    }

    public void PlaySfx(AudioClip clip, float volumeScale = 1f, float maxDuration = 0f)
    {
        if (clip == null) return;

        float now = Time.unscaledTime;
        if (lastPlayedTimes.TryGetValue(clip, out float lastTime) && now - lastTime < minSfxRepeatInterval)
            return;
        lastPlayedTimes[clip] = now;

        float finalVolume = Mathf.Clamp01(masterSfxVolume * volumeScale);
        float pitch = 1f + Random.Range(-sfxPitchJitter, sfxPitchJitter);

        int poolIndex = GetFreeSfxSourceIndex();
        AudioSource src = sfxPool[poolIndex];
        poolTokens[poolIndex]++;
        int token = poolTokens[poolIndex];

        float effectiveLength = clip.length / Mathf.Max(0.1f, pitch);
        if (maxDuration > 0f && effectiveLength > maxDuration)
        {
            StartCoroutine(PlayCuttableSfx(src, poolIndex, token, clip, finalVolume, pitch, maxDuration));
            return;
        }

        src.Stop();
        src.clip = clip;
        src.volume = finalVolume;
        src.pitch = pitch;
        src.Play();
    }

    private int GetFreeSfxSourceIndex()
    {
        for (int i = 0; i < sfxPool.Count; i++)
        {
            if (!sfxPool[i].isPlaying)
                return i;
        }

        int chosen = nextPoolIndex;
        nextPoolIndex = (nextPoolIndex + 1) % sfxPool.Count;
        return chosen;
    }

    private IEnumerator PlayCuttableSfx(AudioSource src, int poolIndex, int token, AudioClip clip, float volume, float pitch, float maxDuration)
    {
        src.Stop();
        src.clip = clip;
        src.volume = volume;
        src.pitch = pitch;
        src.Play();

        float fadeTime = Mathf.Min(0.08f, maxDuration * 0.25f);
        float holdTime = Mathf.Max(0f, maxDuration - fadeTime);

        if (holdTime > 0f)
            yield return new WaitForSecondsRealtime(holdTime);

        if (poolTokens[poolIndex] != token) yield break;

        float elapsed = 0f;
        while (elapsed < fadeTime)
        {
            if (poolTokens[poolIndex] != token) yield break;
            elapsed += Time.unscaledDeltaTime;
            src.volume = Mathf.Lerp(volume, 0f, elapsed / Mathf.Max(0.001f, fadeTime));
            yield return null;
        }

        if (poolTokens[poolIndex] == token)
            src.Stop();
    }

    private void PlayMatchEndMusic(int playerScore, int enemyScore)
    {
        matchEndMusicPlayed = true;

        if (musicFadeCoroutine != null)
        {
            StopCoroutine(musicFadeCoroutine);
            musicFadeCoroutine = null;
        }
        StopPostMatchRoutine();
        musicSource.Stop();

        int outcome = MatchEndPanel.ResolveMatchOutcome(playerScore, enemyScore, out _, out _, out _);
        AudioClip resultClip = outcome > 0
            ? victoryMusic
            : (outcome < 0 ? defeatMusic : drawMusic);

        float waitBeforeMenu = 0f;
        if (resultClip != null)
        {
            jingleSource.Stop();
            jingleSource.clip = resultClip;
            jingleSource.loop = false;
            jingleSource.volume = resultJingleVolume;
            jingleSource.Play();
            waitBeforeMenu = Mathf.Max(0f, resultClip.length + menuMusicAfterJingleDelay);
        }

        if (menuMusic != null)
        {
            postMatchMusicCoroutine = StartCoroutine(StartMenuMusicAfterJingle(waitBeforeMenu));
        }
    }

    private IEnumerator StartMenuMusicAfterJingle(float delaySeconds)
    {
        if (delaySeconds > 0f)
            yield return new WaitForSecondsRealtime(delaySeconds);

        postMatchMusicCoroutine = null;
        CrossFadeToMusic(menuMusic);
    }

    private void StopPostMatchRoutine()
    {
        if (postMatchMusicCoroutine != null)
        {
            StopCoroutine(postMatchMusicCoroutine);
            postMatchMusicCoroutine = null;
        }
    }

    private void PlayMusicImmediate(AudioClip clip)
    {
        if (clip == null) return;
        musicSource.clip = clip;
        musicSource.volume = masterMusicVolume;
        musicSource.loop = true;
        musicSource.Play();
    }

    private void CrossFadeToMusic(AudioClip newClip)
    {
        if (newClip == null || (musicSource.clip == newClip && musicSource.isPlaying)) return;

        if (musicFadeCoroutine != null)
            StopCoroutine(musicFadeCoroutine);

        musicFadeCoroutine = StartCoroutine(FadeSwitchRoutine(newClip));
    }

    private IEnumerator FadeSwitchRoutine(AudioClip newClip)
    {
        float halfFade = Mathf.Max(0.05f, musicFadeDuration * 0.5f);

        if (musicSource.isPlaying)
        {
            float startVol = musicSource.volume;
            float t = 0f;
            while (t < halfFade)
            {
                t += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(startVol, 0f, t / halfFade);
                yield return null;
            }
            musicSource.Stop();
        }

        musicSource.clip = newClip;
        musicSource.loop = true;
        musicSource.volume = 0f;
        musicSource.Play();

        float up = 0f;
        while (up < halfFade)
        {
            up += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(0f, masterMusicVolume, up / halfFade);
            yield return null;
        }

        musicSource.volume = masterMusicVolume;
        musicFadeCoroutine = null;
    }

    private AudioSource CreateAudioSource(string childName, bool loop, float volume)
    {
        GameObject obj = new GameObject(childName);
        obj.transform.SetParent(transform, false);
        AudioSource src = obj.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.loop = loop;
        src.volume = volume;
        return src;
    }
}