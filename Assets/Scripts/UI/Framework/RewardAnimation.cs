using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Framework
{
    internal sealed class RewardAnimation
    {
        private static readonly Color Gold = new Color32(255, 205, 83, 255);
        private readonly UIScreen owner;
        private readonly Image backdrop;
        private readonly TMP_Text title;
        private readonly Image[] sparks = new Image[12];
        private Coroutine routine;
        private Action<bool> onComplete;
        private Action<float> animate;
        private readonly Image[] inputs = new Image[3];
        private Image output;
        private TMP_Text caption;
        private Color inputColor;
        internal bool IsPlaying => routine != null;

        internal RewardAnimation(UIScreen owner, TMP_Text template)
        {
            this.owner = owner;
            var root = new GameObject("RewardAnimation", typeof(RectTransform), typeof(Image), typeof(Button));
            root.layer = owner.gameObject.layer;
            var rect = (RectTransform)root.transform;
            rect.SetParent(owner.transform.parent.parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            backdrop = root.GetComponent<Image>();
            backdrop.color = new Color32(10, 24, 39, 235);
            var skip = root.GetComponent<Button>();
            skip.transition = Selectable.Transition.None;
            skip.targetGraphic = backdrop;
            skip.onClick.AddListener(() => Finish(true));
            title = Label(template, 325, 54, Gold);
            Label(template, -390, 32, Color.white).text = "Toca para saltar";
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = Graphic<Image>(new Vector2(15, 15));
                sparks[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            root.SetActive(false);
        }

        private TMP_Text Label(TMP_Text template, float y, float fontSize, Color color)
        {
            var label = UnityEngine.Object.Instantiate(template, backdrop.transform);
            label.gameObject.SetActive(true);
            Center(label.rectTransform, new Vector2(980, 110));
            label.rectTransform.anchoredPosition = new Vector2(0, y);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 24;
            label.fontSizeMax = fontSize;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        private T Graphic<T>(Vector2 size) where T : Graphic
        {
            var obj = new GameObject(typeof(T).Name, typeof(RectTransform)) { layer = backdrop.gameObject.layer };
            obj.transform.SetParent(backdrop.transform, false);
            var graphic = obj.AddComponent<T>();
            graphic.raycastTarget = false;
            Center(graphic.rectTransform, size);
            return graphic;
        }

        private static void Center(RectTransform rect, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }

        // Split the existing chest sprite at its seam, including when it is in an atlas.
        internal void PrepareChest(Sprite sprite)
        {
            Vector4 uv = DataUtility.GetOuterUV(sprite);
            const float bodyFraction = 44f / 96f;
            const float size = 384;
            float seam = Mathf.Lerp(uv.y, uv.w, bodyFraction);
            var body = Graphic<RawImage>(new Vector2(size, size * bodyFraction));
            body.texture = sprite.texture;
            body.uvRect = Rect.MinMaxRect(uv.x, uv.y, uv.z, seam);
            var lid = Graphic<RawImage>(new Vector2(size, size * (1 - bodyFraction)));
            lid.texture = sprite.texture;
            lid.uvRect = Rect.MinMaxRect(uv.x, seam, uv.z, uv.w);
            var light = Graphic<Image>(new Vector2(274, 4));
            light.color = Gold;

            animate = t =>
            {
                float shake = Mathf.Sin(t * 40) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .5f));
                float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, .74f, t));
                float y = 18 * shake;
                body.rectTransform.anchoredPosition = new Vector2(0, y - body.rectTransform.sizeDelta.y / 2);
                lid.rectTransform.anchoredPosition = new Vector2(0, y + lid.rectTransform.sizeDelta.y / 2 + lift * 94);
                lid.rectTransform.localRotation = Quaternion.Euler(0, 0, shake * 5);
                lid.rectTransform.localScale = new Vector3(1, 1 - lift * .38f, 1);
                light.rectTransform.sizeDelta = new Vector2(274, lift * 84);
                light.rectTransform.anchoredPosition = new Vector2(0, y + lift * 42);
                Burst(Mathf.InverseLerp(.48f, 1, t), Gold);
            };
        }

        internal void PlayChest(int count, Action<bool> complete)
        {
            title.text = count == 1 ? "Abriendo cofre" : $"Abriendo {count} cofres";
            Play(1.15f, complete);
        }

        internal void PrepareFusion()
        {
            title.text = "Fusión completada";
            for (int i = 0; i < inputs.Length; i++)
            {
                inputs[i] = Graphic<Image>(new Vector2(188, 188));
                inputs[i].preserveAspect = true;
            }
            output = Graphic<Image>(new Vector2(310, 310));
            output.preserveAspect = true;
            caption = Label(title, -240, 42, Gold);
            animate = t =>
            {
                float merge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, .48f, t));
                for (int i = 0; i < inputs.Length; i++)
                {
                    inputs[i].rectTransform.anchoredPosition = new Vector2((i - 1) * 268 * (1 - merge), 0);
                    inputs[i].rectTransform.localScale = Vector3.one * (1 - merge);
                    inputs[i].color = Color.Lerp(Color.white, inputColor, merge);
                }
                float reveal = Mathf.InverseLerp(.44f, .66f, t);
                output.rectTransform.localScale = Vector3.one * (reveal + .16f * Mathf.Sin(reveal * Mathf.PI));
                caption.alpha = reveal;
                Burst(Mathf.InverseLerp(.42f, .86f, t), caption.color);
            };
        }

        internal void PlayFusion(Sprite icon, string name, Color source, Color result)
        {
            if (icon == null) return;
            foreach (var input in inputs)
                input.sprite = icon;
            output.sprite = icon;
            caption.text = name;
            caption.color = result;
            inputColor = source;
            Play(1.45f, null);
        }

        private void Burst(float t, Color color)
        {
            color.a = Mathf.Sin(t * Mathf.PI);
            for (int i = 0; i < sparks.Length; i++)
            {
                float angle = i * Mathf.PI * 2 / sparks.Length;
                var spark = sparks[i];
                spark.color = color;
                spark.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (120 + 245 * t);
                spark.rectTransform.localScale = Vector3.one * (1 - t * .6f);
            }
        }

        private void Play(float duration, Action<bool> complete)
        {
            Cancel();
            onComplete = complete;
            backdrop.transform.SetAsLastSibling();
            backdrop.gameObject.SetActive(true);
            routine = owner.StartCoroutine(Animate(duration));
        }

        private IEnumerator Animate(float duration)
        {
            float elapsed = 0;
            while (elapsed < duration)
            {
                animate(elapsed / duration);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            routine = null;
            Finish(false);
        }

        private void Finish(bool skipped)
        {
            var callback = onComplete;
            Cancel();
            callback?.Invoke(skipped);
        }

        internal void Cancel()
        {
            if (routine != null) owner.StopCoroutine(routine);
            routine = null;
            onComplete = null;
            backdrop.gameObject.SetActive(false);
        }

        internal void Destroy()
        {
            if (backdrop != null) UnityEngine.Object.Destroy(backdrop.gameObject);
        }
    }
}
