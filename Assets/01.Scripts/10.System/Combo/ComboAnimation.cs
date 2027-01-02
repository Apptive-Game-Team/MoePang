using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace _01.Scripts._10.System.Combo
{
    public class ComboAnimation : MonoBehaviour
    {
        [Serializable]
        private struct Artwork
        {
            public Texture2D panel;
            public Texture2D animals;
        }

        private class CutIn
        {
            public RectTransform Root;
            public RectTransform Content;
            public RectTransform Animals;
            public RectMask2D Mask;
            public CanvasGroup Visibility;
            public CanvasGroup Impact;
            public RawImage Glow;
            public RectTransform Streaks;
        }

        private const float ArtworkScale = 1.34f;
        private const float EntryDuration = 0.24f;
        private const float ImpactTime = 0.34f;
        private const float ImpactAudioLead = 0.075f;
        private const float ExitTime = 0.90f;
        private const float ExitDuration = 0.25f;

        private static readonly Color[] HabitatColors =
        {
            new Color(0.86f, 1f, 0.42f),
            new Color(0.29f, 0.93f, 1f),
            new Color(1f, 0.72f, 0.26f),
            new Color(0.45f, 1f, 0.56f),
            new Color(0.66f, 0.83f, 1f)
        };

        [SerializeField] private List<GameObject> comboImages = new List<GameObject>();
        [SerializeField] private Artwork[] artwork;

        private CutIn[] _cutIns;
        private Image _shade;
        private CutIn _activeCutIn;
        private Sequence _sequence;
        private Texture2D _glowTexture;

        private void Awake()
        {
            _cutIns = new CutIn[comboImages.Count];
            _glowTexture = CreateGlowTexture();

            for (int i = 0; i < comboImages.Count; i++)
            {
                if (comboImages[i] == null || !comboImages[i].TryGetComponent(out RectTransform root))
                {
                    continue;
                }

                Vector2 size = root.rect.size * ArtworkScale;
                root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
                root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);

                var contentObject = new GameObject("Combo Artwork", typeof(RectTransform));
                var content = (RectTransform)contentObject.transform;
                content.SetParent(root, false);
                Stretch(content);

                Color accent = i < HabitatColors.Length ? HabitatColors[i] : Color.white;
                var cutIn = new CutIn
                {
                    Root = root,
                    Content = content,
                    Mask = root.gameObject.AddComponent<RectMask2D>(),
                    Visibility = root.gameObject.AddComponent<CanvasGroup>()
                };
                cutIn.Visibility.blocksRaycasts = false;

                if (root.TryGetComponent(out Image original))
                {
                    original.raycastTarget = false;
                }

                if (artwork != null && i < artwork.Length && artwork[i].panel != null && artwork[i].animals != null)
                {
                    if (original != null)
                    {
                        original.enabled = false;
                    }

                    CreateLayer(content, "Habitat Panel", artwork[i].panel);
                    cutIn.Glow = CreateGlow(content, size, accent);
                    cutIn.Animals = CreateLayer(content, "Animals", artwork[i].animals);
                    cutIn.Animals.anchoredPosition = new Vector2(0f, size.y * 0.02f);
                }

                CreateImpact(cutIn, size, accent);

                _cutIns[i] = cutIn;
                root.gameObject.SetActive(false);
            }

            var shadeObject = new GameObject("Combo Shade", typeof(RectTransform), typeof(Image));
            var shadeRect = (RectTransform)shadeObject.transform;
            shadeRect.SetParent(transform.parent, false);
            shadeRect.SetSiblingIndex(transform.GetSiblingIndex() + 1);
            Stretch(shadeRect);

            _shade = shadeObject.GetComponent<Image>();
            _shade.color = new Color(0.06f, 0.12f, 0.15f, 0f);
            _shade.raycastTarget = false;
            shadeObject.SetActive(false);
        }

        public void PlayCombo(Habitat habitat, Action onImpact = null)
        {
            int index = (int)habitat;
            if (!isActiveAndEnabled || _cutIns == null || index < 0 || index >= _cutIns.Length)
            {
                return;
            }

            CutIn cutIn = _cutIns[index];
            if (cutIn == null)
            {
                return;
            }

            ResetCutIn();
            _activeCutIn = cutIn;

            RectTransform root = cutIn.Root;
            float height = root.rect.height;
            cutIn.Content.anchoredPosition = Vector2.right * root.rect.width * 0.97f;
            cutIn.Mask.padding = Vector4.zero;
            cutIn.Visibility.alpha = 1f;
            cutIn.Impact.alpha = 0.30f;
            cutIn.Streaks.localScale = new Vector3(0.65f, 0.85f, 1f);
            root.gameObject.SetActive(true);
            _shade.gameObject.SetActive(true);
            Audio.PlayComboEntry(habitat);

            _sequence = DOTween.Sequence()
                .Insert(0f, cutIn.Content.DOAnchorPos(Vector2.zero, EntryDuration).SetEase(Ease.OutCubic))
                .Insert(0f, _shade.DOFade(0.24f, 0.12f))
                .Insert(0f, cutIn.Streaks.DOScale(Vector3.one, 0.32f).SetEase(Ease.OutQuart))
                .Insert(0.04f, cutIn.Impact.DOFade(0f, 0.15f))
                .Insert(ImpactTime, cutIn.Impact.DOFade(1f, 0.025f))
                .Insert(ImpactTime + 0.025f, cutIn.Impact.DOFade(0f, 0.15f).SetEase(Ease.OutQuad))
                .InsertCallback(ImpactTime - ImpactAudioLead, Audio.PlayComboImpact)
                .InsertCallback(ImpactTime, () => onImpact?.Invoke())
                .Insert(0.34f, _shade.DOFade(0.10f, 0.20f))
                .Insert(ExitTime, DOVirtual.Float(0f, height, ExitDuration, padding =>
                {
                    cutIn.Mask.padding = new Vector4(0f, 0f, 0f, padding);
                }).SetEase(Ease.InQuad))
                .Insert(ExitTime, _shade.DOFade(0f, ExitDuration))
                .Insert(ExitTime + 0.03f, cutIn.Visibility.DOFade(0f, ExitDuration - 0.03f))
                .OnComplete(() =>
                {
                    _sequence = null;
                    ResetCutIn();
                });

            if (cutIn.Glow != null)
            {
                Color light = cutIn.Glow.color;
                light.a = 0f;
                cutIn.Glow.color = light;
                cutIn.Glow.rectTransform.localScale = Vector3.one * 0.73f;

                _sequence
                    .Insert(ImpactTime, cutIn.Glow.DOFade(0.95f, 0.025f))
                    .Insert(ImpactTime, cutIn.Glow.rectTransform.DOScale(1.12f, 0.20f).SetEase(Ease.OutQuart))
                    .Insert(ImpactTime + 0.025f, cutIn.Glow.DOFade(0f, 0.20f).SetEase(Ease.OutQuad));
            }

            if (cutIn.Animals != null)
            {
                RectTransform animals = cutIn.Animals;
                var restPosition = new Vector2(0f, height * 0.02f);
                animals.anchoredPosition = restPosition + Vector2.right * root.rect.width * 0.63f;
                animals.localScale = Vector3.one;

                _sequence
                    .Insert(0.10f, animals.DOAnchorPos(restPosition, 0.24f).SetEase(Ease.OutCubic))
                    .Insert(ImpactTime, animals.DOScale(1.06f, 0.045f).SetEase(Ease.OutCubic))
                    .Insert(ImpactTime + 0.045f, animals.DOScale(1f, 0.10f).SetEase(Ease.OutQuad));
            }
        }

        private static RectTransform CreateLayer(RectTransform parent, string layerName, Texture2D texture)
        {
            var layer = new GameObject(layerName, typeof(RectTransform), typeof(RawImage));
            var rect = (RectTransform)layer.transform;
            rect.SetParent(parent, false);
            Stretch(rect);

            var image = layer.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return rect;
        }

        private RawImage CreateGlow(RectTransform root, Vector2 size, Color accent)
        {
            RectTransform rect = CreateLayer(root, "Impact Glow", _glowTexture);
            rect.anchorMin = new Vector2(0.55f, 0.54f);
            rect.anchorMax = rect.anchorMin;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size.x * 0.94f, size.y * 0.96f);
            rect.localRotation = Quaternion.Euler(0f, 0f, 14f);

            RawImage glow = rect.GetComponent<RawImage>();
            glow.color = Color.Lerp(accent, Color.white, 0.64f);
            return glow;
        }

        private static Texture2D CreateGlowTexture()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var position = new Vector2(x, y) * (2f / (size - 1)) - Vector2.one;
                    float falloff = Mathf.Clamp01(1f - position.magnitude);
                    byte alpha = (byte)Mathf.RoundToInt(255f * falloff * falloff);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static void CreateImpact(CutIn cutIn, Vector2 size, Color accent)
        {
            var impact = new GameObject("Combo Impact", typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)impact.transform;
            rect.SetParent(cutIn.Content, false);
            Stretch(rect);
            cutIn.Streaks = rect;
            cutIn.Impact = impact.GetComponent<CanvasGroup>();
            cutIn.Impact.blocksRaycasts = false;

            AddStreak(rect, size, new Vector2(0.45f, 0.49f), new Vector2(0.91f, 0.075f), 18f, accent * new Color(1f, 1f, 1f, 0.48f));
            AddStreak(rect, size, new Vector2(0.45f, 0.49f), new Vector2(0.85f, 0.023f), 18f, Color.Lerp(accent, Color.white, 0.68f));
            AddStreak(rect, size, new Vector2(0.28f, 0.18f), new Vector2(0.32f, 0.017f), 11f, accent);
            AddStreak(rect, size, new Vector2(0.77f, 0.83f), new Vector2(0.20f, 0.019f), 29f, accent);
            AddStreak(rect, size, new Vector2(0.18f, 0.73f), new Vector2(0.12f, 0.018f), -20f, accent);
            AddStreak(rect, size, new Vector2(0.64f, 0.17f), new Vector2(0.13f, 0.013f), 5f, Color.white);
        }

        private static void AddStreak(RectTransform parent, Vector2 impactSize, Vector2 anchor, Vector2 scale, float angle, Color color)
        {
            var streak = new GameObject("Light Streak", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)streak.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.Scale(impactSize, scale);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);

            var image = streak.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void ResetCutIn()
        {
            Sequence sequence = _sequence;
            _sequence = null;
            sequence?.Kill();

            if (_activeCutIn != null)
            {
                _activeCutIn.Root.gameObject.SetActive(false);
                _activeCutIn = null;
            }

            if (_shade != null)
            {
                _shade.color = new Color(_shade.color.r, _shade.color.g, _shade.color.b, 0f);
                _shade.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            ResetCutIn();
        }

        private void OnDestroy()
        {
            if (_shade != null)
            {
                Destroy(_shade.gameObject);
            }

            if (_glowTexture != null)
            {
                Destroy(_glowTexture);
            }
        }
    }
}
