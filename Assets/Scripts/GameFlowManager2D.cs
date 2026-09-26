using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 字幕数据类：管理文本内容和显示持续时间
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
    [Header("===== 通用设置 =====")]
    public TextMeshProUGUI subtitleText;         // 字幕文本
    public VideoPlayer transitionVideoPlayer;     // 转场视频播放器
    public RawImage transitionRawImage;           // 转场视频显示
    public string nextSceneName = "NextScene";    // 下一场景名称
    public float subtitleLineDelay = 2.5f;        // 字幕默认显示时间（秒，当没有音频时使用）
    public float subtitleNextLineDelay = 0.5f;        // 字幕无法切换到下一行的间隔时间

    [Header("===== 跳过设置 =====")]
    public bool allowClickToSkip = true;          // 是否允许鼠标左键点击跳过当前对话
    public float skipLockTime = 0.35f;            // 拖放落区后的防误触锁定时间（秒）

    [Header("===== 视频设置 =====")]
    public float threshold = 0.1f;                // 黑屏转透明阈值

    // 视频相关（protected 供子类使用）
    protected RenderTexture transitionRT;
    protected Material defaultRawImageMaterial;
    protected bool isVideoPrepared = false;
    protected bool isTransitionPlaying = false;

    // 跳过相关
    protected bool skipRequested = false;         // 跳过信号（置位后保持到本段对话彻底结束）
    protected bool isSkippable = false;           // 当前是否存在可跳过的对话
    private int skipRequestedFrame = -1;          // 收到跳过请求的帧号
    private float skipInputLock = 0f;             // 防误触倒计时

    // 音频管理器引用
    protected AudioManager audioManager;

    protected virtual void Start()
    {
        // 获取音频管理器实例
        audioManager = AudioManager.Instance;

        // 初始化隐藏字幕
        if (subtitleText != null)
            subtitleText.gameObject.SetActive(false);

        // 初始化转场视频
        SetupTransitionVideo();
    }

    protected virtual void Update()
    {
        if (skipInputLock > 0f)
        {
            skipInputLock -= Time.unscaledDeltaTime;
            return;
        }

        // 本段对话已彻底结束后（至少隔一帧）清除跳过信号，
        // 保证同一次点击能被所有并发的特效协程看到
        if (skipRequested && !isSkippable && Time.frameCount > skipRequestedFrame)
        {
            skipRequested = false;
        }

        if (!allowClickToSkip) return;
        if (!isSkippable || isTransitionPlaying || skipRequested) return;

        UI_panel panel = UI_panel.Instance;
        if (panel != null && panel.IsPanelOpen) return;

        if (Input.GetMouseButtonDown(0))
        {
            RequestSkip();
        }
    }

    /// <summary>
    /// 是否处于「可跳过」状态（当前有对话/语音在播，且未在播放转场视频）
    /// </summary>
    public bool CanSkip => isSkippable && !isTransitionPlaying && !skipRequested;

    /// <summary>
    /// 请求跳过当前对话：立即掐掉语音，并让所有等待与特效快进到终态
    /// </summary>
    public void RequestSkip()
    {
        if (!isSkippable || isTransitionPlaying || skipRequested) return;

        skipRequested = true;
        skipRequestedFrame = Time.frameCount;

        if (audioManager == null)
            audioManager = AudioManager.Instance;
        if (audioManager != null)
            audioManager.StopVoice();
    }

    /// <summary>
    /// 锁定跳过输入一小段时间（拖放落区后调用，避免刚放下就误触发跳过）
    /// </summary>
    public void LockSkipInput(float duration = -1f)
    {
        skipInputLock = duration > 0f ? duration : skipLockTime;
    }

    /// <summary>
    /// 可被打断的等待：收到跳过请求时立即结束
    /// </summary>
    protected IEnumerator WaitSkippable(float seconds)
    {
        if (skipRequested || seconds <= 0f) yield break;

        float elapsed = 0f;
        while (elapsed < seconds)
        {
            if (skipRequested) yield break;
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    /// <summary>
    /// 标记一段可跳过的对话开始
    /// </summary>
    protected void BeginSkippableBlock()
    {
        isSkippable = allowClickToSkip && !isTransitionPlaying;
    }

    /// <summary>
    /// 标记当前可跳过的对话结束
    /// </summary>
    protected void EndSkippableBlock()
    {
        isSkippable = false;
    }

    /// <summary>
    /// 拖放处理（由子类实现）
    /// </summary>
    public abstract void HandleDrop(GameObject droppedObj, DropZone2D.ZoneType zoneType);

    /// <summary>
    /// 设置对象的拖拽状态
    /// </summary>
    protected void SetDraggable(GameObject obj, bool draggable)
    {
        if (obj == null) return;
        DragDrop2D drag = obj.GetComponent<DragDrop2D>();
        if (drag != null)
            drag.SetDraggable(draggable);
    }

    /// <summary>
    /// 重置被拖拽对象的位置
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
        BeginSkippableBlock();

        yield return WaitSkippable(waitTime);
        EndSkippableBlock();

        HideSubtitle();
    }

    /// <summary>
    /// 显示单行字幕并等待（自动根据音频取消息时间）
    /// </summary>
    public IEnumerator ShowSubtitleAndWait(string text, AudioClip audioClip)
    {
        if (subtitleText == null) yield break;

        ShowSubtitle(text);
        BeginSkippableBlock();

        // 播放音频
        if (audioManager != null && audioClip != null)
        {
            audioManager.PlaySFX(audioClip);
            // 等待音频播放完（可被跳过打断）
            yield return WaitSkippable(audioClip.length);
        }
        else
        {
            // 没有音频时使用默认时间
            yield return WaitSkippable(subtitleLineDelay);
        }
        EndSkippableBlock();

        HideSubtitle();
    }

    /// <summary>
    /// 显示多行字幕（使用 SubtitleData 数组，每行字幕可单独设置持续时间）
    /// </summary>
    /// <param name="keepLastLine">是否保持最后一行显示（true=驻留，false=播完也等待后清除）</param>
    /// <param name="subtitles">字幕数据数组</param>
    public virtual IEnumerator ShowMultilineSubtitle(bool keepLastLine = true, params SubtitleData[] subtitles)
    {
        if (subtitleText == null) yield break;
        if (subtitles == null || subtitles.Length == 0) yield break;

        subtitleText.gameObject.SetActive(true);
        BeginSkippableBlock();

        for (int i = 0; i < subtitles.Length; i++)
        {
            if (skipRequested) break;

            subtitleText.text = subtitles[i].text;
            float duration = subtitles[i].duration > 0 ? subtitles[i].duration : subtitleLineDelay;

            bool isLastLine = (i == subtitles.Length - 1);

            if (!isLastLine)
            {
                yield return WaitSkippable(duration);
            }
            else if (isLastLine && !keepLastLine)
            {
                yield return WaitSkippable(duration);
                subtitleText.text = "";
            }
        }
        EndSkippableBlock();
    }

    /// <summary>
    /// 显示多行字幕（保留原有功能，使用统一延迟时间）
    /// </summary>
    public virtual IEnumerator ShowMultilineSubtitle(bool keepLastLine = true, params string[] lines)
    {
        if (subtitleText == null) yield break;
        if (lines == null || lines.Length == 0) yield break;

        subtitleText.gameObject.SetActive(true);
        BeginSkippableBlock();

        for (int i = 0; i < lines.Length; i++)
        {
            if (skipRequested) break;

            subtitleText.text = lines[i];
            bool isLastLine = (i == lines.Length - 1);

            if (!isLastLine)
            {
                yield return WaitSkippable(subtitleLineDelay);
            }
            else if (isLastLine && !keepLastLine)
            {
                yield return WaitSkippable(subtitleLineDelay);
                subtitleText.text = "";
            }
        }
        EndSkippableBlock();
    }

    /// <summary>
    /// 显示多行字幕（带对应音频列表，自动根据音频取消息时间）
    /// </summary>
    /// <param name="keepLastLine">是否保持最后一行显示</param>
    /// <param name="subtitleAudioPairs">字幕音频配对数组</param>
    public virtual IEnumerator ShowMultilineSubtitleWithAudio(bool keepLastLine = true, params SubtitleAudioPair[] pairs)
    {
        if (subtitleText == null) yield break;
        if (pairs == null || pairs.Length == 0) yield break;

        subtitleText.gameObject.SetActive(true);
        BeginSkippableBlock();

        for (int i = 0; i < pairs.Length; i++)
        {
            if (skipRequested) break;

            subtitleText.text = pairs[i].text;

            // 播放对应的音频并等待音频播放完
            if (audioManager != null && pairs[i].audioClip != null)
            {
                audioManager.PlaySFX(pairs[i].audioClip);
                yield return WaitSkippable(pairs[i].audioClip.length);
            }
            else
            {
                // 没有音频时使用默认时间
                float duration = pairs[i].duration > 0 ? pairs[i].duration : subtitleLineDelay;
                yield return WaitSkippable(duration);
            }

            bool isLastLine = (i == pairs.Length - 1);

            if (isLastLine && !keepLastLine)
            {
                subtitleText.text = "";
            }
        }
        EndSkippableBlock();
    }

    /// <summary>
    /// 显示多行字幕（带语音朗读，使用关卡号自动匹配对应的文本数组，自动取消息时间）
    /// 播放期间允许鼠标左键点击跳过：语音立即停止，字幕定格到最后一行引导文本，
    /// 绑定的画面特效一并快进到终态，流程立刻进入下一步交互。
    /// </summary>
    /// <param name="level">关卡编号（1-6）</param>
    /// <param name="startIndex">从第几条开始朗读</param>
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
        BeginSkippableBlock();

        int lastIndex = texts.Length - 1;
        bool skipped = false;

        for (int i = 0; i < texts.Length; i++)
        {
            if (skipRequested)
            {
                skipped = true;
                break;
            }

            subtitleText.text = texts[i];

            // 获取对应的语音片段（从 startIndex + i 开始）
            AudioClip clip = GetVoiceClip(level, startIndex + i);

            if (clip != null)
            {
                audioManager.PlayVoice(clip);
                yield return WaitSkippable(clip.length);
            }
            else
            {
                // 没有语音时使用默认时间
                yield return WaitSkippable(subtitleLineDelay);
            }

            bool isLastLine = (i == lastIndex);
            if (isLastLine && !keepLastLine)
            {
                subtitleText.text = "";
            }
        }

        if (skipped)
        {
            // 跳过后不直接清屏，而是定格到最后一行（各关卡最后一行都是下一步的引导语）
            if (keepLastLine)
                subtitleText.text = texts[lastIndex];
            else
                subtitleText.text = "";
        }
        EndSkippableBlock();
    }

    /// <summary>
    /// 获取指定关卡的语音片段（由子类重写）
    /// </summary>
    protected virtual AudioClip GetVoiceClip(int level, int index)
    {
        // 如果子类没有重写，则直接使用 AudioManager 的 GetVoiceClip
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
    /// 渐显效果（支持 SpriteRenderer 和 CanvasGroup）
    /// </summary>
    /// <param name="obj">目标对象</param>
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

            while (elapsedTime < duration && !skipRequested)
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

            while (elapsedTime < duration && !skipRequested)
            {
                elapsedTime += Time.deltaTime;
                cg.alpha = Mathf.Clamp01(elapsedTime / duration);
                yield return null;
            }
            cg.alpha = 1f;
        }
    }

    /// <summary>
    /// 渐隐效果（支持 SpriteRenderer 和 CanvasGroup）
    /// </summary>
    /// <param name="obj">目标对象</param>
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

            while (elapsedTime < duration && !skipRequested)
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

            while (elapsedTime < duration && !skipRequested)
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
    /// 初始化转场视频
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
    /// 播放转场视频并切换场景（由子类重写）
    /// </summary>
    protected virtual IEnumerator PlayTransitionVideo()
    {
        // 转场视频期间禁止跳过
        isTransitionPlaying = true;
        isSkippable = false;
        skipRequested = false;

        HideSubtitle();
        OnBeforePlayVideo(); // 调用子类重写的关卡逻辑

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

            isTransitionPlaying = false;

            if (!string.IsNullOrEmpty(nextSceneName))
                SceneManager.LoadScene(nextSceneName);
        }
        else if (!string.IsNullOrEmpty(nextSceneName))
        {
            yield return new WaitForSeconds(1f);
            isTransitionPlaying = false;
            SceneManager.LoadScene(nextSceneName);
        }
    }

    /// <summary>
    /// 在播放视频前执行关卡逻辑（由子类重写）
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
/// 字幕音频配对类
/// </summary>
[System.Serializable]
public class SubtitleAudioPair
{
    [TextArea]
    public string text;        // 字幕文本
    public AudioClip audioClip; // 对应的音频
    public float duration;     // 可选字段，指定时间（0 表示自动根据音频获取）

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
