using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteStretch : MonoBehaviour
{
    void Start()
    {
        // 1. 获取屏幕的宽高比
        float screenAspect = (float)Screen.width / Screen.height;

        // 2. 获取正交相机的实际世界高度和宽度
        Camera cam = Camera.main;
        float targetHeight = cam.orthographicSize * 2f;
        float targetWidth = targetHeight * screenAspect;

        // 3. 获取精灵的原始世界尺寸
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        float spriteWidth = sr.sprite.bounds.size.x;
        float spriteHeight = sr.sprite.bounds.size.y;

        // 4. 分别计算宽度和高度方向上的独立缩放比例
        float scaleX = targetWidth / spriteWidth;
        float scaleY = targetHeight / spriteHeight;

        // 5. 应用非等比缩放
        transform.localScale = new Vector3(scaleX, scaleY, 1);
        transform.position = new Vector3(0, 0, transform.position.z);
    }
}