using UnityEngine;

public class DropZone2D : MonoBehaviour
{
    public enum ZoneType
    {
        WaterBasin,     // 第一关-水盆
        SoilPot,        // 第一关-土盆
        Factory,        // 第一关-工厂
        Greenhouse,     // 第一关-大棚
        Farmer,         // 第四关-农民（接镰刀）
        RiceField,      // 第四关-稻田（接农民）
        LeftMachineArea,  // 第五关-左侧机器区域
        RightMachineArea,  // 第五关-右侧机器区域
        LeftField,      // 第二关：左边稻田
        RightField,     // 第二关：右边稻田
        RiceFieldDuck,  //第三关，被鸭子吃的稻田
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
        if(flowManager == null)
        {
            flowManager = GetComponent<GameFlowManager2D>();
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
            // 锁定一小段时间，避免刚放下就误触发「点击跳过」
            flowManager.LockSkipInput();
            flowManager.HandleDrop(droppedObject, zoneType);
        }
    }
}