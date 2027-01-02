
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class ButtonAudio : MonoBehaviour, IPointerClickHandler, ISubmitHandler
{
    private Button button;
    private int lastClick = -1;
    private static int pending = -1;
    private static int explicitFrame = -1;
    private static string cue;
    private static float nextScan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        pending = -1;
        explicitFrame = -1;
        nextScan = 0f;
        var driver = new GameObject(nameof(ButtonAudioDriver));
        DontDestroyOnLoad(driver);
        driver.AddComponent<ButtonAudioDriver>();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        Scan();
    }

    private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Scan();
    }

    private static void Scan()
    {
        foreach (Button item in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (item.gameObject.scene.isLoaded && !item.TryGetComponent<ButtonAudio>(out _))
            {
                item.gameObject.AddComponent<ButtonAudio>();
            }
        }
    }

    internal static void Tick()
    {
        if (pending >= 0 && pending <= Time.frameCount)
        {
            pending = -1;
            Audio.PlayButtonFallback(cue);
        }

        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + .2f;
            Scan();
        }
    }

    internal static void MarkExplicit()
    {
        explicitFrame = Time.frameCount;
        pending = -1;
    }

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        button.onClick.RemoveListener(Queue);
        button.onClick.AddListener(Queue);
    }

    private void OnDestroy()
    {
        if (button)
        {
            button.onClick.RemoveListener(Queue);
        }
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left && button.IsInteractable())
        {
            Queue();
        }
    }

    public void OnSubmit(BaseEventData data)
    {
        if (button.IsInteractable())
        {
            Queue();
        }
    }

    private void Queue()
    {
        int frame = Time.frameCount;
        if (lastClick == frame || explicitFrame == frame)
        {
            return;
        }

        lastClick = frame;
        pending = frame;
        cue = Classify(button);
    }

    private static string Classify(Button target)
    {
        string name = target.name.ToLowerInvariant();
        string parent = target.transform.parent ? target.transform.parent.name.ToLowerInvariant() : "";
        string methods = "";
        for (int index = 0; index < target.onClick.GetPersistentEventCount(); index++)
        {
            methods += " " + target.onClick.GetPersistentMethodName(index).ToLowerInvariant();
        }

        if (name == "no" || name.Contains("cancel") || name.Contains("close") || name.Contains("back") ||
            methods.Contains("close") || methods.Contains("cancel") || methods.Contains("onbackbutton") ||
            methods.Contains(" homebutton"))
        {
            return "button-cancel";
        }

        if (name == "yes" || name.Contains("confirm") || name.Contains("accept") || name == "connectaccount" ||
            (name.Contains("play") && !name.Contains("replay")) || name.Contains("apply") || name.Contains("purchase") ||
            name.Contains("save") || methods.Contains("confirm") || methods.Contains("startmode") ||
            methods.Contains(" nextstagebutton") || methods.Contains(" restartbutton") || methods.Contains("exitgame") ||
            parent == "combounlockedpopup")
        {
            return "button-confirm";
        }

        if (name.Contains("tab") || methods.Contains("selectmode") || methods.Contains("shopmovebutton") ||
            methods.Contains("combomovebutton") || methods.Contains("habitatmodeselectmovebutton") ||
            methods.Contains("unitinfomovebutton") || methods.Contains("mainmovebutton"))
        {
            return "button-tab";
        }

        return null;
    }
}
