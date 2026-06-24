using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 字幕数据类：包含文本内容和显示持续时间
/// </summary>
[System.Serializable]
public class SubtitleData
{
    [TextArea]
    public string text;      // 字幕文本内容
    public float duration;   // 该字幕显示持续时间（秒）

    public SubtitleData()
    {
        text = "";
        duration = 2.5f;
    }

    public SubtitleData(string text, float duration)
    {
        this.text = text;
        this.duration = duration;
    }
}

public abstract class GameFlowManager2D : MonoBehaviour
{
    [Header("===== 通用组件 =====")]
    public TextMeshProUGUI subtitleText;         // 字幕组件
    public VideoPlayer transitionVideoPlayer;     // 转场视频播放器
    public RawImage transitionRawImage;           // 转场视频显示
    public string nextSceneName = "NextScene";    // 下一关场景名称
    public float subtitleLineDelay = 2.5f;        // 字幕默认显示时间（当没有音频时使用）
    public float subtitleNextLineDelay = 0.5f;        // 字幕无缝切换到下一句的间隔时间

    [Header("===== 视频设置 =====")]
    public float threshold = 0.1f;                // 黑屏转透明阈值

    // 视频相关（protected 供子类使用）
    protected RenderTexture transitionRT;
    protected Material defaultRawImageMaterial;
    protected bool isVideoPrepared = false;

    // 音频管理器引用
    protected AudioManager audioManager;

    protected virtual void Start()
    {
        // 获取音频管理器实例
        audioManager = AudioManager.Instance;

        // 初始隐藏字幕
        if (subtitleText != null)
            subtitleText.gameObject.SetActive(false);

        // 初始化过渡视频
        SetupTransitionVideo();
    }

    /// <summary>
    /// 处理拖拽放置（子类必须实现）
    /// </summary>
    public abstract void HandleDrop(GameObject droppedObj, DropZone2D.ZoneType zoneType);

    /// <summary>
    /// 设置物体的可拖拽状态
    /// </summary>
    protected void SetDraggable(GameObject obj, bool draggable)
    {
        if (obj == null) return;
        DragDrop2D drag = obj.GetComponent<DragDrop2D>();
        if (drag != null)
            drag.SetDraggable(draggable);
    }

    /// <summary>
    /// 重置拖拽物体位置
    /// </summary>
    protected void ResetDraggedObject(GameObject obj)
    {
        if (obj == null) return;
        DragDrop2D drag = obj.GetComponent<DragDrop2D>();
        if (drag != null)
            drag.ResetPosition();
    }

