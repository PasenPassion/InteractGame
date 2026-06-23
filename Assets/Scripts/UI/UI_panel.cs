using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UI_panel : MonoBehaviour
{
    [Header("设置")]
    public KeyCode toggleKey = KeyCode.Escape;

    private static UI_panel instance;
    public static UI_panel Instance => instance;

    private GameObject panelRoot;
    private Button returnButton;
    private Button keepOnButton;
    private bool escEnabled = true;
    private Dictionary<DragDrop2D, bool> savedDragStates = new Dictionary<DragDrop2D, bool>();


    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        gameObject.AddComponent<CanvasScaler>();
        gameObject.AddComponent<GraphicRaycaster>();

        GameObject prefab = Resources.Load<GameObject>("Prefabs/UIpanel");
        if (prefab == null)
        {
            Debug.LogError("找不到 UIpanel prefab，请确认路径 Resources/Prefabs/UIpanel");
            return;
        }

        GameObject go = Instantiate(prefab, transform);
        go.name = "UIpanel_Instance";
        panelRoot = go;

        returnButton = panelRoot.transform.Find("ReturnButton")?.GetComponent<Button>();
        keepOnButton = panelRoot.transform.Find("KeepOnButton")?.GetComponent<Button>();

        if (returnButton != null)
            returnButton.onClick.AddListener(ReturnToStart);
        if (keepOnButton != null)
            keepOnButton.onClick.AddListener(HideUI);

        panelRoot.SetActive(false);
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        escEnabled = scene.name != "StartScene";

        if (scene.name == "StartScene")
        {
            AudioManager am = FindObjectOfType<AudioManager>();
            if (am != null && am.bgmSource != null)
                am.bgmSource.Stop();
        }
        else
        {
            AudioManager.Instance?.PlayBGM();
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey) && escEnabled)
            ToggleUI();
    }

    public void ToggleUI()
    {
        if (panelRoot == null) return;

        bool isOpen = !panelRoot.activeSelf;
        panelRoot.SetActive(isOpen);

        DragDrop2D[] draggables = FindObjectsByType<DragDrop2D>(FindObjectsSortMode.None);

        if (isOpen)
        {
            AudioManager.Instance?.PlaySFX("pop_up");
            savedDragStates.Clear();
            foreach (var d in draggables)
            {
                savedDragStates[d] = d.IsDraggable;
                d.SetDraggable(false);
            }
        }
        else
        {
            AudioManager.Instance?.PlaySFX("pop_down");
            foreach (var d in draggables)
            {
                if (savedDragStates.TryGetValue(d, out bool wasDraggable))
                    d.SetDraggable(wasDraggable);
            }
            savedDragStates.Clear();
        }
    }

    public void ShowUI()
    {
        if (panelRoot == null || panelRoot.activeSelf) return;
        ToggleUI();
    }

    public void HideUI()
    {
        if (panelRoot == null || !panelRoot.activeSelf) return;
        ToggleUI();
    }

    public void ReturnToStart()
    {   
        AudioManager.Instance?.PlaySFX("pop_up");
        panelRoot.SetActive(false);
        SceneManager.LoadScene("StartScene");
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this)
            instance = null;
    }
}
