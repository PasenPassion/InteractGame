using System.Collections;
using UnityEngine;
using TMPro;  // 引入 TextMeshPro 命名空间

public class GameFlowManager2D : MonoBehaviour
{
    [Header("===== 可拖拽物体 =====")]
    public GameObject seed;                 // 原始种子
    public GameObject soakedSeed;           // 浸水种子
    public GameObject basin;                // 原始水盆
    public GameObject pot;                  // 原始土盆
    public GameObject sproutPot;            // 发芽/稻苗的土盆
    public GameObject seedlingPot;          // 稻苗土盆（工厂返还后）

    [Header("===== 叠图物体（变化形态）=====")]
    public GameObject basinOverlay;         // 带种子的水盆（叠在原水盆位置）
    public GameObject text48hWater;         // 水盆上方的"48小时后"文字/图片（SpriteRenderer）
    public GameObject potOverlay;           // 带种子的土盆（叠图）
    public GameObject factoryOverlay;       // 关门的工厂（叠图）
    public GameObject text48hFactory;       // 工厂上方的"48小时后"文字（SpriteRenderer）
    public GameObject greenhouseOverlay;    // "大棚育苗中（10天）"文字/图片

    [Header("===== 字幕 =====")]
    public TextMeshProUGUI subtitleText;    // TMP 字幕组件（放在 Canvas 下）

    //// 添加一个协程引用，以便精确控制
    //private Coroutine currentSubtitleCoroutine = null;

    [Header("===== 时间设置 =====")]
    public float waitTime = 2f;             // 48小时等待时间（渐显+保持+渐隐的总时间）
    public float holdTime = 1f;             // 完全显示后的保持时间（默认设为0，如果需要完全显示一段时间可以调整）
    public float subtitleLineDelay = 2.5f;  // 每行字幕显示的时间

    // 内部状态
    private bool stepWaterDone = false;
    private bool stepSoilPotDone = false;
    private bool stepFactoryDone = false;
    private bool stepFactoryReturned = false;

    // 位置记录（用于重置拖拽）
    private Vector3 seedOriginalPos;
    private Vector3 soakedSeedOriginalPos;
    private Vector3 sproutPotOriginalPos;
    private Vector3 seedlingPotOriginalPos;

    // SpriteRenderer 缓存
    private SpriteRenderer text48hWaterSR;
    private SpriteRenderer text48hFactorySR;

    // 原始颜色缓存
    private Color originalWaterColor;
    private Color originalFactoryColor;

