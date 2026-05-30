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

    [Header("===== 第五关: 转场视频 =====")]
    public VideoPlayer transitionVideoPlayer;
    public RawImage transitionRawImage;

    [Header("===== 第五关: 粒子引导提示 =====")]
    public ParticleSystem leftHintParticles;
    public ParticleSystem rightHintParticles;
    public ParticleSystem ricePileParticles1;
    public ParticleSystem ricePileParticles2;
    [Header("===== 第五关: 背景音乐 =====")]
    public AudioSource bgmAudioSource;

    [Header("===== 第五关: 时间设置 =====")]
    public float fadeDuration = 1.5f;
    public float shakeDuration = 0.6f;
    public float shakeInterval = 0.8f;
    [Range(0, 1)]
    public float threshold = 0.1f;

    private bool stepLeftDone = false;
    private bool stepRightDone = false;

    private SpriteRenderer ricePile1SR;
    private SpriteRenderer ricePile2SR;
    private SpriteRenderer ricePile3SR;

    private Vector3[] leftMachineOrigins = new Vector3[4];
    private Vector3[] rightMachineOrigins = new Vector3[4];

    private RenderTexture transitionRT;
    private Material defaultRawImageMaterial;

    new void Start()
    {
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

        DragDrop2D drag1 = ricePile1.GetComponent<DragDrop2D>();
        if (drag1 != null)
            drag1.SetDraggable(false);

        DragDrop2D drag2 = ricePile2.GetComponent<DragDrop2D>();
        if (drag2 != null)
            drag2.SetDraggable(false);

        ShowSubtitle("你看，这就是我们刚刚在田间收割好的水稻");

        StartCoroutine(FadeInSpriteOverTime(ricePile1SR, ricePile1, fadeDuration));
        StartCoroutine(OpeningSubtitleSequence());

        ricePileParticles1.gameObject.SetActive(true);
        SetupTransitionVideo();

    }

    void SetupTransitionVideo()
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

    IEnumerator OpeningSubtitleSequence()
    {
        yield return new WaitForSeconds(subtitleLineDelay);

        StartCoroutine(ShowMultilineSubtitle(true,
            "但这里面还惨杂着石子、稻壳等杂物，无法直接食用",
            "先把它们拖到左边的四台机器里，按顺序加工吧"
        ));

        yield return new WaitForSeconds(subtitleLineDelay * 2);

        ShowSubtitle("");

        DragDrop2D drag = ricePile1.GetComponent<DragDrop2D>();
        if (drag != null)
            drag.SetDraggable(true);

        DropZone2D leftDropZone = leftzone.GetComponent<DropZone2D>();
        if (leftDropZone != null)
            leftDropZone.enabled = true;
        leftDropZone.playEffectOnHover = true; // 启用悬停特效

        DropZone2D rightDropZone = rightzone.GetComponent<DropZone2D>();
        if (rightDropZone != null)
            rightDropZone.enabled = false;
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

    IEnumerator LeftMachineSequence()
    {
        stepLeftDone = false;

        ricePile1.SetActive(false);

        if (leftHintParticles != null)
            leftHintParticles.gameObject.SetActive(false);

        Coroutine shake = StartCoroutine(LeftMachineShakeRoutine());
        Coroutine subtitle = StartCoroutine(LeftMachineSubtitleRoutine());
        yield return shake;
        yield return subtitle;

        StartCoroutine(FadeInSpriteOverTime(ricePile2SR, ricePile2, fadeDuration));

        StartCoroutine(ShowMultilineSubtitle(true,
            "我们得到了一堆干净许多的糙米，不过它们看起来还有点黄",
            "快把这些糙米送进右边的机器里，开启最终的美颜抛光工序"
        ));

        yield return new WaitForSeconds(subtitleLineDelay);

        if (rightHintParticles != null)
            rightHintParticles.gameObject.SetActive(true);
        ricePileParticles2.gameObject.SetActive(true);

        DragDrop2D drag = ricePile2.GetComponent<DragDrop2D>();
        if (drag != null)
            drag.SetDraggable(true);

        DropZone2D leftDropZone = leftzone.GetComponent<DropZone2D>();
        if (leftDropZone != null)
            leftDropZone.enabled = false;

        DropZone2D rightDropZone = rightzone.GetComponent<DropZone2D>();
        if (rightDropZone != null)
            rightDropZone.enabled = true;
        rightDropZone.playEffectOnHover = true; // 启用悬停特效

        stepLeftDone = true;
    }
    IEnumerator LeftMachineShakeRoutine()
    {
        for (int i = 0; i < 4; i++)
        {
            if (leftMachines[i] != null)
                StartCoroutine(ShakeMachine(leftMachines[i], leftMachineOrigins[i], shakeDuration));
            yield return new WaitForSeconds(shakeInterval);
        }
    }

    IEnumerator LeftMachineSubtitleRoutine()
    {
        yield return new WaitForSeconds(0.3f);
        ShowSubtitle("机器轰鸣！他们正在进行加工");
        yield return new WaitForSeconds(2f);
        ShowSubtitle("这些机器会帮助我们把米堆中的石子和谷壳等杂质过滤掉");
        yield return new WaitForSeconds(5.5f);
    }

    IEnumerator RightMachineSequence()
    {
        stepRightDone = false;

        ricePile2.SetActive(false);

        if (rightHintParticles != null)
            rightHintParticles.gameObject.SetActive(false);

        Coroutine shake = StartCoroutine(RightMachineShakeRoutine());
        Coroutine subtitle = StartCoroutine(RightMachineSubtitleRoutine());
        yield return shake;
        yield return subtitle;

        StartCoroutine(FadeInSpriteOverTime(ricePile3SR, ricePile3, fadeDuration));

        yield return new WaitForSeconds(fadeDuration + 0.3f);

        ShowSubtitle("看，一堆晶莹剔透、颗粒饱满的优质大米诞生了");

        yield return new WaitForSeconds(4f);

        if (bgmAudioSource != null)
            StartCoroutine(FadeOutBGM());

        yield return new WaitForSeconds(0.5f);

        if (transitionRawImage != null)
            transitionRawImage.gameObject.SetActive(true);

        yield return new WaitForSeconds(0.2f);

        if (transitionRawImage != null)
            transitionRawImage.material = defaultRawImageMaterial;

        if (transitionVideoPlayer != null)
            transitionVideoPlayer.Play();

        stepRightDone = true;
    }
    IEnumerator RightMachineShakeRoutine()
    {
        for (int i = 0; i < 4; i++)
        {
            if (rightMachines[i] != null)
                StartCoroutine(ShakeMachine(rightMachines[i], rightMachineOrigins[i], shakeDuration));
            yield return new WaitForSeconds(shakeInterval);
        }
    }

    IEnumerator RightMachineSubtitleRoutine()
    {
        ShowSubtitle("一起期待大米的终极华丽变身！");
        yield return new WaitForSeconds(3f);
    }

    IEnumerator ShakeMachine(GameObject machine, Vector3 originalPos, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float decay = 1f - (elapsed / duration);
            float offsetX = Mathf.Sin(elapsed * 60f) * 0.08f * decay;
            float offsetY = Mathf.Sin(elapsed * 40f) * 0.04f * decay;
            machine.transform.position = originalPos + new Vector3(offsetX, offsetY, 0);
            yield return null;
        }
        machine.transform.position = originalPos;
    }

    IEnumerator FadeOutBGM()
    {
        float startVol = bgmAudioSource != null ? bgmAudioSource.volume : 0f;
        float fadeOutDuration = 1.5f;
        float elapsed = 0f;

        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeOutDuration;
            if (bgmAudioSource != null)
                bgmAudioSource.volume = Mathf.Lerp(startVol, 0f, t);
            yield return null;
        }

        if (bgmAudioSource != null)
            bgmAudioSource.Stop();
    }

    IEnumerator FadeInSpriteOverTime(SpriteRenderer sr, GameObject targetObj, float duration)
    {
        targetObj.SetActive(true);

        Color color = sr.color;
        color.a = 0f;
        sr.color = color;

        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Clamp01(elapsedTime / duration);
            sr.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }

        sr.color = new Color(color.r, color.g, color.b, 1f);
    }

    void SetAlpha(SpriteRenderer sr, float alpha)
    {
        if (sr == null) return;
        Color c = sr.color;
        c.a = alpha;
        sr.color = c;
    }

    void ResetDraggedObject(GameObject obj)
    {
        DragDrop2D drag = obj.GetComponent<DragDrop2D>();
        if (drag != null)
            drag.ResetPosition();
    }

    void OnTransitionVideoFinished(VideoPlayer vp)
    {
        SceneManager.LoadScene("StartScene");
    }

    void OnDestroy()
    {
        if (transitionVideoPlayer != null)
            transitionVideoPlayer.loopPointReached -= OnTransitionVideoFinished;

        if (transitionRT != null)
        {
            transitionRT.Release();
            Destroy(transitionRT);
        }
    }
}
