using System.Collections;
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class Zone5GameManager : GameFlowManager2D
{
    [Header("===== 第五关: 场景精灵 =====")]
    public GameObject background;
    public GameObject ricePile1;
    public GameObject ricePile2;
    public GameObject ricePile3;
    public GameObject leftzone;
    public GameObject rightzone;

    [Header("===== 第五关: 左侧机器 (1-4) =====")]
    public GameObject[] leftMachines = new GameObject[4];

    [Header("===== 第五关: 右侧机器 (5-8) =====")]
    public GameObject[] rightMachines = new GameObject[4];

    [Header("===== 第五关: 粒子引导提示 =====")]
    public ParticleSystem leftHintParticles;
    public ParticleSystem rightHintParticles;
    public ParticleSystem ricePileParticles1;
    public ParticleSystem ricePileParticles2;


    [Header("===== 第五关: 时间设置 =====")]
    public float fadeDuration = 1.5f;
    public float shakeDuration = 0.6f;
    public float shakeInterval = 0.8f;

    [Header("===== 第五关: 机器发光效果 =====")]
    public Color glowColor = new Color(1f, 0.8f, 0.2f, 1f);
    [Range(0f, 2f)]
    public float glowIntensity = 0.6f;
    public float glowPulseSpeed = 8f;
    public Material glowMaterial;

    private bool stepLeftDone = false;
    private bool stepRightDone = false;

    private SpriteRenderer ricePile1SR;
    private SpriteRenderer ricePile2SR;
    private SpriteRenderer ricePile3SR;

    private Vector3[] leftMachineOrigins = new Vector3[4];
    private Vector3[] rightMachineOrigins = new Vector3[4];

    protected override void Start()
    {
        // 初始化视频
        SetupTransitionVideo();

        ricePile1SR = ricePile1.GetComponent<SpriteRenderer>();
        ricePile2SR = ricePile2.GetComponent<SpriteRenderer>();
        ricePile3SR = ricePile3.GetComponent<SpriteRenderer>();

        ricePile2.SetActive(false);
        ricePile3.SetActive(false);

        SetAlpha(ricePile1SR, 0f);
        ricePile1.SetActive(true);

        for (int i = 0; i < 4; i++)
        {
            if (leftMachines[i] != null)
                leftMachineOrigins[i] = leftMachines[i].transform.position;
            if (rightMachines[i] != null)
                rightMachineOrigins[i] = rightMachines[i].transform.position;
        }

        if (subtitleText != null)
            subtitleText.gameObject.SetActive(false);

        SetDraggable(ricePile1, false);
        SetDraggable(ricePile2, false);

        StartCoroutine(ShowMultilineSubtitleWithVoice(5, 0, false, "你看，这就是我们刚刚在田间收割好的水稻"));

        StartCoroutine(FadeInObject(ricePile1, fadeDuration));
        StartCoroutine(OpeningSubtitleSequence());

        if (ricePileParticles1 != null)
            ricePileParticles1.gameObject.SetActive(true);
    }

    private IEnumerator OpeningSubtitleSequence()
    {
        // 先计算字幕总时长（需要提前知道）
        float subtitleTotalDuration = GetSubtitleTotalDuration(5, 0, 1);
        // 播放48小时特效，但确保它的总时间 <= 字幕总时长
        float effectDuration = Mathf.Max(subtitleLineDelay, subtitleTotalDuration + subtitleNextLineDelay);
        yield return WaitSkippable(effectDuration);

        yield return StartCoroutine(ShowMultilineSubtitleWithVoice(5, 1, true,
            "但这里面还惨杂着石子、稻壳等杂物，无法直接食用",
            "先把它们拖到左边的四台机器里，按顺序加工吧"
        ));

        SetDraggable(ricePile1, true);

        if (leftzone != null)
        {
            DropZone2D leftDropZone = leftzone.GetComponent<DropZone2D>();
            if (leftDropZone != null)
            {
                leftDropZone.enabled = true;
                leftDropZone.playEffectOnHover = true;
            }
        }

        if (rightzone != null)
        {
            DropZone2D rightDropZone = rightzone.GetComponent<DropZone2D>();
            if (rightDropZone != null)
                rightDropZone.enabled = false;
        }
    }

    public override void HandleDrop(GameObject droppedObj, DropZone2D.ZoneType zoneType)
    {
        switch (zoneType)
        {
            case DropZone2D.ZoneType.LeftMachineArea:
                if (!stepLeftDone && droppedObj == ricePile1)
                    StartCoroutine(LeftMachineSequence());
                else
                    ResetDraggedObject(droppedObj);
                break;

            case DropZone2D.ZoneType.RightMachineArea:
                if (stepLeftDone && !stepRightDone && droppedObj == ricePile2)
                    StartCoroutine(RightMachineSequence());
                else
                    ResetDraggedObject(droppedObj);
                break;

            default:
                ResetDraggedObject(droppedObj);
                break;
        }
    }

    private IEnumerator LeftMachineSequence()
    {
        stepLeftDone = false;

        ricePile1.SetActive(false);

        if (leftHintParticles != null)
            leftHintParticles.gameObject.SetActive(false);

        Coroutine shake = StartCoroutine(LeftMachineShakeRoutine());
        Coroutine subtitle = StartCoroutine(LeftMachineSubtitleRoutine());
        yield return shake;
        yield return subtitle;

        StartCoroutine(FadeInObject(ricePile2, fadeDuration));

        yield return StartCoroutine(ShowMultilineSubtitleWithVoice(5, 5, true,
            "我们得到了一堆干净许多的糙米，不过它们看起来还有点黄",
            "快把这些糙米送进右边的机器里，开启最终的加工工序"
        ));


        if (rightHintParticles != null)
            rightHintParticles.gameObject.SetActive(true);
        if (ricePileParticles2 != null)
            ricePileParticles2.gameObject.SetActive(true);

        SetDraggable(ricePile2, true);

        if (leftzone != null)
        {
            DropZone2D leftDropZone = leftzone.GetComponent<DropZone2D>();
            if (leftDropZone != null)
                leftDropZone.enabled = false;
        }

        if (rightzone != null)
        {
            DropZone2D rightDropZone = rightzone.GetComponent<DropZone2D>();
            if (rightDropZone != null)
            {
                rightDropZone.enabled = true;
                rightDropZone.playEffectOnHover = true;
            }
        }

        stepLeftDone = true;
    }

    private IEnumerator LeftMachineShakeRoutine()
    {
        for (int i = 0; i < 4; i++)
        {
            // 已被跳过：直接结束，不再启动后续机器的晃动动画
            if (skipRequested) yield break;

            if (leftMachines[i] != null)
                StartCoroutine(ShakeMachine(leftMachines[i], leftMachineOrigins[i], shakeDuration));
            yield return WaitSkippable(shakeInterval);
        }
    }

    private IEnumerator LeftMachineSubtitleRoutine()
    {
        yield return new WaitForSeconds(0.3f);
        if (skipRequested) yield break;

        StartCoroutine(ShowMultilineSubtitleWithVoice(5, 3, false, "机器轰鸣！他们正在进行加工"));
        // 先计算字幕总时长
        float subtitleTotalDuration = GetSubtitleTotalDuration(5, 3, 1);
        float effectDuration = Mathf.Max(subtitleLineDelay, subtitleTotalDuration + subtitleNextLineDelay);
        yield return WaitSkippable(effectDuration);

        // 已被跳过：不再朗读第二段解说
        if (skipRequested) yield break;

        StartCoroutine(ShowMultilineSubtitleWithVoice(5, 4, false, "这些机器会帮助我们把米堆中的石子和谷壳等杂质过滤掉"));
        // 先计算字幕总时长
        subtitleTotalDuration = GetSubtitleTotalDuration(5, 4, 1);
        effectDuration = Mathf.Max(subtitleLineDelay, subtitleTotalDuration + subtitleNextLineDelay);
        yield return WaitSkippable(effectDuration);
    }

    private IEnumerator RightMachineSequence()
    {
        stepRightDone = false;

        ricePile2.SetActive(false);

        if (rightHintParticles != null)
            rightHintParticles.gameObject.SetActive(false);

        Coroutine shake = StartCoroutine(RightMachineShakeRoutine());
        Coroutine subtitle = StartCoroutine(RightMachineSubtitleRoutine());
        yield return shake;
        yield return subtitle;

        yield return StartCoroutine(FadeInObject(ricePile3, fadeDuration));


        StartCoroutine(ShowMultilineSubtitleWithVoice(5, 8, false, "看，一堆晶莹剔透、颗粒饱满的优质大米诞生了"));

        // 先计算字幕总时长
        float subtitleTotalDuration = GetSubtitleTotalDuration(5, 8, 1);
        float effectDuration = Mathf.Max(subtitleLineDelay, subtitleTotalDuration + subtitleNextLineDelay);
        yield return WaitSkippable(effectDuration);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBGMAndDestroy();
        }

        yield return new WaitForSeconds(0.5f);

        // 播放转场视频
        yield return StartCoroutine(PlayTransitionVideo());
        stepRightDone = true;
    }

    override protected IEnumerator PlayTransitionVideo()
    {
        // 转场视频期间禁止跳过
        isTransitionPlaying = true;
        isSkippable = false;
        skipRequested = false;

        AudioManager.Instance.StopBGMAndDestroy();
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
        yield return null;
    }

    private IEnumerator RightMachineShakeRoutine()
    {
        for (int i = 0; i < 4; i++)
        {
            // 已被跳过：直接结束，不再启动后续机器的晃动动画
            if (skipRequested) yield break;

            if (rightMachines[i] != null)
                StartCoroutine(ShakeMachine(rightMachines[i], rightMachineOrigins[i], shakeDuration));
            yield return WaitSkippable(shakeInterval);
        }
    }

    private IEnumerator RightMachineSubtitleRoutine()
    {
        StartCoroutine(ShowMultilineSubtitleWithVoice(5, 7, false, "一起期待大米的终极华丽变身！"));
        // 先计算字幕总时长
        float subtitleTotalDuration = GetSubtitleTotalDuration(5, 7, 1);
        float effectDuration = Mathf.Max(subtitleLineDelay, subtitleTotalDuration + subtitleNextLineDelay);
        yield return WaitSkippable(effectDuration);
    }

    private IEnumerator ShakeMachine(GameObject machine, Vector3 originalPos, float duration)
    {
        MachineGlowEffect glowEffect = machine.GetComponent<MachineGlowEffect>();
        if (glowEffect == null)
        {
            glowEffect = machine.AddComponent<MachineGlowEffect>();
            glowEffect.glowColor = this.glowColor;
            glowEffect.glowIntensity = this.glowIntensity;
            glowEffect.glowPulseSpeed = this.glowPulseSpeed;   
            glowEffect.glowMaterial = this.glowMaterial;
        }

        SpriteRenderer sr = machine.GetComponent<SpriteRenderer>();
        Color originalColor = sr != null ? sr.color : Color.white;

        glowEffect.PlayGlow();

        float elapsed = 0f;
        while (elapsed < duration && !skipRequested)
        {
            elapsed += Time.deltaTime;
            float decay = 1f - (elapsed / duration);
            float offsetX = Mathf.Sin(elapsed * 60f) * 0.08f * decay;
            float offsetY = Mathf.Sin(elapsed * 40f) * 0.04f * decay;
            machine.transform.position = originalPos + new Vector3(offsetX, offsetY, 0);

            float pulse = (Mathf.Sin(elapsed * glowPulseSpeed) + 1f) * 0.5f;
            float intensity = pulse * glowIntensity * decay;
            glowEffect.SetGlow(intensity);

            yield return null;
        }

        machine.transform.position = originalPos;
        glowEffect.ResetGlow();
        glowEffect.StopGlow();
    }


    private void SetAlpha(SpriteRenderer sr, float alpha)
    {
        if (sr == null) return;
        Color c = sr.color;
        c.a = alpha;
        sr.color = c;
    }
}