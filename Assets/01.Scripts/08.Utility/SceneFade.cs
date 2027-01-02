using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Localization;
using _01.Scripts._00.Manager;

namespace _01.Scripts._08.Utility
{
    [DisallowMultipleComponent]
    public sealed class SceneFade : MonoBehaviour
    {
        private const float CoverSeconds = 0.25f;
        private const float RevealSeconds = 0.30f;
        private const float HabitatHoldSeconds = 0.80f;

        private static readonly Color FadeColor = new Color32(166, 204, 142, 255);
        private static readonly Color32 LoadingColor = new Color32(255, 248, 222, 255);
        private static readonly int FrontId = Shader.PropertyToID("_Front");
        private static readonly int DirectionId = Shader.PropertyToID("_Direction");
        private static readonly int SolidId = Shader.PropertyToID("_Solid");
        private static readonly int ElapsedId = Shader.PropertyToID("_Elapsed");
        private static readonly string[] HabitatKeywords =
        {
            "HABITAT_OCEAN", "HABITAT_DESERT", "HABITAT_FOREST", "HABITAT_POLAR",
        };

        private static SceneFade _instance;
        private CanvasGroup _cover;
        private RawImage _surface;
        private Material _habitatMaterial;
        private HabitatTransitionParticles _particles;
        private bool _isHabitatWipe;
        private bool _opening;
        private bool _fullyCovered;
        private float _wipeProgress;
        private RectTransform _loading;
        private CanvasGroup _loadingGroup;
        private Text _loadingLabel;
        private TextMeshProUGUI _habitatLabel;
        private LocalizedString _loadingString;
        private LocalizedTmpFont _loadingFont;
        private Color32 _habitatOutline;
        private readonly Text[] _loadingDots = new Text[3];
        private float _loadingStartTime;

        public static bool IsTransitioning => _instance != null && _instance._cover.blocksRaycasts;

        public static bool Load(string sceneName, Action<Scene, LoadSceneMode> onLoaded = null, Action onFailed = null)
        {
            if (IsTransitioning)
            {
                return false;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                throw new ArgumentException($"Scene '{sceneName}' is not enabled in Build Settings.", nameof(sceneName));
            }

            if (_instance == null)
            {
                var root = new GameObject("Scene Fade", typeof(RectTransform), typeof(Canvas),
                    typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(SceneFade));
                _instance = root.GetComponent<SceneFade>();
                DontDestroyOnLoad(root);
            }

            string sceneFile = System.IO.Path.GetFileName(sceneName);
            string expectedName = sceneFile.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
                ? System.IO.Path.GetFileNameWithoutExtension(sceneFile)
                : sceneFile;
            Habitat habitat = GetTransitionHabitat(SceneManager.GetActiveScene().name, expectedName);
            _instance.BeginTransition(habitat);
            _instance.StartCoroutine(_instance.Transition(sceneName, expectedName, habitat, onLoaded, onFailed));
            return true;
        }

        private static Habitat GetTransitionHabitat(string sourceScene, string destinationScene)
        {
            string battleScene = SceneInfo.GetSceneName(SceneType.MatchAndBattle);
            bool returningToLobby = destinationScene == SceneInfo.GetSceneName(SceneType.Main);
            if (destinationScene == battleScene || (returningToLobby && sourceScene == battleScene))
            {
                return ImageChanger.GetBattleHabitat();
            }

            string descriptionScene = SceneInfo.GetSceneName(SceneType.UnitDescription);
            if (destinationScene == descriptionScene || (returningToLobby && sourceScene == descriptionScene))
            {
                FriendlyUnitData unit = HabitatManager.Instance?.SelectedUnitData;
                if (unit != null)
                {
                    return unit.Habitat;
                }
            }

            return ImageChanger.GetNormalStageHabitat(useSavedStage: sourceScene == SceneInfo.GetSceneName(SceneType.Title));
        }

        private void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            _cover = GetComponent<CanvasGroup>();
            _cover.alpha = 0f;
            _cover.blocksRaycasts = false;

            var surface = new GameObject("Fade Surface", typeof(RectTransform), typeof(RawImage));
            _surface = surface.GetComponent<RawImage>();
            Stretch(_surface.rectTransform);
            _surface.enabled = false;

            var particles = new GameObject("Habitat Wipe Particles", typeof(RectTransform), typeof(HabitatTransitionParticles));
            _particles = particles.GetComponent<HabitatTransitionParticles>();
            _particles.raycastTarget = false;
            Stretch(_particles.rectTransform);
            particles.SetActive(false);

            CreateLoading();
        }

