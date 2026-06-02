using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [Header("===== 音频源 =====")]
    public AudioSource bgmSource;      // 背景音乐播放器
    public AudioSource voiceSource;    // 配音播放器

    [Header("===== 背景音乐 =====")]
    public AudioClip bgmClip;           // 背景音乐
    public float bgmFadeInDuration = 2f;   // 音乐渐显时间
    public float bgmFadeOutDuration = 1.5f; // 音乐渐隐时间

    [Header("===== 配音列表（按关卡分组）=====")]
    public AudioClip[] level1Voices;    // 第一关配音
    public AudioClip[] level2Voices;    // 第二关配音
    public AudioClip[] level3Voices;    // 第三关配音
    public AudioClip[] level4Voices;    // 第四关配音
    public AudioClip[] level5Voices;    // 第五关配音
    public AudioClip[] level6Voices;    // 第六关配音

    private static AudioManager instance;
    public static AudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<AudioManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("AudioManager");
                    instance = go.AddComponent<AudioManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        // 初始化音频源
        if (bgmSource == null)
            bgmSource = gameObject.AddComponent<AudioSource>();
        if (voiceSource == null)
            voiceSource = gameObject.AddComponent<AudioSource>();

        // 配置背景音乐播放器
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.clip = bgmClip;

        // 配置配音播放器
        voiceSource.loop = false;
        voiceSource.playOnAwake = false;
    }

    private void Start()
    {
        PlayBGM();
    }

    /// <summary>
    /// 播放背景音乐（渐显）
    /// </summary>
    public void PlayBGM()
    {
        if (bgmSource == null || bgmClip == null) return;

        if (!bgmSource.isPlaying)
        {
            bgmSource.volume = 0f;
            bgmSource.Play();
            StartCoroutine(FadeBGMVolume(0f, 1f, bgmFadeInDuration));
        }
    }

    /// <summary>
    /// 停止背景音乐（渐隐后销毁物体）
    /// </summary>
    public void StopBGMAndDestroy()
    {
        if (bgmSource == null) return;
        StartCoroutine(StopBGMAndDestroyCoroutine());
    }

    private IEnumerator StopBGMAndDestroyCoroutine()
    {
        // 渐隐背景音乐
        float startVol = bgmSource.volume;
        float elapsed = 0f;

        while (elapsed < bgmFadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / bgmFadeOutDuration;
            bgmSource.volume = Mathf.Lerp(startVol, 0f, t);
            yield return null;
        }

        bgmSource.Stop();
        bgmSource.volume = 0f;

        // 销毁整个 AudioManager 物体
        Destroy(gameObject);
    }

    /// <summary>
    /// 渐变背景音乐音量
    /// </summary>
    private IEnumerator FadeBGMVolume(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            bgmSource.volume = Mathf.Lerp(from, to, t);
            yield return null;
        }
        bgmSource.volume = to;
    }

    /// <summary>
    /// 播放配音（根据关卡和索引）
    /// </summary>
    /// <param name="level">关卡编号（1-6）</param>
    /// <param name="index">该关卡的配音索引</param>
    public void PlayVoice(int level, int index)
    {
        AudioClip clip = GetVoiceClip(level, index);
        if (clip == null)
        {
            Debug.LogWarning($"配音不存在：第{level}关，索引{index}");
            return;
        }

        voiceSource.Stop();
        voiceSource.clip = clip;
        voiceSource.Play();
    }

    /// <summary>
    /// 获取配音剪辑
    /// </summary>
    private AudioClip GetVoiceClip(int level, int index)
    {
        switch (level)
        {
            case 1:
                if (level1Voices != null && index >= 0 && index < level1Voices.Length)
                    return level1Voices[index];
                break;
            case 2:
                if (level2Voices != null && index >= 0 && index < level2Voices.Length)
                    return level2Voices[index];
                break;
            case 3:
                if (level3Voices != null && index >= 0 && index < level3Voices.Length)
                    return level3Voices[index];
                break;
            case 4:
                if (level4Voices != null && index >= 0 && index < level4Voices.Length)
                    return level4Voices[index];
                break;
            case 5:
                if (level5Voices != null && index >= 0 && index < level5Voices.Length)
                    return level5Voices[index];
                break;
            case 6:
                if (level6Voices != null && index >= 0 && index < level6Voices.Length)
                    return level6Voices[index];
                break;
        }
        return null;
    }

    /// <summary>
    /// 检查配音是否正在播放
    /// </summary>
    public bool IsVoicePlaying()
    {
        return voiceSource.isPlaying;
    }

    /// <summary>
    /// 停止当前配音
    /// </summary>
    public void StopVoice()
    {
        voiceSource.Stop();
    }

    /// <summary>
    /// 设置背景音乐音量
    /// </summary>
    public void SetBGMVolume(float volume)
    {
        if (bgmSource != null)
            bgmSource.volume = Mathf.Clamp01(volume);
    }

    /// <summary>
    /// 设置配音音量
    /// </summary>
    public void SetVoiceVolume(float volume)
    {
        if (voiceSource != null)
            voiceSource.volume = Mathf.Clamp01(volume);
    }
}