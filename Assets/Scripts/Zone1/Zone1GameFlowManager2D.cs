using System.Collections;
using UnityEngine;
using TMPro;

public class Zone1GameFlowManager2D : GameFlowManager2D
{
    [Header("===== 第一关：可拖拽物体 =====")]
    public GameObject seed;
    public GameObject soakedSeed;
    public GameObject basin;
    public GameObject pot;
    public GameObject sproutPot;
    public GameObject seedlingPot;

    [Header("===== 第一关：叠图物体 =====")]
    public GameObject basinOverlay;
    public GameObject text48hWater;
    public GameObject potOverlay;
    public GameObject factoryOverlay;
    public GameObject factorytemperatureDisplay;
    public GameObject factoryhumidityDisplay;
    public GameObject text48hFactory;
    public GameObject greenhouseOverlay;

    [Header("===== 第一关：时间设置 =====")]
    public float waitTime = 2f;
    public float holdTime = 1f;

    // 内部状态
    private bool stepWaterDone = false;
    private bool stepSoilPotDone = false;
    private bool stepFactoryDone = false;
    private bool stepFactoryReturned = false;

    // 位置记录
    private Vector3 seedOriginalPos;
    private Vector3 soakedSeedOriginalPos;
    private Vector3 sproutPotOriginalPos;
    private Vector3 seedlingPotOriginalPos;

    // SpriteRenderer 缓存
    private SpriteRenderer text48hWaterSR;
    private SpriteRenderer text48hFactorySR;
    private SpriteRenderer factorytemperatureDisplaySR;
    private SpriteRenderer factoryhumiditySR;


    protected override void Start()
    {
        // 记录各物体的初始位置
        if (seed != null) seedOriginalPos = seed.transform.position;
        if (soakedSeed != null) soakedSeedOriginalPos = soakedSeed.transform.position;
        if (sproutPot != null) sproutPotOriginalPos = sproutPot.transform.position;
        if (seedlingPot != null) seedlingPotOriginalPos = seedlingPot.transform.position;

        // 获取 SpriteRenderer 组件并记录原始颜色
        if (text48hWater != null)
        {
            text48hWaterSR = text48hWater.GetComponent<SpriteRenderer>();
        }

        if (text48hFactory != null)
        {
            text48hFactorySR = text48hFactory.GetComponent<SpriteRenderer>();
        }

        if (factorytemperatureDisplay != null)
        {
            factorytemperatureDisplaySR = factorytemperatureDisplay.GetComponent<SpriteRenderer>();
        }

        if (factoryhumidityDisplay != null)
        {
            factoryhumiditySR = factoryhumidityDisplay.GetComponent<SpriteRenderer>();
        }

        // 初始状态：只激活种子和原始水盆/土盆
        HideAllOverlays();
        if (seed != null) seed.SetActive(true);
        SetDraggable(seed, true);

        // 确保原始水盆和土盆可见
        if (basin != null) basin.SetActive(true);
        if (pot != null) pot.SetActive(true);

        // 其他物体初始不可拖拽且隐藏
        if (soakedSeed != null) { soakedSeed.SetActive(false); SetDraggable(soakedSeed, false); }
        if (sproutPot != null) { sproutPot.SetActive(false); SetDraggable(sproutPot, false); }
        if (seedlingPot != null) { seedlingPot.SetActive(false); SetDraggable(seedlingPot, false); }

        // 初始隐藏字幕
        if (subtitleText != null) subtitleText.gameObject.SetActive(false);

        StartCoroutine(ShowMultilineSubtitleWithVoice(1, 0, true, "请把水稻种子拖到水盆里！"));

        // 确保48小时图片初始透明且隐藏
        if (text48hWaterSR != null)
        {
            Color c = text48hWaterSR.color;
            c.a = 0f;
            text48hWaterSR.color = c;
            if (text48hWater != null) text48hWater.SetActive(false);
        }

        if (text48hFactorySR != null)
        {
            Color c = text48hFactorySR.color;
            c.a = 0f;
            text48hFactorySR.color = c;
            if (text48hFactory != null) text48hFactory.SetActive(false);
        }

        if (factorytemperatureDisplaySR != null)
        {
            Color c = factorytemperatureDisplaySR.color;
            c.a = 0f;
            factorytemperatureDisplaySR.color = c;
            if (factorytemperatureDisplay != null) factorytemperatureDisplay.SetActive(false);
        }

        if (factoryhumiditySR != null)
        {
            Color c = factoryhumiditySR.color;
            c.a = 0f;
            factoryhumiditySR.color = c;
            if (factoryhumidityDisplay != null) factoryhumidityDisplay.SetActive(false);
        }

        // 初始化过渡视频（调用基类方法）
        SetupTransitionVideo();
    }

