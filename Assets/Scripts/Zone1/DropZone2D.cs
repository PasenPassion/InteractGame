using UnityEngine;

public class DropZone2D : MonoBehaviour
{
    public enum ZoneType
    {
        WaterBasin,     // 水盆触发区
        SoilPot,        // 土盆触发区
        Factory,        // 工厂触发区
        Greenhouse      // 大棚触发区
    }

    public ZoneType zoneType;
    public GameFlowManager2D flowManager;

    [Header("粒子特效")]
    public ParticleSystem hoverEffect;      // 悬停时显示的粒子特效
    public bool playEffectOnHover = true;   // 是否启用悬停特效

    private void Start()
    {
        // 初始时隐藏粒子特效
        if (hoverEffect != null)
        {
            hoverEffect.Stop();
            // 清除残留粒子
            hoverEffect.Clear();
        }
    }

    /// <summary>
    /// 控制粒子特效的显示/隐藏
    /// </summary>
    public void SetParticleEffectVisible(bool visible)
    {
        if (!playEffectOnHover || hoverEffect == null) return;

        if (visible)
        {
            if (!hoverEffect.isPlaying)
            {
                hoverEffect.Play();
            }
        }
        else
        {
            if (hoverEffect.isPlaying)
            {
                hoverEffect.Stop();
                hoverEffect.Clear(); // 立即清除残留粒子，更干净
            }
        }
    }

    public void OnObjectDropped(GameObject droppedObject)
    {
        // 放置成功后隐藏特效
        SetParticleEffectVisible(false);

        if (flowManager != null)
        {
            flowManager.HandleDrop(droppedObject, zoneType);
        }
    }
}