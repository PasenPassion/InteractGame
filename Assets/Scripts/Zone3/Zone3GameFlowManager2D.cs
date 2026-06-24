using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Zone3GameFlowManager2D : GameFlowManager2D
{
    [Header("===== 第三关：可拖拽物体（鸭子）=====")]
    public GameObject whiteDuck;      // 白鸭（错误选项）
    public GameObject yellowDuck;     // 黄鸭（错误选项）
    public GameObject spottedDuck;    // 麻鸭（正确选项）

    [Header("===== 第三关：触发区 =====")]
    public DropZone2D riceFieldZone;   // 稻田触发区

    [Header("===== 第三关：错误反馈图片 =====")]
    public GameObject whiteDuckFeedback;   // 白鸭错误反馈图片
    public GameObject yellowDuckFeedback;  // 黄鸭错误反馈图片

    [Header("===== 第三关：时间设置 =====")]
    public float feedbackDuration = 2f;     // 错误反馈显示时间
    public float fadeInDuration = 1.5f;     // 鸭子渐显时间
    public float feedbackFadeDuration = 0.5f; // 反馈图片渐隐时间
    public float feedbackFadeInDuration = 0.5f; // 反馈图片渐显时间

    // 内部状态
    private bool levelCompleted = false;     // 关卡是否已完成
    private bool initialSubtitleDone = false; // 初始字幕是否完成
    private bool isFeedbackActive = false;   // 是否正在播放反馈（防止多个反馈同时触发）

    protected override void Start()
    {
        // 调用基类初始化视频
        base.Start();

        // 初始隐藏错误反馈图片
        if (whiteDuckFeedback != null) whiteDuckFeedback.SetActive(false);
        if (yellowDuckFeedback != null) yellowDuckFeedback.SetActive(false);

        // 所有鸭子初始隐藏，等渐显
        if (whiteDuck != null)
        {
            whiteDuck.SetActive(false);
            SetDraggable(whiteDuck, false);
        }
        if (yellowDuck != null)
        {
            yellowDuck.SetActive(false);
            SetDraggable(yellowDuck, false);
        }
        if (spottedDuck != null)
        {
            spottedDuck.SetActive(false);
            SetDraggable(spottedDuck, false);
        }

        // 初始隐藏字幕
        if (subtitleText != null) subtitleText.gameObject.SetActive(false);

        // 开始第三关的初始字幕流程
        StartCoroutine(Level3InitialSequence());
    }

    /// <summary>
    /// 第三关初始字幕流程（鸭子渐显 -> 字幕）
    /// </summary>
    IEnumerator Level3InitialSequence()
    {
        // 三只鸭子同时渐显
        yield return StartCoroutine(FadeInAllDucks());

        // 使用多行字幕，最后一行显示完后消失
        yield return StartCoroutine(ShowMultilineSubtitleWithVoice(3, 0, false,
            "三只不同的小鸭子正在田埂上待命",
            "但是，只有一只是真正的“农田卫士”",
            "睁大眼睛，找出那个能干的小家伙，把它拖进稻田吧！"
        ));

        // 字幕播放完毕，让所有鸭子可拖拽
        SetDraggable(whiteDuck, true);
        SetDraggable(yellowDuck, true);
        SetDraggable(spottedDuck, true);

        initialSubtitleDone = true;
    }

    /// <summary>
    /// 三只鸭子同时渐显（使用基类 FadeInObject）
    /// </summary>
    IEnumerator FadeInAllDucks()
    {
        Coroutine fade1 = null;
        Coroutine fade2 = null;
        Coroutine fade3 = null;

        if (whiteDuck != null)
        {
            whiteDuck.SetActive(true);
            fade1 = StartCoroutine(FadeInObject(whiteDuck, fadeInDuration));
        }
        if (yellowDuck != null)
        {
            yellowDuck.SetActive(true);
            fade2 = StartCoroutine(FadeInObject(yellowDuck, fadeInDuration));
        }
        if (spottedDuck != null)
        {
            spottedDuck.SetActive(true);
            fade3 = StartCoroutine(FadeInObject(spottedDuck, fadeInDuration));
        }

        if (fade1 != null) yield return fade1;
        if (fade2 != null) yield return fade2;
        if (fade3 != null) yield return fade3;
    }

    /// <summary>
    /// 禁用所有鸭子的拖拽交互
    /// </summary>
    private void DisableAllDucksDrag()
    {
        if (whiteDuck != null) SetDraggable(whiteDuck, false);
        if (yellowDuck != null) SetDraggable(yellowDuck, false);
        if (spottedDuck != null) SetDraggable(spottedDuck, false);
    }

    /// <summary>
    /// 启用所有未被使用的鸭子的拖拽交互
    /// </summary>
    private void EnableRemainingDucksDrag()
    {
        // 只启用仍然激活的鸭子（未被消失的）
        if (whiteDuck != null && whiteDuck.activeSelf) SetDraggable(whiteDuck, true);
        if (yellowDuck != null && yellowDuck.activeSelf) SetDraggable(yellowDuck, true);
        if (spottedDuck != null && spottedDuck.activeSelf) SetDraggable(spottedDuck, true);
    }

    public override void HandleDrop(GameObject droppedObj, DropZone2D.ZoneType zoneType)
    {
        // 只处理稻田触发区
        if (zoneType != DropZone2D.ZoneType.RiceFieldDuck) return;
        if (levelCompleted) return;
        if (!initialSubtitleDone) return;
        if (isFeedbackActive) return; // 反馈期间不处理新的拖拽

        // 白鸭（错误选项）
        if (droppedObj == whiteDuck)
        {
            StartCoroutine(WrongDuckSequence(droppedObj, whiteDuckFeedback, "白鸭"));
        }
        // 黄鸭（错误选项）
        else if (droppedObj == yellowDuck)
        {
            StartCoroutine(WrongDuckSequence(droppedObj, yellowDuckFeedback, "黄鸭"));
        }
        // 麻鸭（正确选项）
        else if (droppedObj == spottedDuck)
        {
            StartCoroutine(CorrectDuckSequence(droppedObj));
        }
        else
        {
            ResetDraggedObject(droppedObj);
        }
    }

    /// <summary>
    /// 错误鸭子序列（显示反馈图片 + 鸭子和图片一起渐隐消失）
    /// </summary>
    IEnumerator WrongDuckSequence(GameObject duck, GameObject feedback, string duckType)
    {
        isFeedbackActive = true;

        // 禁用所有鸭子的拖拽（反馈期间不可交互）
        DisableAllDucksDrag();

        // 禁用该鸭子的拖拽并隐藏
        SetDraggable(duck, false);

        // 显示对应的错误反馈图片（使用基类渐显方法）
        if (feedback != null)
        {
            feedback.SetActive(true);
            yield return StartCoroutine(FadeInObject(feedback, feedbackFadeInDuration));
        }

        // 获取对应索引的语音
        int index = duckType == "白鸭" ? 3 : 4;
        AudioClip clip = GetVoiceClip(3, index);

        if (clip != null)
        {
            audioManager.PlaySFX(clip);
        }
        // 等待反馈显示时间
        yield return new WaitForSeconds(clip.length);

        // 鸭子和反馈图片一起渐隐（使用基类渐隐方法）
        StartCoroutine(FadeOutObject(duck, feedbackFadeDuration));
        if (feedback != null)
            yield return StartCoroutine(FadeOutObject(feedback, feedbackFadeDuration));

        // 反馈结束，恢复剩余鸭子的拖拽交互
        EnableRemainingDucksDrag();
        isFeedbackActive = false;
    }

    /// <summary>
    /// 正确鸭子序列
    /// </summary>
    IEnumerator CorrectDuckSequence(GameObject duck)
    {
        isFeedbackActive = true;
        levelCompleted = true;

        // 禁用所有鸭子的拖拽
        DisableAllDucksDrag();

        // 隐藏正确鸭子
        if (spottedDuck != null)
        {
            SetDraggable(spottedDuck, false);
            spottedDuck.SetActive(false);
        }

        // 同时隐藏其他鸭子
        if (whiteDuck != null)
        {
            SetDraggable(whiteDuck, false);
            whiteDuck.SetActive(false);
        }
        if (yellowDuck != null)
        {
            SetDraggable(yellowDuck, false);
            yellowDuck.SetActive(false);
        }

        // 开始播放转场视频
        StartCoroutine(PlayTransitionVideo());

        // 边播视频边显示字幕
        yield return StartCoroutine(ShowMultilineSubtitleWithVoice(3, 5, false, 
            "没错，就是它！麻鸭不但消除了杂草害虫，鸭粪还能滋养土地",
            "在麻鸭的巡守下，稻田安稳地走过了抽穗扬花，终于满目金黄"));
    }
}