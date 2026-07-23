using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 音效管理类：管理音效名称和对应的音频片段
/// </summary>
[System.Serializable]
public class SFXData
{
    public string name;         // 音效名称（唯一标识）
    public AudioClip clip;      // 音效音频片段
}

public class AudioManager : MonoBehaviour
{
    [Header("===== 音频源 =====")]
    public AudioSource bgmSource;      // 背景音乐播放器
    public AudioSource voiceSource;    // 语音播放器
    public AudioSource sfxSource;      // 音效播放器

    [Header("===== 音量设置 =====")]
    [Range(0f, 1f)]
    public float bgmMaxVolume = 0.8f;      // 背景音乐最大音量
    [Range(0f, 1f)]
    public float voiceMaxVolume = 1f;      // 语音最大音量
    [Range(0f, 1f)]
    public float sfxMaxVolume = 0.9f;      // 音效最大音量

    [Header("===== 背景音乐 =====")]
    public AudioClip bgmClip;           // 背景音乐
    public float bgmFadeInDuration = 2f;   // 音乐渐入时间
    public float bgmFadeOutDuration = 1.5f; // 音乐渐出时间

    [Header("===== 语音列表（按关卡分组）=====")]
    public AudioClip[] level1Voices;    // 第一关语音
    public AudioClip[] level2Voices;    // 第二关语音
    public AudioClip[] level3Voices;    // 第三关语音
    public AudioClip[] level4Voices;    // 第四关语音
    public AudioClip[] level5Voices;    // 第五关语音
    public AudioClip[] level6Voices;    // 第六关语音

    [Header("===== 音效列表 =====")]
    public SFXData[] sfxList;           // 音效列表（名称 + 音频）

    private Dictionary<string, AudioClip> sfxDict;  // 音效名称到音频的映射字典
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
                    GameObject prefab = Resources.Load<GameObject>("Prefabs/AudioManager");
                    if (prefab != null)
                    {
                        GameObject go = Object.Instantiate(prefab);
                        instance = go.GetComponent<AudioManager>();
                        DontDestroyOnLoad(go);
                    }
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
        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();

        // 设置背景音乐播放器
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.clip = bgmClip;
        bgmSource.volume = bgmMaxVolume;

        // 设置语音播放器
        voiceSource.loop = false;
        voiceSource.playOnAwake = false;
        voiceSource.volume = voiceMaxVolume;

        // 设置音效播放器
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxMaxVolume;

        // 初始化音效字典
        InitSFXDict();
    }

    private void Start()
    {
        PlayBGM();
    }

    /// <summary>
    /// 初始化音效字典，将列表转换为 Dictionary 以便快速查找
    /// </summary>
    private void InitSFXDict()
    {
        sfxDict = new Dictionary<string, AudioClip>();
        if (sfxList == null) return;

        foreach (var sfx in sfxList)
        {
            if (sfx != null && !string.IsNullOrEmpty(sfx.name) && sfx.clip != null)
            {
                if (!sfxDict.ContainsKey(sfx.name))
                {
                    sfxDict.Add(sfx.name, sfx.clip);
                }
                else
                {
                    Debug.LogWarning($"音效名称重复：{sfx.name}，已忽略");
                }
            }
        }
    }

    /// <summary>
    /// 播放背景音乐（带淡入效果）
    /// </summary>
    public void PlayBGM()
    {
        if (bgmSource == null) return;

        if (bgmClip == null)
            bgmClip = Resources.Load<AudioClip>("Audios/游戏背景音-无限循环(1)");

        if (bgmClip == null) return;

        if (!bgmSource.isPlaying)
        {
            bgmSource.volume = 0f;
            bgmSource.Play();
            bgmSource.volume = 0f;
            StartCoroutine(FadeBGMVolume(0f, bgmMaxVolume, bgmFadeInDuration));
        }
    }

    /// <summary>
    /// 停止背景音乐（带淡出并销毁）
    /// </summary>
    public void StopBGMAndDestroy()
    {
        if (bgmSource == null) return;
        StartCoroutine(StopBGMAndDestroyCoroutine());
    }

    private IEnumerator StopBGMAndDestroyCoroutine()
    {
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
        Destroy(gameObject);
    }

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

    public void PlayVoice(int level, int index)
    {
        AudioClip clip = GetVoiceClip(level, index);
        if (clip == null)
        {
            return;
        }

        voiceSource.Stop();
        voiceSource.clip = clip;
        voiceSource.Play();
    }

    public void PlayVoice(AudioClip clip)
    {
        if (clip == null)
        {
            return;
        }

        voiceSource.Stop();
        voiceSource.clip = clip;
        voiceSource.Play();
    }

    public AudioClip GetVoiceClip(int level, int index)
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
    /// 播放音效（通过音效名称）
    /// </summary>
    /// <param name="sfxName">音效名称（对应 SFXData 中的 name）</param>
    public void PlaySFX(string sfxName)
    {
        if (string.IsNullOrEmpty(sfxName))
        {
            Debug.LogWarning("音效名称为空");
            return;
        }

        if (sfxDict == null || !sfxDict.TryGetValue(sfxName, out AudioClip clip))
        {
            Debug.LogWarning($"音效不存在：{sfxName}");
            return;
        }

        if (clip == null)
        {
            Debug.LogWarning($"音效为空：{sfxName}");
            return;
        }

        sfxSource.PlayOneShot(clip);
    }

    /// <summary>
    /// 播放音效（通过 AudioClip，供外部接口调用）
    /// </summary>
    public void PlaySFX(AudioClip clip)
    {
        Debug.Log(1);
        Debug.Log(clip);
        Debug.Log(sfxSource);
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip);
    }

    /// <summary>
    /// 检查语音是否正在播放
    /// </summary>
    public bool IsVoicePlaying()
    {
        return voiceSource.isPlaying;
    }

    /// <summary>
    /// 检查音效是否正在播放
    /// </summary>
    public bool IsSFXPlaying()
    {
        return sfxSource.isPlaying;
    }

    /// <summary>
    /// 停止当前语音
    /// </summary>
    public void StopVoice()
    {
        voiceSource.Stop();
    }

    /// <summary>
    /// 停止当前音效
    /// </summary>
    public void StopSFX()
    {
        sfxSource.Stop();
    }

    /// <summary>
    /// 设置背景音乐音量
    /// </summary>
    public void SetBGMVolume(float volume)
    {
        if (bgmSource != null)
            bgmSource.volume = Mathf.Clamp01(volume) * bgmMaxVolume;
    }

    /// <summary>
    /// 设置语音音量
    /// </summary>
    public void SetVoiceVolume(float volume)
    {
        if (voiceSource != null)
            voiceSource.volume = Mathf.Clamp01(volume) * voiceMaxVolume;
    }

    /// <summary>
    /// 设置音效音量
    /// </summary>
    public void SetSFXVolume(float volume)
    {
        if (sfxSource != null)
            sfxSource.volume = Mathf.Clamp01(volume) * sfxMaxVolume;
    }
}