    /// <summary>
    /// 显示单行字幕
    /// </summary>
    public virtual void ShowSubtitle(string text)
    {
        if (subtitleText != null)
        {
            subtitleText.text = text;
            subtitleText.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// 显示单行字幕并等待
    /// </summary>
    public IEnumerator ShowSubtitleAndWait(string text, float waitTime)
    {
        if (subtitleText == null) yield break;

        ShowSubtitle(text);

        yield return new WaitForSeconds(waitTime);
        HideSubtitle();
    }

    /// <summary>
    /// 显示单行字幕并等待（自动从音频获取时长）
    /// </summary>
    public IEnumerator ShowSubtitleAndWait(string text, AudioClip audioClip)
    {
        if (subtitleText == null) yield break;

        ShowSubtitle(text);

        // 播放语音
        if (audioManager != null && audioClip != null)
        {
            audioManager.PlaySFX(audioClip);
            // 等待音频播放完成
            yield return new WaitForSeconds(audioClip.length);
        }
        else
        {
            // 没有音频时使用默认时长
            yield return new WaitForSeconds(subtitleLineDelay);
        }

        HideSubtitle();
    }

    /// <summary>
    /// 显示多行字幕（使用 SubtitleData 数组，每行字幕可单独设置持续时间）
    /// </summary>
    /// <param name="keepLastLine">是否保持最后一行显示（true=常驻，false=最后一行也等待后清空）</param>
    /// <param name="subtitles">字幕数据数组</param>
    public virtual IEnumerator ShowMultilineSubtitle(bool keepLastLine = true, params SubtitleData[] subtitles)
    {
        if (subtitleText == null) yield break;
        if (subtitles == null || subtitles.Length == 0) yield break;

        subtitleText.gameObject.SetActive(true);

        for (int i = 0; i < subtitles.Length; i++)
        {
            subtitleText.text = subtitles[i].text;
            float duration = subtitles[i].duration > 0 ? subtitles[i].duration : subtitleLineDelay;

            bool isLastLine = (i == subtitles.Length - 1);

            if (!isLastLine)
            {
                yield return new WaitForSeconds(duration);
            }
            else if (isLastLine && !keepLastLine)
            {
                yield return new WaitForSeconds(duration);
                subtitleText.text = "";
            }
        }
    }

    /// <summary>
    /// 显示多行字幕（保持原有功能，使用统一延迟时间）
    /// </summary>
    public virtual IEnumerator ShowMultilineSubtitle(bool keepLastLine = true, params string[] lines)
    {
        if (subtitleText == null) yield break;
        if (lines == null || lines.Length == 0) yield break;

        subtitleText.gameObject.SetActive(true);

        for (int i = 0; i < lines.Length; i++)
        {
            subtitleText.text = lines[i];
            bool isLastLine = (i == lines.Length - 1);

            if (!isLastLine)
            {
                yield return new WaitForSeconds(subtitleLineDelay);
            }
            else if (isLastLine && !keepLastLine)
            {
                yield return new WaitForSeconds(subtitleLineDelay);
                subtitleText.text = "";
            }
        }
    }

    /// <summary>
    /// 显示多行字幕并播放对应的语音列表（自动从音频获取时长）
    /// </summary>
    /// <param name="keepLastLine">是否保持最后一行显示</param>
    /// <param name="subtitleAudioPairs">字幕和音频的配对数组</param>
    public virtual IEnumerator ShowMultilineSubtitleWithAudio(bool keepLastLine = true, params SubtitleAudioPair[] pairs)
    {
        if (subtitleText == null) yield break;
        if (pairs == null || pairs.Length == 0) yield break;

        subtitleText.gameObject.SetActive(true);

        for (int i = 0; i < pairs.Length; i++)
        {
            subtitleText.text = pairs[i].text;

            // 如果有对应的音频，播放并等待音频结束
            if (audioManager != null && pairs[i].audioClip != null)
            {
                audioManager.PlaySFX(pairs[i].audioClip);
                yield return new WaitForSeconds(pairs[i].audioClip.length);
            }
            else
            {
                // 没有音频时使用默认时长
                float duration = pairs[i].duration > 0 ? pairs[i].duration : subtitleLineDelay;
                yield return new WaitForSeconds(duration);
            }

            bool isLastLine = (i == pairs.Length - 1);

            if (isLastLine && !keepLastLine)
            {
                subtitleText.text = "";
            }
        }
    }

    /// <summary>
    /// 显示多行字幕并播放语音（使用关卡、起始索引和文本数组，自动获取音频时长）
    /// </summary>
    /// <param name="level">关卡编号（1-6）</param>
    /// <param name="startIndex">语音数组的起始索引</param>
    /// <param name="keepLastLine">是否保持最后一行显示</param>
    /// <param name="texts">字幕文本数组</param>
    public virtual IEnumerator ShowMultilineSubtitleWithVoice(int level, int startIndex, bool keepLastLine = true, params string[] texts)
    {
        if (subtitleText == null) yield break;
        if (texts == null || texts.Length == 0) yield break;
        if (audioManager == null)
        {
            audioManager = AudioManager.Instance;
        }

        subtitleText.gameObject.SetActive(true);

        for (int i = 0; i < texts.Length; i++)
        {
            subtitleText.text = texts[i];

            // 获取对应索引的语音（从 startIndex + i 开始）
            AudioClip clip = GetVoiceClip(level, startIndex + i);

            if (clip != null)
            {
                audioManager.PlayVoice(clip);
                yield return new WaitForSeconds(clip.length);
            }
            else
            {
                // 没有语音时使用默认时长
                yield return new WaitForSeconds(subtitleLineDelay);
            }

            bool isLastLine = (i == texts.Length - 1);
            if (isLastLine && !keepLastLine)
            {
                subtitleText.text = "";
            }
        }
    }

    /// <summary>
    /// 获取指定关卡和索引的语音剪辑（子类可重写）
    /// </summary>
    protected virtual AudioClip GetVoiceClip(int level, int index)
    {
        // 这个方法由子类重写，或者直接使用 AudioManager 的 GetVoiceClip
        return AudioManager.Instance.GetVoiceClip(level, index);
    }

    // 计算字幕总时长
    protected float GetSubtitleTotalDuration(int level, int startIndex, int count)
    {
        if (audioManager == null) return subtitleLineDelay * count;

        float total = 0f;
        for (int i = 0; i < count; i++)
        {
            AudioClip clip = audioManager.GetVoiceClip(level, startIndex + i);
            total += (clip != null) ? clip.length : subtitleLineDelay;
        }
        return total;
    }

    /// <summary>
    /// 隐藏字幕
    /// </summary>
    protected void HideSubtitle()
    {
        if (subtitleText != null)
            subtitleText.gameObject.SetActive(false);
    }

    /// <summary>
    /// 物体渐显效果（支持 SpriteRenderer 和 CanvasGroup）
    /// </summary>
    /// <param name="obj">目标物体</param>
    /// <param name="duration">渐显持续时间</param>
    protected IEnumerator FadeInObject(GameObject obj, float duration)
    {
        if (obj == null) yield break;

        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        CanvasGroup cg = obj.GetComponent<CanvasGroup>();

        obj.SetActive(true);
        float elapsedTime = 0f;

        if (sr != null)
        {
            Color color = sr.color;
            color.a = 0f;
            sr.color = color;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float alpha = Mathf.Clamp01(elapsedTime / duration);
                sr.color = new Color(color.r, color.g, color.b, alpha);
                yield return null;
            }
            sr.color = new Color(color.r, color.g, color.b, 1f);
        }
        else if (cg != null)
        {
            cg.alpha = 0f;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                cg.alpha = Mathf.Clamp01(elapsedTime / duration);
                yield return null;
            }
            cg.alpha = 1f;
        }
    }

