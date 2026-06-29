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

    [Header("===== 第四关: 时间设置 =====")]
    public float fadeDuration = 1.5f;

    private bool stepSickleToFarmerDone = false;
    private bool stepToRiceFieldDone = false;

    private SpriteRenderer farmerSR;
    private SpriteRenderer sickleSR;
    private Vector3 farmerOriginalPos;
    private BoxCollider2D BG;

    protected override void Start()
    {
        // 不调用 base.Start()，因为第四关有独立的初始化逻辑
        // 但需要初始化视频相关
        SetupTransitionVideo();

        farmerOriginalPos = farmer.transform.position;

        farmerSR = farmer.GetComponent<SpriteRenderer>();
        sickleSR = sickle.GetComponent<SpriteRenderer>();

        SetAlpha(farmerSR, 0f);
        SetAlpha(sickleSR, 0f);

        farmer.SetActive(true);
        sickle.SetActive(true);
        SetDraggable(sickle, false);

        BG = background.GetComponent<BoxCollider2D>();
        BG.enabled = false;

        if (farmerWithSickle != null)
            farmerWithSickle.SetActive(false);

        if (subtitleText != null)
            subtitleText.gameObject.SetActive(false);

        StartCoroutine(FadeInObject(farmer, fadeDuration));
        StartCoroutine(FadeInObject(sickle, fadeDuration));

        StartCoroutine(FirstSubtitleSequence());
    }

    private IEnumerator FirstSubtitleSequence()
    {
        yield return StartCoroutine(ShowMultilineSubtitleWithVoice(4, 0, true, "金黄饱满的稻穗已经就位，迫不及待要颗粒归仓了！"));
        yield return StartCoroutine(ShowMultilineSubtitleWithVoice(4, 1, false, "田埂上的朋友需要你的帮助。把这把锋利的镰刀递给他吧！"));

        SetDraggable(sickle, true);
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

    private IEnumerator SickleToFarmerSequence()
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
        StartCoroutine(ShowMultilineSubtitleWithVoice(4, 2, false, "装备就绪！现在，请带领他走进这片金色稻浪，开启收获吧！"));

        stepSickleToFarmerDone = true;
        yield return null;
    }

    private IEnumerator FarmerToRiceFieldSequence()
    {
        stepToRiceFieldDone = false;

        farmerWithSickle.SetActive(false);

        HideSubtitle();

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

    private void SetAlpha(SpriteRenderer sr, float alpha)
    {
        if (sr == null) return;
        Color c = sr.color;
        c.a = alpha;
        sr.color = c;
    }
}