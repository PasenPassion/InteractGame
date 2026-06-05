using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class DragDrop2D : MonoBehaviour
{
    private Camera mainCamera;
    private Vector3 offset;
    private bool isDragging = false;
    private bool isDraggable = true;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Vector3 startPosition;

    [Header("拖拽设置")]
    public float dragAlpha = 0.7f;

    string dragStartSfxName = "pop_down";   // 开始拖拽音效名称
    string dropOnZoneSfxName = "pop_up";    // 放到触发区音效名称

    // 当前悬停的触发区域（用于粒子特效）
    private DropZone2D currentHoverZone;

    void Start()
    {
        mainCamera = Camera.main;
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalColor = spriteRenderer.color;
        startPosition = transform.position;
    }

    void OnMouseDown()
    {
        if (!isDraggable) return;

        // 播放开始拖拽音效
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(dragStartSfxName);

        Vector3 mousePos = GetMouseWorldPos();
        offset = transform.position - mousePos;

        Color color = spriteRenderer.color;
        color.a = dragAlpha;
        spriteRenderer.color = color;

        isDragging = true;
    }

    void OnMouseDrag()
    {
        if (!isDraggable || !isDragging) return;

        Vector3 targetPos = GetMouseWorldPos() + offset;
        transform.position = targetPos;

        // 拖拽过程中检测悬停的触发区域
        DetectHoverZone();
    }

    void OnMouseUp()
    {
        if (!isDraggable) return;

        Color color = spriteRenderer.color;
        color.a = 1f;
        spriteRenderer.color = color;

        isDragging = false;

        // 清除悬停特效
        if (currentHoverZone != null)
        {
            currentHoverZone.SetParticleEffectVisible(false);
            currentHoverZone = null;
        }

        // 检查是否落在有效的放置区域内
        CheckDropZone();
    }

    /// <summary>
    /// 检测当前拖拽物体下方悬停的触发区域
    /// </summary>
    void DetectHoverZone()
    {
        // 使用 OverlapCircle 检测当前位置的碰撞器
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(transform.position, 0.2f);

        DropZone2D newHoverZone = null;

        foreach (Collider2D col in hitColliders)
        {
            if (col != GetComponent<Collider2D>())
            {
                DropZone2D dropZone = col.GetComponent<DropZone2D>();
                if (dropZone != null)
                {
                    newHoverZone = dropZone;
                    break;
                }
            }
        }

        // 如果悬停区域发生变化
        if (newHoverZone != currentHoverZone)
        {
            // 隐藏旧区域的粒子特效
            if (currentHoverZone != null)
            {
                currentHoverZone.SetParticleEffectVisible(false);
            }

            // 更新当前悬停区域
            currentHoverZone = newHoverZone;

            // 显示新区域的粒子特效
            if (currentHoverZone != null)
            {
                currentHoverZone.SetParticleEffectVisible(true);
            }
        }
    }

    Vector3 GetMouseWorldPos()
    {
        Vector3 mousePoint = Input.mousePosition;
        mousePoint.z = -mainCamera.transform.position.z;
        return mainCamera.ScreenToWorldPoint(mousePoint);
    }

    void CheckDropZone()
    {
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(transform.position, 0.1f);

        foreach (Collider2D col in hitColliders)
        {
            if (col != GetComponent<Collider2D>())
            {
                DropZone2D dropZone = col.GetComponent<DropZone2D>();
                if (dropZone != null)
                {
                    // 播放放到触发区音效
                    if (AudioManager.Instance != null)
                        AudioManager.Instance.PlaySFX(dropOnZoneSfxName);

                    dropZone.OnObjectDropped(this.gameObject);
                    return;
                }
            }
        }

        // 没有有效区域，回到初始位置
        ResetPosition();
    }

    public void ResetPosition()
    {
        transform.position = startPosition;
    }

    public bool IsDraggable => isDraggable;

    public void SetDraggable(bool draggable)
    {
        isDraggable = draggable;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.enabled = draggable;
    }

    void OnDestroy()
    {
        // 销毁时确保清除特效
        if (currentHoverZone != null)
        {
            currentHoverZone.SetParticleEffectVisible(false);
        }
    }
}