        private void Stretch(RectTransform rect)
        {
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void BeginTransition(Habitat habitat)
        {
            _isHabitatWipe = PrepareHabitatMaterial();
            _opening = false;
            _fullyCovered = false;
            _wipeProgress = 0f;
            _loadingStartTime = Time.unscaledTime;

            _surface.material = _isHabitatWipe ? _habitatMaterial : null;
            _surface.color = _isHabitatWipe ? Color.white : FadeColor;
            _cover.alpha = _isHabitatWipe ? 1f : 0f;
            _cover.blocksRaycasts = true;
            _surface.enabled = true;
            _particles.gameObject.SetActive(_isHabitatWipe);
            _loadingLabel.enabled = !_isHabitatWipe;
            _habitatLabel.enabled = _isHabitatWipe;

            if (_isHabitatWipe)
            {
                SetHabitatStyle(habitat);
                UpdateWipe(0f);
            }
            else
            {
                SetDotColor(LoadingColor);
            }

            UpdateLoading(0f);
        }

        private bool PrepareHabitatMaterial()
        {
            if (_habitatMaterial != null)
            {
                return true;
            }

            GameManager gameManager = GameManager.Instance;
            Material material = gameManager != null ? gameManager.SceneFadeMaterial : null;
            Texture2D atlas = gameManager != null ? gameManager.SceneFadeParticleAtlas : null;
            if (material == null || !material.shader.isSupported || atlas == null)
            {
                Debug.LogError("SceneFade: Habitat transition material or particle atlas is unavailable.", this);
                return false;
            }

            _habitatMaterial = new Material(material);
            _particles.texture = atlas;
            return true;
        }

        private void SetHabitatStyle(Habitat habitat)
        {
            int keyword = habitat switch
            {
                Habitat.Ocean => 0,
                Habitat.Desert => 1,
                Habitat.Forest => 2,
                Habitat.Polar => 3,
                _ => -1,
            };

            for (int i = 0; i < HabitatKeywords.Length; i++)
            {
                if (i == keyword)
                {
                    _habitatMaterial.EnableKeyword(HabitatKeywords[i]);
                }
                else
                {
                    _habitatMaterial.DisableKeyword(HabitatKeywords[i]);
                }
            }

            (Color32 ink, Color32 outline) = habitat switch
            {
                Habitat.Ocean => (new Color32(208, 251, 252, 255), new Color32(13, 66, 107, 255)),
                Habitat.Desert => (new Color32(255, 231, 165, 255), new Color32(105, 49, 26, 255)),
                Habitat.Forest => (new Color32(219, 251, 181, 255), new Color32(23, 58, 33, 255)),
                Habitat.Polar => (new Color32(230, 245, 255, 255), new Color32(59, 78, 132, 255)),
                _ => (new Color32(255, 250, 204, 255), new Color32(63, 103, 37, 255)),
            };

            _habitatLabel.color = ink;
            _habitatOutline = outline;
            UpdateLabelOutline();
            SetDotColor(ink);
            _particles.Begin(habitat, ink);
        }

        private void SetDotColor(Color32 color)
        {
            foreach (Text dot in _loadingDots)
            {
                dot.color = color;
            }
        }

        private void Update()
        {
            if (!_cover.blocksRaycasts)
            {
                return;
            }

            float elapsed = Time.unscaledTime - _loadingStartTime;
            if (_isHabitatWipe)
            {
                UpdateWipe(elapsed);
            }

            UpdateLoading(elapsed);
        }

        private void UpdateWipe(float elapsed)
        {
            _habitatMaterial.SetFloat(FrontId, Mathf.Lerp(-.34f, 1.34f, _wipeProgress));
            _habitatMaterial.SetFloat(DirectionId, _opening ? -1f : 1f);
            _habitatMaterial.SetFloat(SolidId, _fullyCovered ? 1f : 0f);
            _habitatMaterial.SetFloat(ElapsedId, elapsed);
            _particles.SetFrame(elapsed, _wipeProgress, _opening);
        }

        private void CreateLoading()
        {
            var container = new GameObject("Loading Indicator", typeof(RectTransform), typeof(CanvasGroup));
            _loading = (RectTransform)container.transform;
            _loading.SetParent(transform, false);
            _loading.sizeDelta = Vector2.zero;

            _loadingGroup = container.GetComponent<CanvasGroup>();
            _loadingGroup.blocksRaycasts = false;
            _loadingGroup.alpha = 0f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform label = CreateLoadingText("Loading Label", "Loading", font, 33);
            _loadingLabel = label.GetComponent<Text>();
            label.anchoredPosition = new Vector2(0f, 8f);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(72, 97, 67, 255);
            outline.effectDistance = new Vector2(1f, -1f);

            var habitatLabel = new GameObject("Habitat Loading Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            _habitatLabel = habitatLabel.GetComponent<TextMeshProUGUI>();
            _habitatLabel.rectTransform.SetParent(_loading, false);
            _habitatLabel.rectTransform.sizeDelta = new Vector2(280f, 60f);
            _habitatLabel.rectTransform.anchoredPosition = new Vector2(0f, 7.2f);
            _habitatLabel.alignment = TextAlignmentOptions.Center;
            _habitatLabel.fontStyle = FontStyles.Bold;
            _habitatLabel.fontSize = 32.4f;
            _habitatLabel.text = "Loading";
            _habitatLabel.raycastTarget = false;
            _habitatLabel.enabled = false;

            _loadingString = new LocalizedString("LocalizationDataTable", "Loading");
            _loadingString.StringChanged += UpdateLoadingLabel;
            _loadingFont = new LocalizedTmpFont { TableReference = "FontAssets", TableEntryReference = "Regular" };
            _loadingFont.AssetChanged += UpdateLoadingFont;

            for (int index = 0; index < _loadingDots.Length; index++)
            {
                _loadingDots[index] = CreateLoadingText("Loading Dot", "•", font, 22).GetComponent<Text>();
            }
        }

        private void UpdateLoadingLabel(string value)
        {
            if (_loadingLabel != null)
            {
                _loadingLabel.text = value;
            }

            if (_habitatLabel != null)
            {
                _habitatLabel.text = value;
            }
        }

        private void UpdateLoadingFont(TMP_FontAsset font)
        {
            if (_habitatLabel != null && font != null)
            {
                _habitatLabel.font = font;
                UpdateLabelOutline();
            }
        }

        private void UpdateLabelOutline()
        {
            if (_habitatLabel.font != null)
            {
                _habitatLabel.outlineColor = _habitatOutline;
                _habitatLabel.outlineWidth = .085f;
            }
        }

        private void OnDestroy()
        {
            if (_loadingString != null)
            {
                _loadingString.StringChanged -= UpdateLoadingLabel;
            }

            if (_loadingFont != null)
            {
                _loadingFont.AssetChanged -= UpdateLoadingFont;
            }

            if (_habitatMaterial != null)
            {
                Destroy(_habitatMaterial);
            }

            if (_instance == this)
            {
                _instance = null;
            }
        }

        private RectTransform CreateLoadingText(string objectName, string value, Font font, int size)
        {
            var item = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            var text = item.GetComponent<Text>();
            text.rectTransform.SetParent(_loading, false);
            text.rectTransform.sizeDelta = new Vector2(200f, 48f);
            text.font = font;
            text.fontStyle = FontStyle.Bold;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = value;
            text.color = LoadingColor;
            text.raycastTarget = false;
            return text.rectTransform;
        }

        private void UpdateLoading(float elapsed)
        {
            Rect bounds = ((RectTransform)transform).rect;
            float scale = Mathf.Min(bounds.width / 324f, bounds.height / 576f);
            _loading.localScale = Vector3.one * scale;
            if (_isHabitatWipe)
            {
                _loadingGroup.alpha = _opening
                    ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.04f, .40f, _wipeProgress))
                    : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.53f, .94f, _wipeProgress));
            }
            else
            {
                _loadingGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.9f, _cover.alpha));
            }

            for (int index = 0; index < _loadingDots.Length; index++)
            {
                float x = (index - 1) * 15f;
                float y = -28f + Mathf.Sin(elapsed * 20f - index * 1.1f) * 4f;
                _loadingDots[index].rectTransform.anchoredPosition = new Vector2(x, y);
            }
        }

        private IEnumerator Transition(string sceneName, string expectedName, Habitat habitat, Action<Scene, LoadSceneMode> onLoaded, Action onFailed)
        {
            void HandleLoaded(Scene scene, LoadSceneMode mode)
            {
                if (scene.name == expectedName && mode == LoadSceneMode.Single)
                {
                    onLoaded?.Invoke(scene, mode);
                }
            }

            SceneManager.sceneLoaded += HandleLoaded;
            AsyncOperation operation = null;
            try
            {
                if (_isHabitatWipe)
                {
                    Audio.PlayCover(habitat);
                }

                yield return Fade(false, CoverSeconds);
                _fullyCovered = _isHabitatWipe;
                yield return null;

                operation = BeginLoad(sceneName);
                if (operation == null)
                {
                    onFailed?.Invoke();
                }
                else
                {
                    if (_isHabitatWipe)
                    {
                        operation.allowSceneActivation = false;
                        yield return new WaitForSecondsRealtime(HabitatHoldSeconds);
                        operation.allowSceneActivation = true;
                    }

                    yield return operation;
                    yield return null;
                }

                _fullyCovered = false;
                if (_isHabitatWipe)
                {
                    Audio.PlayReveal(habitat);
                }

                yield return Fade(true, RevealSeconds);
            }
            finally
            {
                if (operation != null && !operation.isDone)
                {
                    operation.allowSceneActivation = true;
                }

                SceneManager.sceneLoaded -= HandleLoaded;
                _surface.enabled = false;
                _particles.gameObject.SetActive(false);
                _cover.alpha = 0f;
                _cover.blocksRaycasts = false;
            }
        }

        private static AsyncOperation BeginLoad(string sceneName)
        {
            try
            {
                return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return null;
            }
        }

        private IEnumerator Fade(bool opening, float seconds)
        {
            float elapsed = 0f;
            _opening = opening;
            SetSweep(0f);

            while (elapsed < seconds)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                SetSweep(Mathf.SmoothStep(0f, 1f, elapsed / seconds));
            }

            SetSweep(1f);
        }

        private void SetSweep(float progress)
        {
            float elapsed = Time.unscaledTime - _loadingStartTime;
            if (_isHabitatWipe)
            {
                _wipeProgress = progress;
                UpdateWipe(elapsed);
            }
            else
            {
                _cover.alpha = _opening ? 1f - progress : progress;
            }

            UpdateLoading(elapsed);
        }
    }
}
