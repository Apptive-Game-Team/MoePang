using System;
using _01.Scripts._00.Manager;
using _01.Scripts._08.Utility;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class LobbyTabs : MonoBehaviour
{
    [Serializable]
    public sealed class Page
    {
        public SceneType sceneType;
        public CanvasGroup content;
        public RectTransform background;
        public TutorialManager tutorial;
        public Button button;
        public RectTransform icon;
        [NonSerialized] public Vector2 iconBaseSize;
        public GameObject[] modals;
    }

    private const float SlideDuration = 0.22f;
    private const float SelectedIconScale = 1.08f;
    private const SceneType Home = SceneType.Main;
    private static readonly SceneType[] TabTypes =
    {
        SceneType.UnitInfo, SceneType.Shop, Home, SceneType.Combo, SceneType.HabitatModeSelect
    };

    private static LobbyTabs instance;
    private static SceneType initialTab = Home;
    private static SceneType detailReturn = Home;
    private static string initialDialogueKey;

    [SerializeField] private Page[] pages;
    [SerializeField] private CommonCanvasManager common;
    [SerializeField] private Button options;

    private int current;
    private int slideFrom;
    private int slideTo = -1;
    private int slideDirection;
    private float slideElapsed;
    private string slideDialogueKey;
    private int queuedTab = -1;
    private string queuedDialogueKey;
    private Button comboButton;
    private Button habitatButton;
    private bool started;

    public static void RememberDetailOrigin(string sceneName)
    {
        if (sceneName == SceneInfo.GetSceneName(SceneType.UnitDescription) && instance != null)
        {
            detailReturn = instance.pages[instance.current].sceneType;
        }
    }

    public static bool TryRoute(string sceneName, string dialogueKey)
    {
        foreach (SceneType sceneType in TabTypes)
        {
            if (sceneName != SceneInfo.GetSceneName(sceneType))
            {
                continue;
            }

            if (instance != null)
            {
                instance.Request(instance.IndexOf(sceneType), dialogueKey);
                return true;
            }

            if (sceneType == Home)
            {
                if (string.IsNullOrWhiteSpace(dialogueKey) &&
                    SceneManager.GetActiveScene().name == SceneInfo.GetSceneName(SceneType.UnitDescription))
                {
                    initialTab = detailReturn;
                }

                return false;
            }

            initialTab = sceneType;
            initialDialogueKey = dialogueKey;
            SceneFade.Load(SceneInfo.GetSceneName(Home), onFailed: ClearInitialTab);
            return true;
        }

        return false;
    }

    private static void ClearInitialTab()
    {
        initialTab = Home;
        initialDialogueKey = null;
    }

    private void Awake()
    {
        instance = this;
        current = IndexOf(Home);
        comboButton = pages[IndexOf(SceneType.Combo)].button;
        habitatButton = pages[IndexOf(SceneType.HabitatModeSelect)].button;

        foreach (Page page in pages)
        {
            page.iconBaseSize = page.icon.sizeDelta;
        }
    }

    private void Start()
    {
        int entry = IndexOf(initialTab);
        string dialogueKey = initialDialogueKey;
        ClearInitialTab();
        current = IsUnlocked(entry) ? entry : IndexOf(Home);

        for (int index = 0; index < pages.Length; index++)
        {
            SetOffset(pages[index], 0f);
            SetInput(pages[index], index == current);
            SetVisible(pages[index], index == current);
        }

        started = true;
        UpdateSelection(current);
        ShowCurrentTab(dialogueKey);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Update()
    {
        comboButton.interactable = common.CanOpenCombo;
        habitatButton.interactable = common.CanOpenHabitatMode;

        if (slideTo >= 0)
        {
            AdvanceSlide();
        }
    }

    private int IndexOf(SceneType type)
    {
        return Array.FindIndex(pages, page => page.sceneType == type);
    }

    private bool IsUnlocked(int index)
    {
        return pages[index].sceneType switch
        {
            SceneType.Combo => common.CanOpenCombo,
            SceneType.HabitatModeSelect => common.CanOpenHabitatMode,
            _ => true
        };
    }

    private bool HasModal()
    {
        if (!options.interactable)
        {
            return true;
        }

        foreach (GameObject modal in pages[current].modals)
        {
            if (modal != null && modal.activeInHierarchy)
            {
                return true;
            }
        }

        return false;
    }

    private void Request(int index, string dialogueKey)
    {
        if (!started || index < 0 || !IsUnlocked(index) || SceneFade.IsTransitioning ||
            (string.IsNullOrWhiteSpace(dialogueKey) && HasModal()))
        {
            return;
        }

        if (slideTo >= 0)
        {
            queuedTab = index;
            queuedDialogueKey = dialogueKey;
            return;
        }

        if (index == current)
        {
            return;
        }

        Page previous = pages[current];
        if (previous.tutorial != null)
        {
            previous.tutorial.gameObject.SetActive(false);
        }

        slideDirection = Math.Sign(index - current);
        slideFrom = index - slideDirection;
        slideTo = index;
        slideElapsed = 0f;
        slideDialogueKey = dialogueKey;
        if (slideFrom != current)
        {
            SetVisible(previous, false);
        }

        Page outgoing = pages[slideFrom];
        Page incoming = pages[slideTo];
        SetInput(outgoing, false);
        SetInput(incoming, false);
        SetOffset(outgoing, 0f);
        SetOffset(incoming, slideDirection);
        SetVisible(outgoing, true);
        SetVisible(incoming, true);
        UpdateSelection(slideTo);
    }

    private void AdvanceSlide()
    {
        slideElapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(slideElapsed / SlideDuration);
        float remaining = 1f - progress;
        float eased = 1f - remaining * remaining * remaining;
        Page outgoing = pages[slideFrom];
        SetOffset(outgoing, -slideDirection * eased);
        SetOffset(pages[slideTo], slideDirection * (1f - eased));

        if (progress < 1f)
        {
            return;
        }

        SetVisible(outgoing, false);
        SetOffset(outgoing, 0f);
        current = slideTo;
        slideTo = -1;

        int next = queuedTab;
        string nextKey = queuedDialogueKey;
        queuedTab = -1;
        queuedDialogueKey = null;

        string dialogueKey = slideDialogueKey;
        slideDialogueKey = null;
        if (next >= 0 && next != current)
        {
            Request(next, nextKey);
            if (slideTo >= 0)
            {
                return;
            }
        }

        ShowCurrentTab(dialogueKey);
    }

    private void UpdateSelection(int selected)
    {
        for (int index = 0; index < pages.Length; index++)
        {
            Page page = pages[index];
            float scale = index == selected ? SelectedIconScale : 1f;
            page.icon.sizeDelta = page.iconBaseSize * scale;
        }
    }

    private void ShowCurrentTab(string dialogueKey)
    {
        SetInput(pages[current], true);
        Page selected = pages[current];
        if (selected.tutorial != null)
        {
            selected.tutorial.EnterLobbyPage(dialogueKey);
        }

        if (SoundManager.Instance == null)
        {
            return;
        }

        if (selected.sceneType == SceneType.HabitatModeSelect)
        {
            SoundManager.Instance.PlayHabitatModeSelectBGM();
        }
        else
        {
            SoundManager.Instance.PlayTitleAndLobbyBGM();
        }
    }

    private void SetOffset(Page page, float fraction)
    {
        var offset = new Vector2(fraction * ((RectTransform)transform).rect.width, 0f);
        ((RectTransform)page.content.transform).anchoredPosition = offset;
        page.background.anchoredPosition = offset;
    }

    private static void SetInput(Page page, bool allowed)
    {
        page.content.interactable = allowed;
        page.content.blocksRaycasts = allowed;
    }

    private static void SetVisible(Page page, bool visible)
    {
        page.background.gameObject.SetActive(visible);
        page.content.gameObject.SetActive(visible);
    }
}
