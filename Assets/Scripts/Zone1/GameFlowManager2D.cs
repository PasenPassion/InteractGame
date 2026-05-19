using System.Collections;
using UnityEngine;
using TMPro;  // 引入 TextMeshPro 命名空间

public class GameFlowManager2D : MonoBehaviour
{
    [Header("===== 可拖拽物体 =====")]
    public GameObject seed;                 // 原始种子
    public GameObject soakedSeed;           // 浸水种子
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

    [Header("===== 时间设置 =====")]
    public float waitTime = 2f;             // 48小时等待时间
    public float fadeDuration = 0.5f;       // 渐隐渐显持续时间（秒）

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

        // 初始状态：只激活种子
        HideAllOverlays();
        seed.SetActive(true);
        SetDraggable(seed, true);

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

    public void HandleDrop(GameObject droppedObj, DropZone2D.ZoneType zoneType)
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
        ShowSubtitle("在播种之前需要对种子进行浸种，浸种的目的是促进种子较早发芽，还可以杀死一些虫卵和病毒。");

        // 隐藏原始种子，显示带种子的水盆叠图
        seedObj.SetActive(false);
        if (basinOverlay != null) basinOverlay.SetActive(true);

        // 渐显显示"48小时后"
        if (text48hWaterSR != null && text48hWater != null)
        {
            yield return StartCoroutine(FadeInSprite(text48hWaterSR, text48hWater));
        }

        yield return new WaitForSeconds(waitTime);

        // 渐隐隐藏"48小时后"
        if (text48hWaterSR != null && text48hWater != null)
        {
            yield return StartCoroutine(FadeOutSprite(text48hWaterSR, text48hWater));
        }

        // 隐藏水盆叠图
        if (basinOverlay != null) basinOverlay.SetActive(false);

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

        // 显示字幕
        ShowSubtitle("土壤给了种子温暖的家和营养。");

        // 隐藏浸水种子，显示带种子的土盆叠图
        soakedSeedObj.SetActive(false);
        if (potOverlay != null) potOverlay.SetActive(true);

        yield return new WaitForSeconds(waitTime);

        // 显示新字幕
        ShowSubtitle("快把埋好种子的土盆拖进育苗工厂吧！");
        // 隐藏土盆叠图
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
        ShowSubtitle("恒温恒湿的育苗工厂，为秧苗提供了最理想的发芽条件，每一株秧苗都长得结实又健康。");

        // 隐藏发芽土盆，显示关门的工厂叠图
        sproutPotObj.SetActive(false);
        if (factoryOverlay != null) factoryOverlay.SetActive(true);

        // 渐显显示"48小时后"
        if (text48hFactorySR != null && text48hFactory != null)
        {
            yield return StartCoroutine(FadeInSprite(text48hFactorySR, text48hFactory));
        }

        yield return new WaitForSeconds(waitTime);

        // 渐隐隐藏"48小时后"
        if (text48hFactorySR != null && text48hFactory != null)
        {
            yield return StartCoroutine(FadeOutSprite(text48hFactorySR, text48hFactory));
        }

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

        ShowSubtitle("育秧大棚能提高育秧的成秧率，减轻水稻秧苗生产自然风险。");

        yield return new WaitForSeconds(waitTime);

        ShowSubtitle("第一关结束");
        // 这里可以触发关卡结束事件
    }

    /// <summary>
    /// SpriteRenderer 渐显效果（从透明到不透明）
    /// </summary>
    private IEnumerator FadeInSprite(SpriteRenderer sr, GameObject targetObj)
    {
        // 确保物体激活
        targetObj.SetActive(true);

        // 获取当前颜色并设置为完全透明
        Color color = sr.color;
        color.a = 0f;
        sr.color = color;

        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Clamp01(elapsedTime / fadeDuration);
            sr.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }

        // 确保最终完全不透明
        sr.color = new Color(color.r, color.g, color.b, 1f);
    }

    /// <summary>
    /// SpriteRenderer 渐隐效果（从不透明到透明）
    /// </summary>
    private IEnumerator FadeOutSprite(SpriteRenderer sr, GameObject targetObj)
    {
        Color color = sr.color;
        float startAlpha = color.a;
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, 0f, elapsedTime / fadeDuration);
            sr.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }

        // 确保最终完全透明
        sr.color = new Color(color.r, color.g, color.b, 0f);
        targetObj.SetActive(false);
    }

    /// <summary>
    /// 显示字幕（支持多行，自动处理换行）
    /// </summary>
    void ShowSubtitle(string text)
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