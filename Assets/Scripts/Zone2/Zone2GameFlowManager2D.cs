using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class Zone2GameFlowManager2D : GameFlowManager2D
{
    [Header("===== 第二关：可拖拽物体 =====")]
    public GameObject riceSeedling1;
    public GameObject riceSeedling2;

    [Header("===== 第二关：叠图物体 =====")]
    public GameObject leftFieldOverlay;
    public GameObject rightFieldOverlay;
    public GameObject fullFieldOverlay;

    [Header("===== 第二关：时间设置 =====")]
    public float seedlingFadeInDuration = 1.5f;

    // 第二关内部状态
    private bool leftFieldPlanted = false;
    private bool rightFieldPlanted = false;
    private bool initialSubtitleDone = false;

    private bool seedling1Used = false;
    private bool seedling2Used = false;

    private Vector3 riceSeedling1OriginalPos;
    private Vector3 riceSeedling2OriginalPos;

    protected override void Start()
    {
        // 调用基类初始化视频和字幕
        base.Start();

        // 然后覆盖第二关特有的初始状态
        // 先隐藏基类可能显示的东西（如果需要）
        if (subtitleText != null) subtitleText.gameObject.SetActive(false);

        // 记录初始位置
        if (riceSeedling1 != null)
            riceSeedling1OriginalPos = riceSeedling1.transform.position;
        if (riceSeedling2 != null)
            riceSeedling2OriginalPos = riceSeedling2.transform.position;

        // 初始状态：隐藏所有叠图
        if (leftFieldOverlay != null) leftFieldOverlay.SetActive(false);
        if (rightFieldOverlay != null) rightFieldOverlay.SetActive(false);
        if (fullFieldOverlay != null) fullFieldOverlay.SetActive(false);

        // 初始隐藏秧苗（等字幕播放完后渐显）
        if (riceSeedling1 != null)
        {
            riceSeedling1.SetActive(false);
            SetDraggable(riceSeedling1, false);
        }
        if (riceSeedling2 != null)
        {
            riceSeedling2.SetActive(false);
            SetDraggable(riceSeedling2, false);
        }

        // 开始第二关的初始字幕流程
        StartCoroutine(Level2InitialSequence());
    }

    IEnumerator Level2InitialSequence()
    {
        yield return StartCoroutine(ShowSubtitleAndWait("面前这块空置的水田像一面镜子，正等着你为它播种", subtitleLineDelay));

        yield return StartCoroutine(FadeInBothSeedlings());

        yield return StartCoroutine(ShowSubtitleAndWait("请选择一株秧苗插下去吧，见证生命如何铺满大地", subtitleLineDelay));

        SetDraggable(riceSeedling1, true);
        SetDraggable(riceSeedling2, true);
        initialSubtitleDone = true;
    }

    /// <summary>
    /// 两株秧苗同时渐显（使用基类 FadeInObject）
    /// </summary>
    IEnumerator FadeInBothSeedlings()
    {
        Coroutine fade1 = null;
        Coroutine fade2 = null;

        if (riceSeedling1 != null)
        {
            riceSeedling1.SetActive(true);
            fade1 = StartCoroutine(FadeInObject(riceSeedling1, seedlingFadeInDuration));
        }
        if (riceSeedling2 != null)
        {
            riceSeedling2.SetActive(true);
            fade2 = StartCoroutine(FadeInObject(riceSeedling2, seedlingFadeInDuration));
        }

        if (fade1 != null) yield return fade1;
        if (fade2 != null) yield return fade2;
    }

    public override void HandleDrop(GameObject droppedObj, DropZone2D.ZoneType zoneType)
    {
        if (!initialSubtitleDone) return;

        bool isValidSeedling = false;
        if (droppedObj == riceSeedling1 && !seedling1Used)
            isValidSeedling = true;
        else if (droppedObj == riceSeedling2 && !seedling2Used)
            isValidSeedling = true;

        if (!isValidSeedling)
        {
            ResetDraggedObject(droppedObj);
            return;
        }

        switch (zoneType)
        {
            case DropZone2D.ZoneType.LeftField:
                if (!leftFieldPlanted)
                {
                    StartCoroutine(LeftFieldSequence(droppedObj));
                }
                else
                {
                    ResetDraggedObject(droppedObj);
                }
                break;

            case DropZone2D.ZoneType.RightField:
                if (leftFieldPlanted && !rightFieldPlanted)
                {
                    StartCoroutine(RightFieldSequence(droppedObj));
                }
                else if (!leftFieldPlanted)
                {
                    ShowSubtitle("请先从左边开始插秧吧！");
                    ResetDraggedObject(droppedObj);
                }
                else
                {
                    ResetDraggedObject(droppedObj);
                }
                break;

            default:
                ResetDraggedObject(droppedObj);
                break;
        }
    }

    IEnumerator LeftFieldSequence(GameObject seedlingObj)
    {
        // 记录被使用的秧苗
        if (seedlingObj == riceSeedling1)
            seedling1Used = true;
        else if (seedlingObj == riceSeedling2)
            seedling2Used = true;

        // 隐藏被拖拽的秧苗
        seedlingObj.SetActive(false);
        SetDraggable(seedlingObj, false);

        // 禁用剩下那株秧苗的交互（如果还存在且未被使用）
        DisableRemainingSeedlingDrag();

        // 显示左半边稻田插满的叠图
        if (leftFieldOverlay != null) leftFieldOverlay.SetActive(true);

        // 显示字幕（此时另一株秧苗不可拖拽）
        yield return StartCoroutine(ShowMultilineSubtitle(false,
            "左半边的稻田瞬间被绿色覆盖",
            "再接再厉，让剩下的半块水田也充满生机！"));

        // 字幕显示完，恢复剩下那株秧苗的交互
        EnableRemainingSeedlingDrag();

        leftFieldPlanted = true;
    }

    IEnumerator RightFieldSequence(GameObject seedlingObj)
    {
        // 记录被使用的秧苗
        if (seedlingObj == riceSeedling1)
            seedling1Used = true;
        else if (seedlingObj == riceSeedling2)
            seedling2Used = true;

        // 隐藏被拖拽的秧苗
        seedlingObj.SetActive(false);
        SetDraggable(seedlingObj, false);

        // 禁用剩下那株秧苗的交互（如果还存在且未被使用）
        DisableRemainingSeedlingDrag();

        // 显示右半边稻田插满的叠图
        if (rightFieldOverlay != null) rightFieldOverlay.SetActive(true);
        if (fullFieldOverlay != null) fullFieldOverlay.SetActive(true);

        // 显示字幕（此时另一株秧苗不可拖拽）
        yield return StartCoroutine(ShowSubtitleAndWait("整个田野都披上了翠绿的新装，稻浪轻摇，满眼都是希望", subtitleLineDelay));

        // 播放视频前显示新字幕
        yield return StartCoroutine(ShowSubtitleAndWait("然而……阳光和雨露滋养着稻苗，也唤醒了不速之客", subtitleLineDelay));

        // 注意：这里是最后一株，不需要恢复交互，直接播放视频
        yield return StartCoroutine(PlayTransitionVideo());
        rightFieldPlanted = true;
    }

    /// <summary>
    /// 禁用剩下那株未被使用的秧苗的拖拽
    /// </summary>
    private void DisableRemainingSeedlingDrag()
    {
        if (!seedling1Used && riceSeedling1 != null && riceSeedling1.activeSelf)
        {
            SetDraggable(riceSeedling1, false);
        }
        if (!seedling2Used && riceSeedling2 != null && riceSeedling2.activeSelf)
        {
            SetDraggable(riceSeedling2, false);
        }
    }

    /// <summary>
    /// 恢复剩下那株未被使用的秧苗的拖拽
    /// </summary>
    private void EnableRemainingSeedlingDrag()
    {
        if (!seedling1Used && riceSeedling1 != null && riceSeedling1.activeSelf)
        {
            SetDraggable(riceSeedling1, true);
        }
        if (!seedling2Used && riceSeedling2 != null && riceSeedling2.activeSelf)
        {
            SetDraggable(riceSeedling2, true);
        }
    }

    public override void ShowSubtitle(string text)
    {
        if (subtitleText != null)
        {
            subtitleText.text = text;
            subtitleText.gameObject.SetActive(true);
            StartCoroutine(ClearSubtitleAfterDelay(3f));
        }
    }

    IEnumerator ClearSubtitleAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
    }
}