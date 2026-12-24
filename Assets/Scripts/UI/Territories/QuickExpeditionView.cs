using System;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Offline;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Territories
{
    public sealed class QuickExpeditionView : MonoBehaviour
    {
        private Button launch;
        private Button travel;
        private TMP_Text launchLabel;
        private RectTransform overlay;
        private TMP_Text summary;
        private Button confirm;
        private TMP_Text cancelLabel;
        private QuickExpedition.Preview pending;
        private float nextRefresh;
        private float previousTimeScale;
        private bool pausedForDialog;
        private float travelCenter;

        internal void Initialize(Button travelButton, TMP_Text fontSource)
        {
            travel = travelButton;
            if (travel == null || fontSource == null)
                return;

            Canvas canvas = travel.GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas == null)
                return;

            var travelRect = (RectTransform)travel.transform;
            travelCenter = travelRect.anchoredPosition.y;
            launch = CloneButton(travel, travelRect.parent, "Exploración rápida", Open);
            launchLabel = launch.GetComponentInChildren<TMP_Text>(true);
            if (launchLabel != null)
                launchLabel.fontSize = 25f;

            var launchRect = (RectTransform)launch.transform;
            launchRect.anchoredPosition = travelRect.anchoredPosition - new Vector2(0f, 52f);
            launchRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 82f);

            overlay = CreateImage("QuickExpeditionDialog", ResponsiveCombatLayout.ContentParent(canvas), new Color32(8, 17, 25, 212));
            Place(overlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dialogCanvas = overlay.gameObject.AddComponent<Canvas>();
            dialogCanvas.overrideSorting = true;
            dialogCanvas.sortingOrder = canvas.sortingOrder + 100;
            overlay.gameObject.AddComponent<GraphicRaycaster>();

            RectTransform card = CreateImage("Panel", overlay, new Color32(35, 60, 77, 255));
            Place(card, new Vector2(0.07f, 0.5f), new Vector2(0.93f, 0.5f),
                new Vector2(0f, -360f), new Vector2(0f, 360f));

            TMP_Text title = CreateText(fontSource, card, "Exploración rápida", 43f, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0f, 1f), Vector2.one,
                new Vector2(28f, -101f), new Vector2(-28f, -24f));

            summary = CreateText(fontSource, card, string.Empty, 31f, TextAlignmentOptions.TopLeft);
            Place(summary.rectTransform, Vector2.zero, Vector2.one,
                new Vector2(48f, 140f), new Vector2(-48f, -122f));

            Button cancel = CloneButton(travel, card, "Cancelar", Close);
            cancelLabel = cancel.GetComponentInChildren<TMP_Text>(true);
            if (cancel.image != null)
                cancel.image.color = new Color32(92, 120, 138, 255);
            Place((RectTransform)cancel.transform, Vector2.zero, new Vector2(0.5f, 0f),
                new Vector2(48f, 34f), new Vector2(-12f, 114f));

            confirm = CloneButton(travel, card, "Confirmar y aplicar", Confirm);
            Place((RectTransform)confirm.transform, new Vector2(0.5f, 0f), new Vector2(1f, 0f),
                new Vector2(12f, 34f), new Vector2(-48f, 114f));
            overlay.gameObject.SetActive(false);
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + 1f;
            Refresh();
        }

        internal void Refresh()
        {
            if (launch == null)
                return;

            bool supported = TerritoryManager.Instance?.ActiveTerritory?.TerritoryId ==
                OfflineExpeditionSimulator.SupportedTerritoryId;
            launch.gameObject.SetActive(supported);
            var travelRect = (RectTransform)travel.transform;
            travelRect.anchoredPosition = new Vector2(travelRect.anchoredPosition.x, travelCenter + (supported ? 48f : 0f));

            TimeSpan remaining = QuickExpedition.Remaining(SaveManager.Instance?.CurrentSave);
            launch.interactable = supported && remaining == TimeSpan.Zero;
            if (launchLabel != null)
            {
                long minutes = (long)Math.Ceiling(remaining.TotalMinutes);
                launchLabel.text = remaining > TimeSpan.Zero
                    ? $"Recarga {minutes / 60} h {minutes % 60:00} m"
                    : "Exploración rápida";
            }
        }

        private void Open()
        {
            if (QuickExpedition.Remaining(SaveManager.Instance?.CurrentSave) > TimeSpan.Zero)
            {
                Refresh();
                return;
            }

            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            pausedForDialog = true;
            if (cancelLabel != null)
                cancelLabel.text = "Cancelar";
            if (QuickExpedition.TryPreview(QuickExpedition.PlayerHours, out pending, out string error))
            {
                bool hasVictories = pending.Report.WavesCleared > 0 || pending.Report.FarmVictories > 0;
                summary.text = QuickExpedition.Describe(pending) + (hasVictories
                    ? "\n\nAl confirmar, recibirás los recursos y empezará la recarga de 24 h."
                    : "\n\nMejora tu formación y vuelve a intentarlo. La exploración sigue disponible.");
                confirm.interactable = hasVictories;
            }
            else
            {
                summary.text = error;
                confirm.interactable = false;
            }
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
        }

        private void Confirm()
        {
            if (pending == null)
                return;

            if (!QuickExpedition.TryApply(pending, out string error))
            {
                summary.text = error;
                confirm.interactable = false;
                return;
            }

            summary.text = QuickExpedition.Describe(pending, applied: true) + "\n\nRecarga iniciada.";
            pending = null;
            confirm.interactable = false;
            if (cancelLabel != null)
                cancelLabel.text = "Cerrar";
            Refresh();
        }

        private void Close()
        {
            pending = null;
            if (overlay != null)
                overlay.gameObject.SetActive(false);
            if (pausedForDialog)
            {
                if (Time.timeScale == 0f)
                    Time.timeScale = previousTimeScale;
                pausedForDialog = false;
            }
        }

        private void OnDisable() => Close();

        private void OnDestroy()
        {
            if (overlay != null)
                Destroy(overlay.gameObject);
        }

        private static RectTransform CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        private static TMP_Text CreateText(TMP_Text source, Transform parent, string content, float size,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TMP_Text text = go.GetComponent<TextMeshProUGUI>();
            text.font = source.font;
            text.color = new Color32(255, 240, 212, 255);
            text.fontSize = size;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        private static Button CloneButton(Button source, Transform parent, string caption, UnityEngine.Events.UnityAction action)
        {
            Button button = Instantiate(source, parent);
            button.name = caption;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = caption;
            return button;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
