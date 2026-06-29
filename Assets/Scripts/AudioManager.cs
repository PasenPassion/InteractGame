using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ��Ч�����ࣺ������Ч���ƺͶ�Ӧ����Ƶ����
/// </summary>
[System.Serializable]
public class SFXData
{
    public string name;         // ��Ч���ƣ�Ψһ��ʶ��
    public AudioClip clip;      // ��Ч��Ƶ����
}

public class AudioManager : MonoBehaviour
{
    [Header("===== ��ƵԴ =====")]
    public AudioSource bgmSource;      // �������ֲ�����
    public AudioSource voiceSource;    // ����������
    public AudioSource sfxSource;      // ��Ч������

    [Header("===== �������� =====")]
    [Range(0f, 1f)]
    public float bgmMaxVolume = 0.8f;      // ���������������
    [Range(0f, 1f)]
    public float voiceMaxVolume = 1f;      // �����������
    [Range(0f, 1f)]
    public float sfxMaxVolume = 0.9f;      // ��Ч�������

    [Header("===== �������� =====")]
    public AudioClip bgmClip;           // ��������
    public float bgmFadeInDuration = 2f;   // ���ֽ���ʱ��
    public float bgmFadeOutDuration = 1.5f; // ���ֽ���ʱ��

    [Header("===== �����б������ؿ����飩=====")]
    public AudioClip[] level1Voices;    // ��һ������
    public AudioClip[] level2Voices;    // �ڶ�������
    public AudioClip[] level3Voices;    // ����������
    public AudioClip[] level4Voices;    // ���Ĺ�����
    public AudioClip[] level5Voices;    // ���������
    public AudioClip[] level6Voices;    // ����������

    [Header("===== ��Ч�б� =====")]
    public SFXData[] sfxList;           // ��Ч�б������� + ��Ƶ��

    private Dictionary<string, AudioClip> sfxDict;  // ��Ч���Ƶ���Ƶ��ӳ���ֵ�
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

        // ��ʼ����ƵԴ
        if (bgmSource == null)
            bgmSource = gameObject.AddComponent<AudioSource>();
        if (voiceSource == null)
            voiceSource = gameObject.AddComponent<AudioSource>();
        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();

        // ���ñ������ֲ�����
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.clip = bgmClip;
        bgmSource.volume = 0f;

        // ��������������
        voiceSource.loop = false;
        voiceSource.playOnAwake = false;
        voiceSource.volume = voiceMaxVolume;

        // ������Ч������
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxMaxVolume;

        // ��ʼ����Ч�ֵ�
        InitSFXDict();
    }

    private void Start()
    {
        PlayBGM();
    }

    /// <summary>
    /// ��ʼ����Ч�ֵ䣬������ת��Ϊ Dictionary �Ա���ٲ���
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
                    Debug.LogWarning($"��Ч�����ظ���{sfx.name}��������");
                }
            }
        }
    }

    /// <summary>
    /// ���ű������֣����Ե����������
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
            StartCoroutine(FadeBGMVolume(0f, bgmMaxVolume, bgmFadeInDuration));
        }
    }

    /// <summary>
    /// ֹͣ�������֣��������������壩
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
    /// ������Ч��ͨ����Ч���ƣ�
    /// </summary>
    /// <param name="sfxName">��Ч���ƣ���Ӧ SFXData �е� name��</param>
    public void PlaySFX(string sfxName)
    {
        if (string.IsNullOrEmpty(sfxName))
        {
            Debug.LogWarning("��Ч����Ϊ��");
            return;
        }

        if (sfxDict == null || !sfxDict.TryGetValue(sfxName, out AudioClip clip))
        {
            Debug.LogWarning($"��Ч�����ڣ�{sfxName}");
            return;
        }

        if (clip == null)
        {
            Debug.LogWarning($"��Ч����Ϊ�գ�{sfxName}");
            return;
        }

        sfxSource.PlayOneShot(clip);
    }

    /// <summary>
    /// ������Ч��ͨ�� AudioClip�������ɽӿڣ�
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
    /// ��������Ƿ����ڲ���
    /// </summary>
    public bool IsVoicePlaying()
    {
        return voiceSource.isPlaying;
    }

    /// <summary>
    /// �����Ч�Ƿ����ڲ���
    /// </summary>
    public bool IsSFXPlaying()
    {
        return sfxSource.isPlaying;
    }

    /// <summary>
    /// ֹͣ��ǰ����
    /// </summary>
    public void StopVoice()
    {
        voiceSource.Stop();
    }

    /// <summary>
    /// ֹͣ��ǰ��Ч
    /// </summary>
    public void StopSFX()
    {
        sfxSource.Stop();
    }

    /// <summary>
    /// ���ñ�����������
    /// </summary>
    public void SetBGMVolume(float volume)
    {
        if (bgmSource != null)
            bgmSource.volume = Mathf.Clamp01(volume) * bgmMaxVolume;
    }

    /// <summary>
    /// ������������
    /// </summary>
    public void SetVoiceVolume(float volume)
    {
        if (voiceSource != null)
            voiceSource.volume = Mathf.Clamp01(volume) * voiceMaxVolume;
    }

    /// <summary>
    /// ������Ч����
    /// </summary>
    public void SetSFXVolume(float volume)
    {
        if (sfxSource != null)
            sfxSource.volume = Mathf.Clamp01(volume) * sfxMaxVolume;
    }
}