    private void HideAllOverlays()
    {
        if (basinOverlay != null) basinOverlay.SetActive(false);
        if (text48hWater != null) text48hWater.SetActive(false);
        if (potOverlay != null) potOverlay.SetActive(false);
        if (factoryOverlay != null) factoryOverlay.SetActive(false);
        if (factorytemperatureDisplay != null) factorytemperatureDisplay.SetActive(false);
        if (factoryhumidityDisplay != null) factoryhumidityDisplay.SetActive(false);
        if (text48hFactory != null) text48hFactory.SetActive(false);
        if (greenhouseOverlay != null) greenhouseOverlay.SetActive(false);
    }

    public override void HandleDrop(GameObject droppedObj, DropZone2D.ZoneType zoneType)
    {
        switch (zoneType)
        {
            case DropZone2D.ZoneType.WaterBasin:
                if (!stepWaterDone && droppedObj == seed)
                {
                    StartCoroutine(WaterBasinSequence(droppedObj));
                }
                else if (!stepWaterDone && droppedObj != seed)
                {
                    ResetDraggedObject(droppedObj);
                }
                break;

            case DropZone2D.ZoneType.SoilPot:
                if (stepWaterDone && !stepSoilPotDone && droppedObj == soakedSeed)
                {
                    StartCoroutine(SoilPotSequence(droppedObj));
                }
                else if (stepWaterDone && !stepSoilPotDone && droppedObj != soakedSeed)
                {
                    ResetDraggedObject(droppedObj);
                }
                break;

            case DropZone2D.ZoneType.Factory:
                if (stepSoilPotDone && !stepFactoryDone && droppedObj == sproutPot)
                {
                    StartCoroutine(FactorySequence(droppedObj));
                }
                else if (stepSoilPotDone && !stepFactoryDone && droppedObj != sproutPot)
                {
                    ResetDraggedObject(droppedObj);
                }
                break;

            case DropZone2D.ZoneType.Greenhouse:
                if (stepFactoryReturned && droppedObj == seedlingPot)
                {
                    StartCoroutine(GreenhouseSequence(droppedObj));
                }
                else if (stepFactoryReturned && droppedObj != seedlingPot)
                {
                    ResetDraggedObject(droppedObj);
                }
                break;

            default:
                ResetDraggedObject(droppedObj);
                break;
        }
    }

