using _01.Scripts._00.Manager;
using _01.Scripts._08.Utility;
using _01.Scripts._12.Backend;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class OptionWindow : MonoBehaviour
{
    private const string LanguageCodeKey = "LanguageCode";

    [Header("Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider SFXSlider;
    
    [Header("Language")]
    [SerializeField] private TMP_Dropdown languageDropdown;
    [SerializeField] public Button optionButton;//이 창을 생성하는 버튼을 생성 시 연결해줘야함

    [Header("Login & Logout")] 
    [SerializeField] private Button logoutButton;
    [SerializeField] private Image googleLoginUI;
    [SerializeField] private Button googleLoginButton;
    [SerializeField] private Button googleConnectButton;
    [SerializeField] private Button googleLoginCancelButton;
    [SerializeField] private Image googleConnectMigrationUI;
    [SerializeField] private Button googleConnectMigrationConfirmButton;
    [SerializeField] private Button googleConnectMigrationRejectButton;
    [SerializeField] private Button googleConnectMigrationCancelButton;
    
    
    /// <summary>
    /// 옵션 창 생성 시 초기화
    /// </summary>
    /*float masterVolume = PlayerPrefs.GetFloat("MasterVolume", 0.5f);
    SoundManager.Instance.MasterSoundVolume = masterVolume;
        float bgmVolume = PlayerPrefs.GetFloat("BGMVolume", 0.5f);
    SoundManager.Instance.BGMSoundVolume = bgmVolume;
        float sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 0.5f);
    SoundManager.Instance.SFXSoundVolume = sfxVolume;*/ //GameManager생성 시 Start에 넣어주세요
    public void Init()
    {
        masterSlider.minValue = 0.0001f;
        masterSlider.value = SoundManager.Instance.MasterSoundVolume;
        masterSlider.onValueChanged.AddListener((float value) => { SoundManager.Instance.MasterSoundVolume = value; PlayerPrefs.SetFloat("MasterVolume", value); PlayerPrefs.Save(); });

        bgmSlider.minValue = 0.0001f;
        bgmSlider.value = SoundManager.Instance.BGMSoundVolume;
        bgmSlider.onValueChanged.AddListener((float value) => { SoundManager.Instance.BGMSoundVolume = value; PlayerPrefs.SetFloat("BGMVolume", value); PlayerPrefs.Save(); });

        SFXSlider.minValue = 0.0001f;
        SFXSlider.value = SoundManager.Instance.SFXSoundVolume;
        SFXSlider.onValueChanged.AddListener((float value) => { SoundManager.Instance.SFXSoundVolume = value; PlayerPrefs.SetFloat("SFXVolume", value); PlayerPrefs.Save(); });

        StartCoroutine(InitLanguageDropdown());

        SetLogButtons();
    }

    private IEnumerator InitLanguageDropdown()
    {
        yield return LocalizationSettings.InitializationOperation;

        TMP_Dropdown dropdown = GetLanguageDropdown();
        if (dropdown == null)
        {
            yield break;
        }

        IList<Locale> locales = LocalizationSettings.AvailableLocales.Locales;
        List<string> options = new();

        foreach (Locale locale in locales)
        {
            options.Add(GetDisplayLanguageName(locale));
        }

        dropdown.ClearOptions();
        dropdown.AddOptions(options);

        string savedLanguageCode = PlayerPrefs.GetString(LanguageCodeKey, string.Empty);
        if (!string.IsNullOrEmpty(savedLanguageCode))
        {
            foreach (Locale locale in locales)
            {
                if (locale.Identifier.Code == savedLanguageCode)
                {
                    LocalizationSettings.SelectedLocale = locale;
                    break;
                }
            }
        }

        int selectedIndex = Mathf.Max(0, locales.IndexOf(LocalizationSettings.SelectedLocale));
        dropdown.SetValueWithoutNotify(selectedIndex);
        dropdown.onValueChanged.RemoveListener(OnLanguageChanged);
        dropdown.onValueChanged.AddListener(OnLanguageChanged);
    }
    
    private static string GetDisplayLanguageName(Locale locale)
    {
        string code = locale.Identifier.Code;

        if (code.StartsWith("ko", StringComparison.OrdinalIgnoreCase)) return "한국어";
        if (code.StartsWith("ja", StringComparison.OrdinalIgnoreCase)) return "日本語";
        if (code.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return "English";
        if (code.StartsWith("zh-Hant", StringComparison.OrdinalIgnoreCase) ||
            code.StartsWith("zh-TW", StringComparison.OrdinalIgnoreCase) ||
            code.StartsWith("zh-HK", StringComparison.OrdinalIgnoreCase)) return "繁體中文";
        if (code.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) return "简体中文";

        return locale.LocaleName;
    }

    private void OnLanguageChanged(int index)
    {
        IList<Locale> locales = LocalizationSettings.AvailableLocales.Locales;
        if (index < 0 || index >= locales.Count)
        {
            return;
        }

        Locale selectedLocale = locales[index];
        LocalizationSettings.SelectedLocale = selectedLocale;
        PlayerPrefs.SetString(LanguageCodeKey, selectedLocale.Identifier.Code);
        PlayerPrefs.Save();
    }

    private TMP_Dropdown GetLanguageDropdown()
    {
        if (languageDropdown == null)
        {
            languageDropdown = GetComponentInChildren<TMP_Dropdown>(true);
        }

        return languageDropdown;
    }

    private void SetLogButtons()
    {
        if (GameManager.Instance.isLoggedIn)
        {
            logoutButton.gameObject.SetActive(true);
            logoutButton.onClick.AddListener(() =>
            {
                PlayerPrefs.SetInt("LoginType", 0);
                PlayerPrefs.Save();
                GoogleSignInTest.Instance.SignOut();
            });
        }
        else
        {
            googleLoginButton.gameObject.SetActive(true);
            googleLoginButton.onClick.AddListener(() =>
            {
                googleLoginUI.gameObject.SetActive(true);
            });
            googleConnectButton.onClick.AddListener(async () =>
            {
                if (await GameManager.Instance.HasInitialGameData())
                {
                    googleConnectMigrationConfirmButton.onClick.AddListener(async () =>
                    {
                        await GoogleSignInTest.Instance.ExecuteGoogleLoginFlow(true, true);
                    });
                    googleConnectMigrationRejectButton.onClick.AddListener(async () =>
                    {
                        await GoogleSignInTest.Instance.ExecuteGoogleLoginFlow();
                        SceneFade.Load(SceneInfo.GetSceneName(SceneType.Main));
                    });
                    googleConnectMigrationCancelButton.onClick.AddListener(() =>
                    {
                        googleConnectMigrationUI.gameObject.SetActive(false);
                    });
                    googleConnectMigrationUI.gameObject.SetActive(true);
                }
                else
                {
                    await GoogleSignInTest.Instance.ExecuteGoogleLoginFlow(true);
                }
            });
            googleLoginCancelButton.onClick.AddListener(() =>
            {
                googleLoginUI.gameObject.SetActive(false);
            });
        }
    }

    public void OnEndButton()
    {
        SoundManager.Instance.PlaySFX(SFX.SFX2_ButtonClick);
        optionButton.interactable = true;
        SceneFade.Load(SceneInfo.GetSceneName(SceneType.Title));
    }

    public void ExitGame()//게임종료
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void OnBackButton()
    {
        SoundManager.Instance.PlaySFX(SFX.SFX2_ButtonClick);
        optionButton.interactable = true;
        Destroy(this.gameObject);
    }

    public void OnTitleButton()
    {
        SoundManager.Instance.PlaySFX(SFX.SFX2_ButtonClick);
        SceneFade.Load(SceneInfo.GetSceneName(SceneType.Title));
    }
}