    /// <summary>
    /// 物体渐隐效果（支持 SpriteRenderer 和 CanvasGroup）
    /// </summary>
    /// <param name="obj">目标物体</param>
    /// <param name="duration">渐隐持续时间</param>
    protected IEnumerator FadeOutObject(GameObject obj, float duration)
    {
        if (obj == null) yield break;

        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        CanvasGroup cg = obj.GetComponent<CanvasGroup>();

        float elapsedTime = 0f;

        if (sr != null)
        {
            Color color = sr.color;
            float startAlpha = color.a;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float alpha = Mathf.Lerp(startAlpha, 0f, elapsedTime / duration);
                sr.color = new Color(color.r, color.g, color.b, alpha);
                yield return null;
            }
            sr.color = new Color(color.r, color.g, color.b, 0f);
        }
        else if (cg != null)
        {
            float startAlpha = cg.alpha;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                cg.alpha = Mathf.Lerp(startAlpha, 0f, elapsedTime / duration);
                yield return null;
            }
            cg.alpha = 0f;
        }

        obj.SetActive(false);
    }

    /// <summary>
    /// 初始化过渡视频
    /// </summary>
    protected virtual void SetupTransitionVideo()
    {
        transitionRT = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
        transitionRT.Create();

        if (transitionVideoPlayer != null)
        {
            transitionVideoPlayer.isLooping = false;
            transitionVideoPlayer.playOnAwake = false;
            transitionVideoPlayer.renderMode = VideoRenderMode.RenderTexture;
            transitionVideoPlayer.targetTexture = transitionRT;
            transitionVideoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            transitionVideoPlayer.skipOnDrop = true;
            transitionVideoPlayer.loopPointReached += OnTransitionVideoFinished;
            transitionVideoPlayer.Prepare();
            transitionVideoPlayer.prepareCompleted += OnVideoPrepared;
        }

        if (transitionRawImage != null)
        {
            transitionRawImage.gameObject.SetActive(false);
            transitionRawImage.texture = transitionRT;
            defaultRawImageMaterial = transitionRawImage.material;

            Shader shader = Resources.Load<Shader>("Shaders/BlackToTransparent");
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.SetFloat("_Threshold", threshold);
                transitionRawImage.material = mat;
            }
        }
    }

    protected virtual void OnVideoPrepared(VideoPlayer vp)
    {
        isVideoPrepared = true;
        vp.prepareCompleted -= OnVideoPrepared;
    }

    /// <summary>
    /// 播放转场视频并切换场景（子类可重写）
    /// </summary>
    protected virtual IEnumerator PlayTransitionVideo()
    {
        HideSubtitle();
        OnBeforePlayVideo(); // 子类可重写，隐藏关卡特有物体

        if (!isVideoPrepared && transitionVideoPlayer != null)
            yield return new WaitForSeconds(0.5f);

        if (transitionVideoPlayer != null && transitionRawImage != null)
        {
            transitionRawImage.gameObject.SetActive(true);

            yield return new WaitForSeconds(0.2f);

            if (transitionRawImage != null)
                transitionRawImage.material = defaultRawImageMaterial;
            transitionVideoPlayer.Play();

            float videoDuration = (float)transitionVideoPlayer.length;
            yield return new WaitForSeconds(videoDuration + 0.5f);

            if (!string.IsNullOrEmpty(nextSceneName))
                SceneManager.LoadScene(nextSceneName);
        }
        else if (!string.IsNullOrEmpty(nextSceneName))
        {
            yield return new WaitForSeconds(1f);
            SceneManager.LoadScene(nextSceneName);
        }
    }

    /// <summary>
    /// 播放视频前隐藏关卡物体（子类重写）
    /// </summary>
    protected virtual void OnBeforePlayVideo() { }

    protected virtual void OnTransitionVideoFinished(VideoPlayer vp)
    {
        vp.Stop();
        if (!string.IsNullOrEmpty(nextSceneName))
            SceneManager.LoadScene(nextSceneName);
    }

    protected virtual void OnDestroy()
    {
        if (transitionVideoPlayer != null)
        {
            transitionVideoPlayer.loopPointReached -= OnTransitionVideoFinished;
            transitionVideoPlayer.prepareCompleted -= OnVideoPrepared;
        }
        if (transitionRT != null)
        {
            transitionRT.Release();
            Destroy(transitionRT);
        }
    }
}

/// <summary>
/// 字幕和音频配对类
/// </summary>
[System.Serializable]
public class SubtitleAudioPair
{
    [TextArea]
    public string text;        // 字幕文本
    public AudioClip audioClip; // 对应的音频
    public float duration;     // 可选：手动指定时长（0表示自动从音频获取）

    public SubtitleAudioPair()
    {
        text = "";
        audioClip = null;
        duration = 0f;
    }

    public SubtitleAudioPair(string text, AudioClip audioClip, float duration = 0f)
    {
        this.text = text;
        this.audioClip = audioClip;
        this.duration = duration;
    }

}