    private IEnumerator WaterBasinSequence(GameObject seedObj)
    {
        stepWaterDone = false;


        // 隐藏原始种子和原始水盆，显示带种子的水盆叠图
        if (seedObj != null) seedObj.SetActive(false);
        if (basin != null) basin.SetActive(false);
        if (basinOverlay != null) basinOverlay.SetActive(true);

        // 启动字幕（不等待）
        StartCoroutine(ShowMultilineSubtitleWithVoice(1, 1, false,
            "在播种之前需要对种子进行浸种",
            "浸种的目的是促进种子较早发芽，还可以杀死一些虫卵和病毒"
        ));

        // 先计算字幕总时长（需要提前知道）
        float subtitleTotalDuration = GetSubtitleTotalDuration(1, 1, 2); // 2行字幕
        // 播放48小时特效，但确保它的总时间 <= 字幕总时长
        float effectDuration = Mathf.Max(subtitleLineDelay * 2, subtitleTotalDuration + subtitleNextLineDelay);
        yield return StartCoroutine(Play48HourEffect(text48hWaterSR, text48hWater, effectDuration, effectDuration * 0.5f));

        // 隐藏水盆叠图，恢复原始水盆
        if (basinOverlay != null) basinOverlay.SetActive(false);
        if (basin != null) basin.SetActive(true);

        // 显示新字幕
        StartCoroutine(ShowMultilineSubtitleWithVoice(1, 3, true, "种子喝饱水啦！现在把泡好的种子拖到土盆里吧！"));

        // 显示浸水种子（可拖拽）
        if (soakedSeed != null)
        {
            soakedSeed.transform.position = soakedSeedOriginalPos;
            soakedSeed.SetActive(true);
            SetDraggable(soakedSeed, true);
        }

        stepWaterDone = true;
    }

    // 辅助方法：带回调的协程执行
    private IEnumerator RunWithCallback(IEnumerator coroutine, System.Action onComplete)
    {
        yield return StartCoroutine(coroutine);
        onComplete?.Invoke();
    }

    private IEnumerator SoilPotSequence(GameObject soakedSeedObj)
    {
        stepSoilPotDone = false;

        // 隐藏浸水种子和原始土盆，显示带种子的土盆叠图
        if (soakedSeedObj != null) soakedSeedObj.SetActive(false);
        if (pot != null) pot.SetActive(false);
        if (potOverlay != null) potOverlay.SetActive(true);

        // 分三行显示字幕
        yield return StartCoroutine(ShowMultilineSubtitleWithVoice(1, 4, false,
             "这个土盆里面装的可不是一般的土",
             "而是蚯蚓肥、发酵稻壳和黑土混合而成的育苗基质",
             "它可以为幼苗提供适宜的生长环境、营养和水分"
         ));
        yield return WaitSkippable(subtitleNextLineDelay);
        // 显示新字幕
        StartCoroutine(ShowMultilineSubtitleWithVoice(1, 7, true, "快把埋好种子的盘子拖进育苗工厂吧！"));

        // 隐藏土盆叠图，恢复原始土盆
        if (potOverlay != null) potOverlay.SetActive(false);

        // 显示发芽土盆（可拖拽）
        if (sproutPot != null)
        {
            sproutPot.transform.position = sproutPotOriginalPos;
            sproutPot.SetActive(true);
            SetDraggable(sproutPot, true);
        }

        stepSoilPotDone = true;
    }

    private IEnumerator FactorySequence(GameObject sproutPotObj)
    {
        stepFactoryDone = false;

        // 显示字幕
        StartCoroutine(ShowMultilineSubtitleWithVoice(1, 8, false,
             "恒温恒湿的育苗工厂，为秧苗提供了最理想的发芽条件",
             "每一株秧苗都长得壮实又健康"
         ));
        // 隐藏发芽土盆，显示关门的工厂叠图
        if (sproutPotObj != null) sproutPotObj.SetActive(false);
        if (pot != null) pot.SetActive(true);
        if (factoryOverlay != null) factoryOverlay.SetActive(true);

        // 先计算字幕总时长（需要提前知道）
        float subtitleTotalDuration = GetSubtitleTotalDuration(1, 8, 2); // 2行字幕
        // 播放48小时特效，但确保它的总时间 <= 字幕总时长
        float effectDuration = Mathf.Max(subtitleLineDelay * 2, subtitleTotalDuration + subtitleNextLineDelay);
        // 48小时效果和温湿度显示

        StartCoroutine(Play48HourEffect(factorytemperatureDisplaySR, factorytemperatureDisplay, effectDuration, effectDuration * 0.5f));
        StartCoroutine(Play48HourEffect(factoryhumiditySR, factoryhumidityDisplay, effectDuration, effectDuration * 0.5f));
        yield return StartCoroutine(Play48HourEffect(text48hFactorySR, text48hFactory, effectDuration, effectDuration * 0.5f));

        // 显示新字幕
        StartCoroutine(ShowMultilineSubtitleWithVoice(1, 10, true, "种子发芽了！现在把秧苗拖进大棚里吧！"));

        // 隐藏工厂叠图
        if (factoryOverlay != null) factoryOverlay.SetActive(false);

        // 稻苗土盆重新出现
        if (seedlingPot != null)
        {
            seedlingPot.transform.position = seedlingPotOriginalPos;
            seedlingPot.SetActive(true);
            SetDraggable(seedlingPot, true);
        }

        stepFactoryDone = true;
        stepFactoryReturned = true;
    }

