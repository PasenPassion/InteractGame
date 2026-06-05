using UnityEngine;

public class UIToggleButton : MonoBehaviour
{
    public void ToggleUI()
    {
        if (UI_panel.Instance != null)
            UI_panel.Instance.ToggleUI();
    }
}
