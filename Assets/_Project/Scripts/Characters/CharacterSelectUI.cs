using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DesiDrift.Core;
using DesiDrift.Data;
using DesiDrift.Services;

namespace DesiDrift.Characters
{
    /// <summary>
    /// Module 5: character-select screen. Grid of character cards, detail panel,
    /// unlock by coins or shards, secret characters show their condition until met.
    /// Wire the serialized fields in the character-select scene/panel.
    /// </summary>
    public class CharacterSelectUI : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private CharacterDatabase characterDatabase;
        [SerializeField] private CharacterAbilitySystem abilitySystem;

        [Header("List")]
        [SerializeField] private Transform cardContainer;
        [SerializeField] private GameObject cardPrefab;

        [Header("Detail panel")]
        [SerializeField] private Image portraitImage;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI bioText;
        [SerializeField] private TextMeshProUGUI catchphraseText;
        [SerializeField] private TextMeshProUGUI abilityNameText;
        [SerializeField] private TextMeshProUGUI abilityDescriptionText;
        [SerializeField] private TextMeshProUGUI unlockText;
        [SerializeField] private TextMeshProUGUI coinsText;
        [SerializeField] private TextMeshProUGUI shardsText;

        [Header("Buttons")]
        [SerializeField] private Button selectButton;
        [SerializeField] private Button unlockCoinsButton;
        [SerializeField] private Button unlockShardsButton;

        private List<CharacterData> _characters = new List<CharacterData>();
        private CharacterData _selected;
        private readonly List<GameObject> _spawnedCards = new List<GameObject>();

        private void Awake()
        {
            if (characterDatabase == null) characterDatabase = ScriptableObject.CreateInstance<CharacterDatabase>();
        }

        private void Start()
        {
            _characters = new List<CharacterData>(characterDatabase.AllCharacters);
            if (selectButton != null) selectButton.onClick.AddListener(SelectCurrent);
            if (unlockCoinsButton != null) unlockCoinsButton.onClick.AddListener(UnlockCurrentWithCoins);
            if (unlockShardsButton != null) unlockShardsButton.onClick.AddListener(UnlockCurrentWithShards);
            BuildCards();
            string selectedId = "chai_chacha";
            if (ServiceLocator.TryGet<ISaveService>(out var save)) selectedId = save.Data.selectedCharacterId;
            var initial = _characters.Find(c => c.characterId == selectedId) ?? _characters[0];
            ShowCharacter(initial);
            RefreshCurrencyUI();
        }

        private void BuildCards()
        {
            if (cardContainer == null || cardPrefab == null) return;
            foreach (var old in _spawnedCards) Destroy(old);
            _spawnedCards.Clear();
            foreach (var character in _characters)
            {
                var card = Instantiate(cardPrefab, cardContainer);
                _spawnedCards.Add(card);
                var captured = character;
                var button = card.GetComponent<Button>() ?? card.GetComponentInChildren<Button>();
                if (button != null) button.onClick.AddListener(() => ShowCharacter(captured));
                var label = card.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = character.displayName;
                var image = card.GetComponentInChildren<Image>();
                if (image != null && character.icon != null) image.sprite = character.icon;
            }
        }

        public void ShowCharacter(CharacterData character)
        {
            if (character == null) return;
            _selected = character;
            bool owned = IsOwned(character);
            bool secretLocked = character.isSecretUnlock && !characterDatabase.IsSecretConditionMet(character.characterId);

            if (portraitImage != null) portraitImage.sprite = character.portrait ?? character.icon;
            if (nameText != null) nameText.text = character.displayName;
            if (bioText != null) bioText.text = character.bio;
            if (catchphraseText != null) catchphraseText.text = $"\"{character.catchphrase}\"";
            if (abilityNameText != null) abilityNameText.text = character.passiveAbilityId;
            if (abilityDescriptionText != null) abilityDescriptionText.text = character.passiveDescription;
            if (unlockText != null)
            {
                if (owned) unlockText.text = "OWNED";
                else if (secretLocked) unlockText.text = $"SECRET - win {10 - characterDatabase.TotalRaceWins} more races to reveal Sheru";
                else if (character.unlockCostCoins > 0) unlockText.text = $"{character.unlockCostCoins:N0} coins or {character.shardCost} shards";
                else unlockText.text = $"{character.shardCost} shards";
            }
            if (selectButton != null) selectButton.gameObject.SetActive(owned);
            if (unlockCoinsButton != null) unlockCoinsButton.gameObject.SetActive(!owned && !secretLocked && character.unlockCostCoins > 0);
            if (unlockShardsButton != null) unlockShardsButton.gameObject.SetActive(!owned && !secretLocked && character.shardCost > 0);
            if (shardsText != null) shardsText.text = $"{characterDatabase.GetShardCount(character.characterId)} / {character.shardCost} shards";
            RefreshCurrencyUI();
        }

        public bool IsOwned(CharacterData character)
        {
            if (character == null) return false;
            if (!ServiceLocator.TryGet<ISaveService>(out var save)) return character.characterId == "chai_chacha";
            return save.Data.ownedCharacterIds.Contains(character.characterId);
        }

        public void SelectCurrent()
        {
            if (_selected == null || !IsOwned(_selected)) return;
            if (abilitySystem != null) abilitySystem.EquipCharacter(_selected.characterId);
            else if (ServiceLocator.TryGet<ISaveService>(out var save))
            {
                save.Data.selectedCharacterId = _selected.characterId;
                _ = save.SaveAsync();
            }
            if (nameText != null) nameText.text = $"{_selected.displayName}  •  SELECTED";
        }

        public void UnlockCurrentWithCoins()
        {
            if (_selected == null) return;
            if (!ServiceLocator.TryGet<IEconomyService>(out var economy)) return;
            if (!ServiceLocator.TryGet<ISaveService>(out var save)) return;
            if (_selected.isSecretUnlock && !characterDatabase.IsSecretConditionMet(_selected.characterId)) return;
            if (!economy.SpendCoins(_selected.unlockCostCoins, $"unlock_character_{_selected.characterId}"))
            {
                Debug.LogWarning("[CharacterSelect] Not enough coins.");
                return;
            }
            save.Data.ownedCharacterIds.Add(_selected.characterId);
            _ = save.SaveAsync();
            ShowCharacter(_selected);
        }

        public void UnlockCurrentWithShards()
        {
            if (_selected == null) return;
            if (_selected.isSecretUnlock && !characterDatabase.IsSecretConditionMet(_selected.characterId)) return;
            if (!characterDatabase.SpendShards(_selected.characterId, _selected.shardCost))
            {
                Debug.LogWarning("[CharacterSelect] Not enough shards.");
                return;
            }
            if (!ServiceLocator.TryGet<ISaveService>(out var save)) return;
            save.Data.ownedCharacterIds.Add(_selected.characterId);
            _ = save.SaveAsync();
            ShowCharacter(_selected);
        }

        private void RefreshCurrencyUI()
        {
            if (!ServiceLocator.TryGet<IEconomyService>(out var economy)) return;
            if (coinsText != null) coinsText.text = economy.Coins.ToString("N0");
        }
    }
}
