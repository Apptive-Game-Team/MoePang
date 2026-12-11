using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Localization;

namespace _01.Scripts._08.Utility
{
    [DisallowMultipleComponent]
    public sealed class SceneFade : MonoBehaviour
    {
        private const float CoverSeconds = 0.25f;
        private const float RevealSeconds = 0.30f;

        private static readonly Color FadeColor = new Color32(166, 204, 142, 255);

        private static SceneFade _instance;
        private CanvasGroup _cover;
        private RawImage[] _foliage;
        private float _foliageProgress;
        private RectTransform _loading;
        private CanvasGroup _loadingGroup;
        private Text _loadingLabel;
        private LocalizedString _loadingString;
        private readonly RectTransform[] _loadingDots = new RectTransform[3];
        private float _loadingStartTime;

        private static readonly Vector2[] FoliageOrigins =
        {
            new Vector2(-0.06f, 0.83f), new Vector2(0.03f, 0.68f),
            new Vector2(-0.09f, 0.43f), new Vector2(0.07f, 0.22f),
            new Vector2(0.18f, 0.91f), new Vector2(0.65f, 0.82f),
            new Vector2(0.74f, 0.56f), new Vector2(0.70f, 0.31f),
            new Vector2(0.54f, 0.13f), new Vector2(0.81f, 0.08f),
        };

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

            _instance._foliageProgress = 0f;
            _instance._cover.blocksRaycasts = true;
            _instance.UpdateFoliage();
            _instance._loadingStartTime = Time.unscaledTime;
            _instance.UpdateLoading();
            _instance.StartCoroutine(_instance.Transition(sceneName, onLoaded, onFailed));
            return true;
        }

        private void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            _cover = GetComponent<CanvasGroup>();
            _cover.alpha = 0f;
            _cover.blocksRaycasts = false;

            var surface = new GameObject("Fade Surface", typeof(RectTransform), typeof(Image));
            var image = surface.GetComponent<Image>();
            RectTransform rect = image.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            image.color = FadeColor;
            CreateFoliage();
            CreateLoading();
        }

        private void CreateFoliage()
        {
            var leaf = Resources.Load<Texture2D>("SceneFade/Leaf");
            var grass = Resources.Load<Texture2D>("SceneFade/Grass");
            if (leaf == null || grass == null)
            {
                return;
            }

            _foliage = new RawImage[FoliageOrigins.Length];
            for (int index = 0; index < _foliage.Length; index++)
            {
                var item = new GameObject("Wind Foliage", typeof(RectTransform), typeof(RawImage));
                item.transform.SetParent(transform, false);

                RawImage graphic = item.GetComponent<RawImage>();
                graphic.texture = index % 3 == 1 ? grass : leaf;
                graphic.raycastTarget = false;
                _foliage[index] = graphic;
            }
        }

        private void Update()
        {
            if (!_cover.blocksRaycasts)
            {
                return;
            }

            _foliageProgress = Mathf.Min(1f, _foliageProgress + Time.unscaledDeltaTime / 1.15f);
            UpdateFoliage();
            UpdateLoading();
        }

        private void UpdateFoliage()
        {
            if (_foliage == null)
            {
                return;
            }

            float screenHeight = ((RectTransform)transform).rect.height;
            for (int index = 0; index < _foliage.Length; index++)
            {
                RawImage graphic = _foliage[index];
                RectTransform rect = graphic.rectTransform;
                float t = _foliageProgress;
                float angle = index * 1.37f + t * 8f;
                Vector2 point = FoliageOrigins[index] + new Vector2(
                    t * (0.30f + index % 3 * 0.075f),
                    t * 0.12f + Mathf.Sin(angle) * 0.023f);

                rect.anchorMin = point;
                rect.anchorMax = point;
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = Vector2.one * screenHeight * (0.018f + index % 4 * 0.0045f);
                rect.localRotation = Quaternion.Euler(0f, 0f, -37f + Mathf.Sin(angle) * 65f);

                Color color = index % 3 == 0 ? new Color32(245, 245, 192, 255) : new Color32(80, 132, 77, 255);
                color.a = (index % 3 == 0 ? 0.64f : 0.50f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.7f) / 0.3f));
                graphic.color = color;
            }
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
            _loadingString = new LocalizedString("LocalizationDataTable", "Loading");
            _loadingString.StringChanged += UpdateLoadingLabel;
            label.anchoredPosition = new Vector2(0f, 8f);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(72, 97, 67, 255);
            outline.effectDistance = new Vector2(1f, -1f);

            for (int index = 0; index < _loadingDots.Length; index++)
            {
                _loadingDots[index] = CreateLoadingText("Loading Dot", "•", font, 22);
            }
        }

        private void UpdateLoadingLabel(string value)
        {
            if (_loadingLabel != null)
            {
                _loadingLabel.text = value;
            }
        }

        private void OnDestroy()
        {
            if (_loadingString != null)
            {
                _loadingString.StringChanged -= UpdateLoadingLabel;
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
            text.color = new Color32(255, 248, 222, 255);
            text.raycastTarget = false;
            return text.rectTransform;
        }

        private void UpdateLoading()
        {
            Rect bounds = ((RectTransform)transform).rect;
            float scale = Mathf.Min(bounds.width / 324f, bounds.height / 576f);
            _loading.localScale = Vector3.one * scale;
            _loadingGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.9f, _cover.alpha));

            float time = Time.unscaledTime - _loadingStartTime;
            for (int index = 0; index < _loadingDots.Length; index++)
            {
                float x = (index - 1) * 15f;
                float y = -28f + Mathf.Sin(time * 20f - index * 1.1f) * 4f;
                _loadingDots[index].anchoredPosition = new Vector2(x, y);
            }
        }

        private IEnumerator Transition(string sceneName, Action<Scene, LoadSceneMode> onLoaded, Action onFailed)
        {
            yield return Fade(0f, 1f, CoverSeconds);
            yield return null;

            string expectedName = System.IO.Path.GetFileNameWithoutExtension(sceneName.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
                ? sceneName : sceneName + ".unity");

            void HandleLoaded(Scene scene, LoadSceneMode mode)
            {
                if (scene.name == expectedName && mode == LoadSceneMode.Single)
                {
                    onLoaded?.Invoke(scene, mode);
                }
            }

            SceneManager.sceneLoaded += HandleLoaded;
            try
            {
                AsyncOperation operation = BeginLoad(sceneName);
                if (operation == null)
                {
                    onFailed?.Invoke();
                }
                else
                {
                    yield return operation;
                    yield return null;
                }

                yield return Fade(1f, 0f, RevealSeconds);
            }
            finally
            {
                SceneManager.sceneLoaded -= HandleLoaded;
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

        private IEnumerator Fade(float start, float end, float seconds)
        {
            float elapsed = 0f;
            _cover.alpha = start;

            while (elapsed < seconds)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                _cover.alpha = Mathf.SmoothStep(start, end, Mathf.Clamp01(elapsed / seconds));
            }

            _cover.alpha = end;
        }
    }
}
