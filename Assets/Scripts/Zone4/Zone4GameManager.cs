using System.Collections;
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class Zone4GameManager : GameFlowManager2D
{
    [Header("===== 第四关: 场景精灵 =====")]
    public GameObject background;
    public GameObject farmer;
    public GameObject sickle;
    public GameObject farmerWithSickle;

    [Header("===== 第四关: 转场视频 =====")]
    public VideoPlayer transitionVideoPlayer;
    public RawImage transitionRawImage;

    [Header("===== 第四关: 时间设置 =====")]
    public float fadeDuration = 1.5f;
    [Range(0, 1)]
    public float threshold = 0.1f;

    private bool stepSickleToFarmerDone = false;
    private bool stepToRiceFieldDone = false;

    private SpriteRenderer farmerSR;
    private SpriteRenderer sickleSR;

    private RenderTexture transitionRT;
    private Material defaultRawImageMaterial;
    private Vector3 farmerOriginalPos;
    BoxCollider2D BG;

    new void Start()
    {
        farmerOriginalPos = farmer.transform.position;

        farmerSR = farmer.GetComponent<SpriteRenderer>();
        sickleSR = sickle.GetComponent<SpriteRenderer>();

        SetAlpha(farmerSR, 0f);
        SetAlpha(sickleSR, 0f);

        farmer.SetActive(true);
        {
            sickle.SetActive(true);
            DragDrop2D drag = sickle.GetComponent<DragDrop2D>();
            drag.SetDraggable(false);
        }

        BG = background.GetComponent<BoxCollider2D>();
        BG.enabled = false;

        if (farmerWithSickle != null)
            farmerWithSickle.SetActive(false);

        if (subtitleText != null)
            subtitleText.gameObject.SetActive(false);

        ShowSubtitle("金黄饱满的稻穗已经就位，迫不及待要颗粒归仓了！");

        StartCoroutine(FadeInSpriteOverTime(farmerSR, farmer, fadeDuration));
        StartCoroutine(FadeInSpriteOverTime(sickleSR, sickle, fadeDuration));

        StartCoroutine(FirstSubtitleSequence());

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

    IEnumerator FirstSubtitleSequence()
    {
        yield return new WaitForSeconds(subtitleLineDelay);

        ShowSubtitle("田埂上的朋友需要你的帮助。把这把锋利的镰刀递给他吧！");

        DragDrop2D drag = sickle.GetComponent<DragDrop2D>();
        if (drag != null)
            drag.SetDraggable(true);
    }

    public override void HandleDrop(GameObject droppedObj, DropZone2D.ZoneType zoneType)
    {
        switch (zoneType)
        {
            case DropZone2D.ZoneType.Farmer:
                if (!stepSickleToFarmerDone && droppedObj == sickle)
                {
                    StartCoroutine(SickleToFarmerSequence());
                }
                else
                {
                    ResetDraggedObject(droppedObj);
                }
                break;

            case DropZone2D.ZoneType.RiceField:
                if (stepSickleToFarmerDone && !stepToRiceFieldDone && droppedObj == farmerWithSickle)
                {
                    StartCoroutine(FarmerToRiceFieldSequence());
                }
                else
                {
                    ResetDraggedObject(droppedObj);
                }
                break;
        }
    }

    IEnumerator SickleToFarmerSequence()
    {
        stepSickleToFarmerDone = false;

        farmer.SetActive(false);
        sickle.SetActive(false);

        if (farmerWithSickle != null)
        {
            farmerWithSickle.transform.position = farmerOriginalPos;
            farmerWithSickle.SetActive(true);

            DragDrop2D drag = farmerWithSickle.GetComponent<DragDrop2D>();
            if (drag == null)
                drag = farmerWithSickle.AddComponent<DragDrop2D>();

            Collider2D col = farmerWithSickle.GetComponent<Collider2D>();
            if (col == null)
                farmerWithSickle.AddComponent<BoxCollider2D>();

            SpriteRenderer sr = farmerWithSickle.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Color c = sr.color;
                c.a = 1f;
                sr.color = c;
            }

            drag.SetDraggable(true);
        }

        BG.enabled = true;
        ShowSubtitle("装备就绪！现在，请带领他走进这片金色稻浪，开启收获吧！");

        stepSickleToFarmerDone = true;
        yield return null;
    }

    IEnumerator FarmerToRiceFieldSequence()
    {
        stepToRiceFieldDone = false;

        farmerWithSickle.SetActive(false);

        ShowSubtitle("");

        yield return new WaitForSeconds(0.5f);

        if (transitionRawImage != null)
            transitionRawImage.gameObject.SetActive(true);

        yield return new WaitForSeconds(0.2f);

        if (transitionRawImage != null)
            transitionRawImage.material = defaultRawImageMaterial;

        if (transitionVideoPlayer != null)
            transitionVideoPlayer.Play();

        stepToRiceFieldDone = true;
    }

    void OnTransitionVideoFinished(VideoPlayer vp)
    {
        SceneManager.LoadScene("Zone5");
    }

    void ResetDraggedObject(GameObject obj)
    {
        DragDrop2D drag = obj.GetComponent<DragDrop2D>();
        if (drag != null)
            drag.ResetPosition();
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