    void Start()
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
            if (text48hWaterSR != null) originalWaterColor = text48hWaterSR.color;
        }

        if (text48hFactory != null)
        {
            text48hFactorySR = text48hFactory.GetComponent<SpriteRenderer>();
            if (text48hFactorySR != null) originalFactoryColor = text48hFactorySR.color;
        }

        // 初始状态：只激活种子和原始水盆/土盆
        HideAllOverlays();
        seed.SetActive(true);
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
        ShowSubtitle("请把水稻种子拖到水盆里！");

        // 确保48小时图片初始透明且隐藏
        if (text48hWaterSR != null)
        {
            Color c = text48hWaterSR.color;
            c.a = 0f;
            text48hWaterSR.color = c;
            text48hWater.SetActive(false);
        }

        if (text48hFactorySR != null)
        {
            Color c = text48hFactorySR.color;
            c.a = 0f;
            text48hFactorySR.color = c;
            text48hFactory.SetActive(false);
        }
    }

    void HideAllOverlays()
    {
        if (basinOverlay != null) basinOverlay.SetActive(false);
        if (text48hWater != null) text48hWater.SetActive(false);
        if (potOverlay != null) potOverlay.SetActive(false);
        if (factoryOverlay != null) factoryOverlay.SetActive(false);
        if (text48hFactory != null) text48hFactory.SetActive(false);
        if (greenhouseOverlay != null) greenhouseOverlay.SetActive(false);
    }

    void SetDraggable(GameObject obj, bool draggable)
    {
        if (obj == null) return;
        DragDrop2D drag = obj.GetComponent<DragDrop2D>();
        if (drag != null)
            drag.SetDraggable(draggable);
    }

    public virtual void HandleDrop(GameObject droppedObj, DropZone2D.ZoneType zoneType)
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

    void ResetDraggedObject(GameObject obj)
    {
        DragDrop2D drag = obj.GetComponent<DragDrop2D>();
        if (drag != null)
            drag.ResetPosition();
    }

    // 1. 种子放入水盆
    IEnumerator WaterBasinSequence(GameObject seedObj)
    {
        stepWaterDone = false;

        // 显示字幕
        StartCoroutine(ShowMultilineSubtitle(true,
            "在播种之前需要对种子进行浸种",
            "浸种的目的是促进种子较早发芽，还可以杀死一些虫卵和病毒"
        ));

        // 隐藏原始种子和原始水盆，显示带种子的水盆叠图
        seedObj.SetActive(false);
        if (basin != null) basin.SetActive(false);           // 隐藏原始水盆
        if (basinOverlay != null) basinOverlay.SetActive(true);

        // 48小时效果：渐显 + 保持 + 渐隐，总时间等于 waitTime
        yield return StartCoroutine(Play48HourEffect(text48hWaterSR, text48hWater, subtitleLineDelay * 2, subtitleLineDelay));

        // 隐藏水盆叠图，恢复原始水盆
        if (basinOverlay != null) basinOverlay.SetActive(false);
        if (basin != null) basin.SetActive(true);            // 恢复原始水盆

        // 显示新字幕
        ShowSubtitle("种子喝饱水啦！现在把泡好的种子拖到土盆里吧！");

        // 显示浸水种子（可拖拽）
        if (soakedSeed != null)
        {
            soakedSeed.transform.position = soakedSeedOriginalPos;
            soakedSeed.SetActive(true);
            SetDraggable(soakedSeed, true);
        }

        stepWaterDone = true;
    }

    // 2. 浸水种子放入土盆
    IEnumerator SoilPotSequence(GameObject soakedSeedObj)
    {
        stepSoilPotDone = false;

        // 隐藏浸水种子和原始土盆，显示带种子的土盆叠图
        soakedSeedObj.SetActive(false);
        if (pot != null) pot.SetActive(false);               // 隐藏原始土盆
        if (potOverlay != null) potOverlay.SetActive(true);

        // 分三行显示字幕
        yield return StartCoroutine(ShowMultilineSubtitle(false,
             "这个土盆里面装的可不是一般的土",
             "而是蚯蚓肥、木耳菌和黑土混合而成的育苗基质",
             "它可以为幼苗提供适宜的生长环境、营养和水分"
         ));

        // 显示新字幕
        ShowSubtitle("快把埋好种子的盘子拖进育苗工厂吧！");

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

    // 3. 稻苗土盆放入工厂
    IEnumerator FactorySequence(GameObject sproutPotObj)
    {
        stepFactoryDone = false;

        // 显示字幕
        StartCoroutine(ShowMultilineSubtitle(true,
             "恒温恒湿的育苗工厂，为秧苗提供了最理想的发芽条件",
             "每一株秧苗都长得结实又健康"
         ));
        // 隐藏发芽土盆，显示关门的工厂叠图
        sproutPotObj.SetActive(false);
        if (pot != null) pot.SetActive(true);                // 恢复原始土盆
        if (factoryOverlay != null) factoryOverlay.SetActive(true);

        // 48小时效果：渐显 + 保持 + 渐隐，总时间等于 waitTime
        yield return StartCoroutine(Play48HourEffect(text48hFactorySR, text48hFactory, subtitleLineDelay * 2, subtitleLineDelay));

        // 显示新字幕
        ShowSubtitle("种子发芽了！现在把秧苗拖进大棚里吧！");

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

    // 4. 放入大棚
    IEnumerator GreenhouseSequence(GameObject seedlingPotObj)
    {
        seedlingPotObj.SetActive(false);

        if (greenhouseOverlay != null) greenhouseOverlay.SetActive(true);

        ShowSubtitle("育秧大棚能提高育秧的成秧率，减轻水稻秧苗生产自然风险");

        yield return new WaitForSeconds(waitTime);

        ShowSubtitle("第一关结束");
        // 这里可以触发关卡结束事件
    }

    /// <summary>
    /// 播放48小时效果：渐显 + 保持 + 渐隐
    /// </summary>
    /// <param name="sr">SpriteRenderer组件</param>
    /// <param name="targetObj">目标物体</param>
    /// <param name="totalTime">总时间（渐显+保持+渐隐）</param>
    /// <param name="customHoldTime">自定义保持时间（如果为0，则渐显和渐隐各占一半）</param>
    private IEnumerator Play48HourEffect(SpriteRenderer sr, GameObject targetObj, float totalTime, float customHoldTime = 0f)
    {
        if (sr == null || targetObj == null) yield break;

        // 计算各阶段时间
        float fadeTime;      // 渐显/渐隐时间
        float holdTimeLocal; // 保持时间

        if (customHoldTime > 0)
        {
            // 如果指定了保持时间，则使用指定的保持时间
            holdTimeLocal = customHoldTime;
            fadeTime = (totalTime - holdTimeLocal) / 2f;
            if (fadeTime < 0) fadeTime = 0;
        }
        else
        {
            // 默认：渐显和渐隐各占一半时间，保持时间为0
            fadeTime = totalTime / 2f;
            holdTimeLocal = 0f;
        }

        // 1. 渐显
        if (fadeTime > 0)
        {
            yield return StartCoroutine(FadeInSpriteOverTime(sr, targetObj, fadeTime));
        }
        else
        {
            // 如果渐显时间为0，直接显示
            targetObj.SetActive(true);
            Color color = sr.color;
            color.a = 1f;
            sr.color = color;
        }

        // 2. 保持显示
        if (holdTimeLocal > 0)
        {
            yield return new WaitForSeconds(holdTimeLocal);
        }

        // 3. 渐隐
        if (fadeTime > 0)
        {
            yield return StartCoroutine(FadeOutSpriteOverTime(sr, targetObj, fadeTime));
        }
        else
        {
            // 如果渐隐时间为0，直接隐藏
            Color color = sr.color;
            color.a = 0f;
            sr.color = color;
            targetObj.SetActive(false);
        }
    }

    /// <summary>
    /// SpriteRenderer 渐显效果（指定持续时间）
    /// </summary>
    private IEnumerator FadeInSpriteOverTime(SpriteRenderer sr, GameObject targetObj, float duration)
    {
        // 确保物体激活
        targetObj.SetActive(true);

        // 获取当前颜色并设置为完全透明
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

        // 确保最终完全不透明
        sr.color = new Color(color.r, color.g, color.b, 1f);
    }

    /// <summary>
    /// SpriteRenderer 渐隐效果（指定持续时间）
    /// </summary>
    private IEnumerator FadeOutSpriteOverTime(SpriteRenderer sr, GameObject targetObj, float duration)
    {
        Color color = sr.color;
        float startAlpha = color.a;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, 0f, elapsedTime / duration);
            sr.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }

        // 确保最终完全透明
        sr.color = new Color(color.r, color.g, color.b, 0f);
        targetObj.SetActive(false);
    }

    /// <summary>
    /// 显示多行字幕（支持任意行数）
    /// </summary>
    /// <param name="keepLastLine">是否保持最后一行显示（true=常驻，false=最后一行也等待后清空）</param>
    /// <param name="lines">要显示的文本行数组</param>
    public IEnumerator ShowMultilineSubtitle(bool keepLastLine = true, params string[] lines)
    {
        if (subtitleText == null) yield break;
        if (lines == null || lines.Length == 0) yield break;

        subtitleText.gameObject.SetActive(true);

        for (int i = 0; i < lines.Length; i++)
        {
            subtitleText.text = lines[i];

            // 判断是否需要等待
            bool isLastLine = (i == lines.Length - 1);

            if (!isLastLine)
            {
                // 不是最后一行，总是等待
                yield return new WaitForSeconds(subtitleLineDelay);
            }
            else if (isLastLine && !keepLastLine)
            {
                // 是最后一行，但不需要常驻，也等待后清空
                yield return new WaitForSeconds(subtitleLineDelay);
                subtitleText.text = ""; // 清空字幕
            }
            // 如果 isLastLine && keepLastLine == true，则什么都不做，保持显示
        }
    }

    /// <summary>
    /// 显示字幕
    /// </summary>
    public virtual void ShowSubtitle(string text)
    {
        if (subtitleText != null)
        {
            subtitleText.text = text;
            subtitleText.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning("subtitleText 未设置！");
        }
    }

    void HideSubtitle()
    {
        if (subtitleText != null)
        {
            subtitleText.gameObject.SetActive(false);
        }
    }
}