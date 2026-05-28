using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using System.Collections;

public class StartSceneController : MonoBehaviour
{
    [Header("--- 视频引用 ---")]
    public VideoPlayer introVideoPlayer;
    public VideoPlayer transitionVideoPlayer;

    [Header("--- 音频引用 ---")]
    public AudioSource bgmAudioSource;

    [Header("--- UI（透明视频用）---")]
    public RawImage transitionRawImage;

    [Header("--- 可点击物体 ---")]
    public Button buttonStartGame;

    [Header("--- 参数 ---")]
    public float fadeOutDuration = 1.5f;
    [Range(0, 1)]
    public float threshold = 0.1f;

    private bool isGameStarting = false;
    private RenderTexture transitionRT;
    private Material defaultRawImageMaterial;

    void Awake()
    {
        transitionRT = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
        transitionRT.Create();
    }

    void Start()
    {
        // 片头动画循环播放
        if (introVideoPlayer != null)
        {
            introVideoPlayer.isLooping = true;
            introVideoPlayer.playOnAwake = false;
            introVideoPlayer.renderMode = VideoRenderMode.CameraFarPlane;
            introVideoPlayer.targetCameraAlpha = 1f;
            introVideoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            introVideoPlayer.skipOnDrop = true;
            introVideoPlayer.Prepare();
            introVideoPlayer.Play();
        }
        else
        {
            Debug.LogError("introVideoPlayer 未绑定！请将 IntroVideo 的 VideoPlayer 拖入 Inspector。");
        }

        // 背景音乐循环播放
        if (bgmAudioSource != null)
        {
            bgmAudioSource.loop = true;
            bgmAudioSource.playOnAwake = true;
            bgmAudioSource.Play();
        }

        // 过渡透明视频设置
        if (transitionVideoPlayer != null)
        {
            transitionVideoPlayer.isLooping = false;
            transitionVideoPlayer.playOnAwake = false;
            transitionVideoPlayer.renderMode = VideoRenderMode.RenderTexture;
            transitionVideoPlayer.targetTexture = transitionRT;
            transitionVideoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            transitionVideoPlayer.skipOnDrop = true;
            transitionVideoPlayer.loopPointReached += OnTransitionVideoFinished;
            transitionVideoPlayer.Prepare();
        }

        // RawImage 绑定 RenderTexture + 黑色变透明材质
        if (transitionRawImage != null)
        {
            transitionRawImage.gameObject.SetActive(false);
            transitionRawImage.texture = transitionRT;

            defaultRawImageMaterial = transitionRawImage.material;

            Shader shader = Resources.Load<Shader>("Shaders/BlackToTransparent");
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.SetFloat("_Threshold", threshold);
                transitionRawImage.material = mat;
            }
            else
            {
                Debug.LogError("找不到 Shader 'BlackToTransparent'，请确认 Resources/Shaders/BlackToTransparent.shader 已导入。");
            }
        }
    }

    public void StartGame()
    {
        if (isGameStarting) return;
        isGameStarting = true;

        buttonStartGame.gameObject.SetActive(false);

        // 立即盖上去播放透明视频
        if (transitionRawImage != null)
            transitionRawImage.gameObject.SetActive(true);

        if (transitionVideoPlayer != null)
            transitionVideoPlayer.Play();

        // 背景音乐逐渐减小
        StartCoroutine(FadeOutBGM());

        // 1 秒后恢复 RawImage 默认材质
        StartCoroutine(RestoreRawImageMaterialAfterDelay(1f));
    }

    IEnumerator RestoreRawImageMaterialAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (transitionRawImage != null)
            transitionRawImage.material = defaultRawImageMaterial;
    }

    IEnumerator FadeOutBGM()
    {
        float startVol = bgmAudioSource != null ? bgmAudioSource.volume : 0f;

        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeOutDuration;

            if (bgmAudioSource != null)
                bgmAudioSource.volume = Mathf.Lerp(startVol, 0f, t);

            yield return null;
        }

        if (bgmAudioSource != null) bgmAudioSource.Stop();
    }

    void OnTransitionVideoFinished(VideoPlayer vp)
    {
        SceneManager.LoadScene("Zone1");
    }

    void OnDestroy()
    {
        if (transitionRT != null)
        {
            transitionRT.Release();
            Destroy(transitionRT);
        }
        if (transitionVideoPlayer != null)
            transitionVideoPlayer.loopPointReached -= OnTransitionVideoFinished;
    }
}
