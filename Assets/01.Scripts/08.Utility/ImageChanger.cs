using _01.Scripts._00.Manager;
using _01.Scripts._08.Utility;
using _01.Scripts._11.HabitatMode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>현재 스테이지 또는 선택한 유닛의 서식지에 맞는 이미지를 적용합니다.</summary>
public class ImageChanger : SingletonObject<ImageChanger>
{
    private const string DataResourcePath = "ScriptableObjects/07.Background/ChangableImageData";
    private const string DioramaResourcePath = "ScriptableObjects/07.Background/DioramaData";
    private const int StagesPerHabitat = 10;
    private const int HabitatCount = 5;

    [SerializeField] private ChangableImageData imageData;
    [SerializeField] private DioramaData dioramaData;

    private SpriteRenderer changedBackground;
    private Sprite originalBackgroundSprite;
    private Sprite generatedBattleSprite;
    private Texture2D generatedBattleTexture;

    // 씬에 따로 배치하지 않아도 메인 씬, 설명 씬과 전투 씬의 이미지를 적용합니다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (Instance == null)
        {
            new GameObject(nameof(ImageChanger)).AddComponent<ImageChanger>();
        }
    }

    protected override void Awake()
    {
        base.Awake();
        if (IsDuplicate)
        {
            return;
        }

        if (imageData == null)
        {
            imageData = Resources.Load<ChangableImageData>(DataResourcePath);
        }

        if (dioramaData == null)
        {
            dioramaData = Resources.Load<DioramaData>(DioramaResourcePath);
        }

        if (imageData == null)
        {
            Debug.LogWarning($"[ImageChanger] Resources/{DataResourcePath} SO를 찾을 수 없습니다.", this);
        }
    }

    private void OnEnable()
    {
        if (IsDuplicate)
        {
            return;
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private void Start()
    {
        RefreshSceneImages(SceneManager.GetActiveScene());
    }

    private void OnDestroy()
    {
        RestoreBattleBackground();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshSceneImages(scene);
    }

    private void OnSceneUnloaded(Scene scene)
    {
        if (changedBackground == null || changedBackground.gameObject.scene == scene)
        {
            RestoreBattleBackground();
        }
    }

    private void RefreshSceneImages(Scene scene)
    {
        if (scene.name == SceneInfo.GetSceneName(SceneType.Main))
        {
            ApplyMainStageImages(StageManager.Instance != null ? StageManager.Instance.CurrentStage : 0,
                FindSceneComponent<Image>(scene, "StageImage"));
            return;
        }

        if (imageData == null)
        {
            return;
        }

        if (scene.name == SceneInfo.GetSceneName(SceneType.MatchAndBattle))
        {
            ApplyBattleImages(scene);
        }
        else if (scene.name == SceneInfo.GetSceneName(SceneType.UnitDescription))
        {
            FriendlyUnitData unit = HabitatManager.Instance?.SelectedUnitData;
            if (unit != null)
            {
                ApplyUnitDescriptionBackground(unit.Habitat);
            }
        }
    }

    /// <param name="stageIndex">StageManager.CurrentStage와 동일한 0부터 시작하는 스테이지 값입니다.</param>
    public static Habitat GetHabitatForStage(int stageIndex)
    {
        // 화면의 1~10: Meadow, 11~20: Ocean, ..., 41~50: Polar, 51~60: Meadow.
        return (Habitat)((Mathf.Max(0, stageIndex) / StagesPerHabitat) % HabitatCount);
    }

    /// <summary>선택한 스테이지에 맞는 메인 배경과 디오라마를 적용합니다.</summary>
    /// <param name="stageIndex">StageManager.CurrentStage와 동일한 0부터 시작하는 값입니다.</param>
    public void ApplyMainStageImages(int stageIndex, Image dioramaImage)
    {
        Habitat habitat = GetHabitatForStage(stageIndex);
        Scene scene = dioramaImage != null
            ? dioramaImage.gameObject.scene
            : SceneManager.GetSceneByName(SceneInfo.GetSceneName(SceneType.Main));

        Sprite background = imageData != null ? imageData.GetImages(habitat)?.MainBackground : null;
        if (scene.IsValid() && scene.isLoaded && background != null)
        {
            Transform lobbyBackgrounds = FindSceneComponent<Transform>(scene, "Lobby Backgrounds");
            Transform backgroundTransform = lobbyBackgrounds != null
                ? lobbyBackgrounds.Find("Main/BackgroundImage")
                : null;
            if (backgroundTransform != null && backgroundTransform.TryGetComponent(out Image backgroundImage))
            {
                backgroundImage.sprite = background;
            }
        }

        if (dioramaImage != null && dioramaData != null)
        {
            Sprite diorama = dioramaData.GetSprite(habitat, Mathf.Max(0, stageIndex) % StagesPerHabitat);
            if (diorama != null)
            {
                dioramaImage.sprite = diorama;
                dioramaImage.preserveAspect = true;

                // 표시 영역의 위치를 유지하면서 디오라마를 하단 중앙에 정렬합니다.
                RectTransform rect = dioramaImage.rectTransform;
                Vector2 bottomCenter = new Vector2(0.5f, 0f);
                rect.anchoredPosition += Vector2.Scale(rect.sizeDelta, bottomCenter - rect.pivot);
                rect.pivot = bottomCenter;
            }
        }
    }

    internal static Habitat GetBattleHabitat()
    {
        HabitatModeManager habitatMode = HabitatModeManager.Instance;
        if (habitatMode != null && habitatMode.IsHabitatBattle)
        {
            return (Habitat)habitatMode.HabitatMode;
        }

        return GetNormalStageHabitat();
    }

    internal static Habitat GetNormalStageHabitat(bool useSavedStage = false)
    {
        StageManager stageManager = useSavedStage ? null : StageManager.Instance;
        int stage = stageManager != null ? stageManager.CurrentStage : GameManager.Instance?.SavedNormalStage ?? 0;
        return GetHabitatForStage(stage);
    }

    private void ApplyBattleImages(Scene scene)
    {
        ChangableImageData.HabitatImages images = imageData.GetImages(GetBattleHabitat());
        if (images == null)
        {
            return;
        }

        if (images.BattleTexture != null)
        {
            ApplyBattleBackground(scene, images.BattleTexture);
        }

        if (images.CastleSprite != null)
        {
            SpriteRenderer friendlyCastle = FindSceneComponent<SpriteRenderer>(scene, "FriendlyCastle");
            if (friendlyCastle != null)
            {
                friendlyCastle.sprite = images.CastleSprite;
            }
        }
    }

    private void ApplyBattleBackground(Scene scene, Texture2D backgroundTexture)
    {
        SpriteRenderer background = FindSceneComponent<SpriteRenderer>(scene, "BattleArea");
        if (background == null || background.sprite == null)
        {
            return;
        }

        RestoreBattleBackground();
        changedBackground = background;
        originalBackgroundSprite = background.sprite;

        generatedBattleTexture = FitTextureToSprite(backgroundTexture, originalBackgroundSprite);
        Rect rect = originalBackgroundSprite.rect;
        Vector2 pivot = originalBackgroundSprite.pivot / rect.size;
        generatedBattleSprite = Sprite.Create(generatedBattleTexture,
            new Rect(0f, 0f, rect.width, rect.height), pivot,
            originalBackgroundSprite.pixelsPerUnit, 0, SpriteMeshType.FullRect,
            originalBackgroundSprite.border);
        generatedBattleSprite.name = backgroundTexture.name;
        background.sprite = generatedBattleSprite;
    }

    private static Texture2D FitTextureToSprite(Texture2D source, Sprite original)
    {
        int width = Mathf.CeilToInt(original.rect.width);
        int height = Mathf.CeilToInt(original.rect.height);
        RenderTexture previous = RenderTexture.active;
        RenderTexture temporary = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = source.name,
            filterMode = source.filterMode,
            wrapMode = TextureWrapMode.Clamp
        };
        try
        {
            Graphics.Blit(source, temporary);
            RenderTexture.active = temporary;
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply(false, true);
            return texture;
        }
        catch
        {
            DestroyGeneratedResource(texture);
            throw;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temporary);
        }
    }

    public void ApplyUnitDescriptionBackground(Habitat habitat)
    {
        if (imageData == null)
        {
            return;
        }

        Scene scene = SceneManager.GetSceneByName(SceneInfo.GetSceneName(SceneType.UnitDescription));
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return;
        }

        ChangableImageData.HabitatImages images = imageData.GetImages(habitat);
        if (images == null || images.DescriptionBackground == null)
        {
            return;
        }

        ApplyCommonCanvasBackground(scene, images.DescriptionBackground);
    }

    private static void ApplyCommonCanvasBackground(Scene scene, Sprite sprite)
    {
        if (sprite == null)
        {
            return;
        }

        // CommonCanvas는 Canvas 컴포넌트 없이 하위 Canvas들을 묶는 오브젝트입니다.
        Transform commonCanvas = FindSceneComponent<Transform>(scene, "CommonCanvas");
        Transform background = commonCanvas != null
            ? commonCanvas.Find("BackgroundCanvas/BackgroundImage")
            : null;
        if (background != null && background.TryGetComponent(out Image image))
        {
            image.sprite = sprite;
        }
    }

    private static T FindSceneComponent<T>(Scene scene, string objectName) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (T component in root.GetComponentsInChildren<T>(true))
            {
                if (component.name == objectName)
                {
                    return component;
                }
            }
        }

        return null;
    }

    private void RestoreBattleBackground()
    {
        if (changedBackground != null)
        {
            changedBackground.sprite = originalBackgroundSprite;
        }

        if (generatedBattleSprite != null)
        {
            DestroyGeneratedResource(generatedBattleSprite);
        }
        if (generatedBattleTexture != null)
        {
            DestroyGeneratedResource(generatedBattleTexture);
        }
        changedBackground = null;
        originalBackgroundSprite = null;
        generatedBattleSprite = null;
        generatedBattleTexture = null;
    }

    private static void DestroyGeneratedResource(Object resource)
    {
        if (Application.isPlaying)
        {
            Destroy(resource);
        }
        else
        {
            DestroyImmediate(resource);
        }
    }
}
