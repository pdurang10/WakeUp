using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;
    public GameObject panel;
    public TMP_Text textUI;

    public bool IsOpen => panel.activeSelf;

    void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    public void Show(string t)
    {
        textUI.text = t;
        panel.SetActive(true);
    }

    public void Hide()
    {
        panel.SetActive(false);
    }
}