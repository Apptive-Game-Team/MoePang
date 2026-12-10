using _01.Scripts._08.Utility;
using _01.Scripts._11.HabitatMode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>현재 스테이지 또는 선택한 유닛의 서식지에 맞는 이미지를 적용합니다.</summary>
public class ImageChanger : SingletonObject<ImageChanger>
{
    private const string DataResourcePath = "ScriptableObjects/07.Background/ChangableImageData";
    private const int StagesPerHabitat = 10;
    private const int HabitatCount = 5;

    [SerializeField] private ChangableImageData imageData;

    private Sprite generatedBattleSprite;
    private SpriteRenderer changedBackground;
    private Sprite originalBackgroundSprite;
    private SpriteDrawMode originalBackgroundDrawMode;
    private Vector2 originalBackgroundSize;

    // 씬에 따로 배치하지 않아도 설명 씬과 전투 씬의 이미지를 적용합니다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (Instance == null)
            new GameObject(nameof(ImageChanger)).AddComponent<ImageChanger>();
    }

    protected override void Awake()
    {
        base.Awake();
        if (IsDuplicate)
            return;

        if (imageData == null)
            imageData = Resources.Load<ChangableImageData>(DataResourcePath);

        if (imageData == null)
            Debug.LogWarning($"[ImageChanger] Resources/{DataResourcePath} SO를 찾을 수 없습니다.", this);
    }

    private void OnEnable()
    {
        if (IsDuplicate)
            return;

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
            RestoreBattleBackground();
    }

    private void RefreshSceneImages(Scene scene)
    {
        if (imageData == null)
            return;

        if (scene.name == SceneInfo.GetSceneName(SceneType.MatchAndBattle))
        {
            ApplyBattleImages(scene);
        }
        else if (scene.name == SceneInfo.GetSceneName(SceneType.UnitDescription))
        {
            FriendlyUnitData unit = HabitatManager.Instance?.SelectedUnitData;
            if (unit != null)
                ApplyUnitDescriptionBackground(unit.Habitat);
        }
    }

    /// <param name="stageIndex">StageManager.CurrentStage와 동일한 0부터 시작하는 스테이지 값입니다.</param>
    public static Habitat GetHabitatForStage(int stageIndex)
    {
        // 화면의 1~10: Meadow, 11~20: Ocean, ..., 41~50: Polar, 51~60: Meadow.
        return (Habitat)((Mathf.Max(0, stageIndex) / StagesPerHabitat) % HabitatCount);
    }

    private void ApplyBattleImages(Scene scene)
    {
        Habitat habitat = GetHabitatForStage(StageManager.Instance != null
            ? StageManager.Instance.CurrentStage
            : 0);

        HabitatModeManager habitatMode = HabitatModeManager.Instance;
        if (habitatMode != null && habitatMode.IsHabitatBattle)
            habitat = (Habitat)habitatMode.HabitatMode;

        ChangableImageData.HabitatImages images = imageData.GetImages(habitat);
        if (images == null)
            return;

        if (images.BattleTexture != null)
            ApplyBattleTexture(scene, images.BattleTexture);

        if (images.CastleSprite != null)
        {
            SpriteRenderer castle = FindSceneComponent<SpriteRenderer>(scene, "FriendlyCastle");
            if (castle != null)
                castle.sprite = images.CastleSprite;
        }
    }

    private void ApplyBattleTexture(Scene scene, Texture texture)
    {
        Canvas battleCanvas = FindSceneComponent<Canvas>(scene, "BattleCanvas");
        Transform imageTransform = battleCanvas != null ? battleCanvas.transform.Find("RawImage") : null;
        RawImage battleImage = imageTransform != null ? imageTransform.GetComponent<RawImage>() : null;
        if (battleImage == null)
            return;

        if (texture is RenderTexture renderTexture)
        {
            Camera battleCamera = FindSceneComponent<Camera>(scene, "BattleCamera");
            if (battleCamera == null)
                return;

            RestoreBattleBackground();
            battleCamera.targetTexture = renderTexture;
            battleImage.texture = renderTexture;
        }
        else if (texture is Texture2D backgroundTexture)
        {
            // RawImage의 BattleArea는 유닛과 성까지 그리는 카메라 출력입니다.
            // 일반 텍스처는 카메라가 촬영하는 배경에 적용해 전투 화면을 유지합니다.
            SpriteRenderer background = FindSceneComponent<SpriteRenderer>(scene, "BattleArea");
            if (background == null || background.sprite == null)
                return;

            RestoreBattleBackground();
            changedBackground = background;
            originalBackgroundSprite = background.sprite;
            originalBackgroundDrawMode = background.drawMode;
            originalBackgroundSize = background.size;

            Vector2 size = originalBackgroundSprite.bounds.size;
            Vector2 pivot = originalBackgroundSprite.pivot / originalBackgroundSprite.rect.size;
            generatedBattleSprite = Sprite.Create(backgroundTexture,
                new Rect(0f, 0f, backgroundTexture.width, backgroundTexture.height),
                pivot, originalBackgroundSprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            generatedBattleSprite.name = $"{backgroundTexture.name} (Battle Background)";

            background.sprite = generatedBattleSprite;
            background.drawMode = SpriteDrawMode.Sliced;
            // BattleArea의 자식인 성과 소환 위치를 움직이지 않고 배경 크기만 유지합니다.
            background.size = originalBackgroundDrawMode == SpriteDrawMode.Simple
                ? size
                : originalBackgroundSize;
        }
    }

    public void ApplyUnitDescriptionBackground(Habitat habitat)
    {
        if (imageData == null)
            return;

        Scene scene = SceneManager.GetSceneByName(SceneInfo.GetSceneName(SceneType.UnitDescription));
        if (!scene.IsValid() || !scene.isLoaded)
            return;

        ChangableImageData.HabitatImages images = imageData.GetImages(habitat);
        if (images == null || images.DescriptionBackground == null)
            return;

        Canvas commonCanvas = FindSceneComponent<Canvas>(scene, "CommonCanvas");
        Transform background = commonCanvas != null ? commonCanvas.transform.Find("BackgroundImage") : null;
        // 현재 씬에서는 유닛 뒤의 BackgroundImage가 DescriptionCanvas 아래에 있습니다.
        if (background == null)
        {
            Canvas descriptionCanvas = FindSceneComponent<Canvas>(scene, "DescriptionCanvas");
            background = descriptionCanvas != null ? descriptionCanvas.transform.Find("BackgroundImage") : null;
        }

        if (background != null && background.TryGetComponent(out Image image))
            image.sprite = images.DescriptionBackground;
    }

    private static T FindSceneComponent<T>(Scene scene, string objectName) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (T component in root.GetComponentsInChildren<T>(true))
            {
                if (component.name == objectName)
                    return component;
            }
        }

        return null;
    }

    private void RestoreBattleBackground()
    {
        if (generatedBattleSprite == null)
            return;

        if (changedBackground != null && changedBackground.sprite == generatedBattleSprite)
        {
            changedBackground.sprite = originalBackgroundSprite;
            changedBackground.drawMode = originalBackgroundDrawMode;
            changedBackground.size = originalBackgroundSize;
        }

        Destroy(generatedBattleSprite);
        generatedBattleSprite = null;
        changedBackground = null;
        originalBackgroundSprite = null;
    }
}