    private IEnumerator GreenhouseSequence(GameObject seedlingPotObj)
    {
        if (seedlingPotObj != null) seedlingPotObj.SetActive(false);

        if (greenhouseOverlay != null) greenhouseOverlay.SetActive(true);

        yield return StartCoroutine(ShowMultilineSubtitleWithVoice(1, 11, true, "育秧大棚能提高育秧的成秧率，减轻水稻秧苗生产自然风险"));
        yield return WaitSkippable(subtitleNextLineDelay);

        ShowSubtitle("第一关结束");

        // 关卡结束，播放视频
        yield return StartCoroutine(PlayTransitionVideo());
    }

    private IEnumerator Play48HourEffect(SpriteRenderer sr, GameObject targetObj, float totalTime, float customHoldTime = 0f)
    {
        if (sr == null || targetObj == null) yield break;

        float fadeTime;
        float holdTimeLocal;

        if (customHoldTime > 0)
        {
            holdTimeLocal = customHoldTime;
            fadeTime = (totalTime - holdTimeLocal) / 2f;
            if (fadeTime < 0) fadeTime = 0;
        }
        else
        {
            fadeTime = totalTime / 2f;
            holdTimeLocal = 0f;
        }

        // 渐显
        if (fadeTime > 0)
        {
            yield return StartCoroutine(FadeInSpriteOverTime(sr, targetObj, fadeTime));
        }
        else
        {
            if (targetObj != null) targetObj.SetActive(true);
            Color color = sr.color;
            color.a = 1f;
            sr.color = color;
        }

        // 保持
        if (holdTimeLocal > 0)
        {
            yield return WaitSkippable(holdTimeLocal);
        }

        // 渐隐
        if (fadeTime > 0)
        {
            yield return StartCoroutine(FadeOutSpriteOverTime(sr, targetObj, fadeTime));
        }
        else
        {
            Color color = sr.color;
            color.a = 0f;
            sr.color = color;
            if (targetObj != null) targetObj.SetActive(false);
        }
    }

    private IEnumerator FadeInSpriteOverTime(SpriteRenderer sr, GameObject targetObj, float duration)
    {
        if (sr == null) yield break;

        if (targetObj != null) targetObj.SetActive(true);

        Color color = sr.color;
        color.a = 0f;
        sr.color = color;

        float elapsedTime = 0f;
        while (elapsedTime < duration && !skipRequested)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Clamp01(elapsedTime / duration);
            sr.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }

        sr.color = new Color(color.r, color.g, color.b, 1f);
    }

    private IEnumerator FadeOutSpriteOverTime(SpriteRenderer sr, GameObject targetObj, float duration)
    {
        if (sr == null) yield break;

        Color color = sr.color;
        float startAlpha = color.a;
        float elapsedTime = 0f;

        while (elapsedTime < duration && !skipRequested)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, 0f, elapsedTime / duration);
            sr.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }

        sr.color = new Color(color.r, color.g, color.b, 0f);
        if (targetObj != null) targetObj.SetActive(false);
    }
}