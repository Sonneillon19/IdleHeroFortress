using System.Collections.Generic;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.UI.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI
{
    public sealed class WaveRewardsScreen : UIScreen
    {
        internal const string Id = "wave_rewards";
        public override string ScreenId => Id;
        private static readonly Color Gold = new Color32(255, 199, 82, 255);
        private static readonly Color Ink = new Color32(21, 40, 55, 255);
        private static readonly Color Panel = new Color32(53, 81, 102, 255);
        private static readonly Color Mint = new Color32(131, 230, 170, 255);

        private sealed class Row
        {
            internal TMP_Text Wave;
            internal TMP_Text Prize;
            internal RawImage Preview;
            internal Image Item;
            internal Button Action;
            internal TMP_Text Status;
        }

        private readonly List<Row> rows = new();
        private TMP_Text title;
        private TMP_Text progress;
        private TerritoryDefinition territory;
        private WaveReward[] rewards;
        private Texture2D outfits;
        private Texture2D frames;

        internal static Rect FrameRect(int frame) =>
            new Rect((frame - 1) % 2 * .5f, frame <= 2 ? .5f : 0f, .5f, .5f);

        internal void Build(TMP_Text template, Texture2D outfitAtlas, Texture2D frameAtlas)
        {
            outfits = outfitAtlas;
            frames = frameAtlas;
            gameObject.AddComponent<Image>().color = Ink;
            title = ProfileScreen.MakeLabel(template, transform, "", 150, 4, 780, 72, 42);
            title.color = Gold;
            progress = ProfileScreen.MakeLabel(template, transform, "", 16, 76, 1048, 54, 30);
            ButtonAt(template, "‹", 16, 10, 124).onClick.AddListener(() => Select(-1));
            ButtonAt(template, "›", 940, 10, 124).onClick.AddListener(() => Select(1));
        }

        private Button ButtonAt(TMP_Text template, string text, int x, int y, int width)
        {
            var background = ProfileScreen.Box(transform, text, x, y, width, 66, Panel);
            ProfileScreen.MakeLabel(template, background.transform, text, 2, 0, width - 4, 66, 38);
            return background.gameObject.AddComponent<Button>();
        }

        private Row CreateRow(int index)
        {
            var panel = ProfileScreen.Box(transform, "WaveReward", 16, 134 + 78 * index, 1048, 74, Panel);
            var parent = panel.transform;
            var preview = new GameObject("Preview", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            ProfileScreen.Place(preview.rectTransform, parent, 174, 4, 66, 66);
            preview.raycastTarget = false;
            var row = new Row
            {
                Wave = ProfileScreen.MakeLabel(title, parent, "", 6, 0, 160, 74, 32),
                Prize = ProfileScreen.MakeLabel(title, parent, "", 248, 0, 536, 74, 32),
                Preview = preview,
                Item = ProfileScreen.Box(parent, "Equipment", 174, 4, 66, 66, Color.white)
            };
            row.Item.preserveAspect = true;
            row.Item.raycastTarget = false;
            row.Item.rectTransform.pivot = new Vector2(.5f, .5f);
            row.Item.rectTransform.anchoredPosition = new Vector2(207, -37);
            row.Prize.alignment = TextAlignmentOptions.Left;
            var action = ProfileScreen.Box(parent, "Claim", 792, 5, 248, 64, Gold);
            row.Action = action.gameObject.AddComponent<Button>();
            row.Action.onClick.AddListener(() => Claim(index));
            row.Status = ProfileScreen.MakeLabel(title, action.transform, "", 4, 0, 240, 64, 30);
            return row;
        }

        protected override void OnOpen()
        {
            EventBus.Subscribe<TerritoryProgressChangedEvent>(OnProgress);
            EventBus.Subscribe<TerritoryUnlockedEvent>(OnUnlock);
            Choose(TerritoryManager.Instance?.ActiveTerritory);
        }

        protected override void OnClose()
        {
            EventBus.Unsubscribe<TerritoryProgressChangedEvent>(OnProgress);
            EventBus.Unsubscribe<TerritoryUnlockedEvent>(OnUnlock);
        }

        private void OnProgress(TerritoryProgressChangedEvent change)
        {
            if (change.TerritoryId == territory?.TerritoryId) Refresh();
        }

        private void OnUnlock(TerritoryUnlockedEvent change) => Refresh();

        private void Select(int step)
        {
            var list = TerritoryManager.Instance?.Database?.Territories;
            if (list == null || list.Count == 0) return;
            int index = list.IndexOf(territory);
            for (int i = 0; i < list.Count; i++)
            {
                index = (index + step + list.Count) % list.Count;
                if (list[index] == null) continue;
                Choose(list[index]);
                Refresh();
                return;
            }
        }

        private void Choose(TerritoryDefinition selected)
        {
            territory = selected;
            if (territory == null) return;
            title.text = territory.DisplayName;
            rewards = WaveRewards.For(territory);
            for (int i = 0; i < rewards.Length; i++)
            {
                if (i == rows.Count) rows.Add(CreateRow(i));
                var row = rows[i];
                var reward = rewards[i];
                row.Wave.text = reward.Wave.ToString("N0");
                row.Prize.text = reward.Label;
                row.Item.sprite = reward.Item?.Icon;
                row.Item.enabled = row.Item.sprite != null || reward.Gems > 0;
                row.Item.color = reward.Gems > 0 ? new Color32(118, 225, 255, 255) : Color.white;
                row.Item.rectTransform.sizeDelta = reward.Gems > 0 ? new Vector2(30, 30) : new Vector2(66, 66);
                row.Item.rectTransform.localRotation = Quaternion.Euler(0, 0, reward.Gems > 0 ? 45 : 0);
                row.Preview.enabled = reward.Frame > 0 || reward.Outfit > 0;
                row.Preview.texture = reward.Frame > 0 ? frames : outfits;
                row.Preview.uvRect = reward.Frame > 0 ? FrameRect(reward.Frame) :
                    new Rect(reward.Outfit % 2 * .5f, .5f, .5f, .5f);
                row.Prize.color = reward.Gems > 0 ? new Color32(118, 225, 255, 255) : Gold;
            }
        }

        protected override void OnRefresh()
        {
            var save = SaveManager.Instance?.CurrentSave;
            if (save == null || territory == null) return;
            var state = save.GetTerritoryProgress(territory.TerritoryId);
            var previous = TerritoryManager.Instance?.Database?.Previous(territory);
            progress.text = state?.IsUnlocked == true
                ? $"Premios de oleada   ·   Récord {state.HighestWaveReached:N0}"
                : $"Supera la oleada {TerritoryDatabase.RequiredClearedWave:N0} en {previous?.DisplayName}";
            for (int i = 0; i < rewards.Length; i++)
            {
                var row = rows[i];
                bool claimed = WaveRewards.Claimed(save, territory, rewards[i].Wave);
                bool available = WaveRewards.Available(save, territory, rewards[i].Wave);
                row.Action.interactable = available;
                row.Action.image.color = available ? Gold : Ink;
                row.Status.text = claimed ? "Reclamado" : available ? "Reclamar" : "Bloqueado";
                row.Status.color = claimed ? Mint : available ? Ink : Color.gray;
                row.Wave.color = claimed ? Mint : Color.white;
            }
        }

        private void Claim(int index)
        {
            if (!WaveRewards.TryClaim(territory, rewards[index].Wave))
            {
                progress.text = "No se pudo guardar el premio. Vuelve a intentarlo.";
                return;
            }
            Refresh();
            if (rewards[index].Frame > 0 || rewards[index].Outfit > 0)
                progress.text = "Desbloqueado. Personaliza tu avatar en Perfil.";
        }
    }
}
