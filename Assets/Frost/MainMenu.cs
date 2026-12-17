using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenu : MonoBehaviour
{
    [SerializeField] GameObject mainPanel, settingsPanel;
    [SerializeField] Button settingsButton;
    [SerializeField] Slider volume, speed;
    [SerializeField] Text volumeValue, speedValue, notice;
    bool loading;

    void Start()
    {
        mainPanel.SetActive(true);
        settingsPanel.SetActive(false);
        volume.value=PlayerPrefs.GetFloat("Valley.Volume",AudioListener.volume);
        speed.value=PlayerPrefs.GetFloat("Valley.Pan",speed.value);
        volume.onValueChanged.AddListener(UpdateVolume);
        speed.onValueChanged.AddListener(UpdateSpeed);
        UpdateVolume(volume.value);
        UpdateSpeed(speed.value);
        notice.text="";
    }

    void UpdateVolume(float value)
    {
        AudioListener.volume=value;
        volumeValue.text=$"{value*100:0}%";
    }

    void UpdateSpeed(float value) => speedValue.text=$"{value:0}";

    void Update()
    {
        if(settingsPanel.activeSelf && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Back();
    }

    public void ShowSettings()
    {
        notice.text="";
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(volume.gameObject);
    }

    public void Back()
    {
        PlayerPrefs.SetFloat("Valley.Pan",speed.value);
        PlayerPrefs.SetFloat("Valley.Volume",volume.value);
        PlayerPrefs.Save();
        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
    }

    public void NewGame() => EnterValley(null);

    public void LoadGame()
    {
        if(!File.Exists(GameSave.Slot)) { notice.text="Сохранений пока нет. В игре нажмите F5."; return; }
        GameSave data;
        try { data=GameSave.Read(GameSave.Slot); }
        catch(System.Exception ex) { notice.text="Не удалось прочитать сохранение"; Debug.LogWarning(ex.Message); return; }
        EnterValley(data);
    }

    void EnterValley(GameSave data)
    {
        if(loading) return;
        loading=true;
        GameSave.Pending=data;
        notice.text="Загрузка…";
        SceneManager.LoadSceneAsync("WinterValley",LoadSceneMode.Single);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
}
