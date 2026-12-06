using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DesiDrift.Data;
using DesiDrift.Modes;
using DesiDrift.UI;

namespace DesiDrift.Career
{
    public enum NodeState { Locked, Available, Completed, Perfect }

    /// <summary>
    /// Builds the career node map at runtime from CareerManager seasons.
    /// One row per season (season header + horizontal node strip), one node
    /// per event. Node visuals: locked = grey + lock icon, available =
    /// marigold, completed = green, perfect (3 stars) = gold. No prefab is
    /// strictly required: if nodePrefab is null a button is built in code.
    /// </summary>
    public class CareerMapUI : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField] private Transform contentRoot;
        [SerializeField] private GameObject nodePrefab;
        [SerializeField] private GameObject seasonHeaderPrefab;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private TMP_Text totalStarsText;

        [Header("Node colours")]
        [SerializeField] private Color lockedColour = new Color(0.45f, 0.45f, 0.5f);
        [SerializeField] private Color availableColour = new Color(0.95f, 0.62f, 0.10f);
        [SerializeField] private Color completedColour = new Color(0.20f, 0.70f, 0.35f);
        [SerializeField] private Color perfectColour = new Color(0.95f, 0.80f, 0.15f);

        private readonly List<GameObject> _spawned = new List<GameObject>();

        private void OnEnable() => BuildMap();
        private void OnDisable() => ClearMap();

        public void BuildMap()
        {
            ClearMap();
            var career = CareerManager.Instance;
            if (career == null || contentRoot == null) return;
            if (totalStarsText != null)
                totalStarsText.text = $"★ {career.GetTotalStars()} / {career.GetMaxStars()}";

            foreach (var season in career.Seasons)
            {
                BuildSeasonHeader(season, career);
                foreach (var ev in season.events) BuildNode(ev, career);
            }
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
        }

        private void BuildSeasonHeader(CareerSeasonDefinition season, CareerManager career)
        {
            GameObject header;
            if (seasonHeaderPrefab != null) header = Instantiate(seasonHeaderPrefab, contentRoot);
            else
            {
                header = new GameObject($"SeasonHeader_{season.seasonNumber}");
                header.transform.SetParent(contentRoot, false);
                var bg = header.AddComponent<Image>();
                bg.color = UIStyleGuide.DeepMountainBlue;
                var label = new GameObject("Label").AddComponent<TextMeshProUGUI>();
                label.transform.SetParent(header.transform, false);
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(16, 0);
                label.rectTransform.offsetMax = new Vector2(-16, 0);
                label.fontSize = 28;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.text = season.displayName;
                var rt = header.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(0, 72);
                var layout = header.AddComponent<LayoutElement>();
                layout.preferredHeight = 72;
            }
            var headerText = header.GetComponentInChildren<TextMeshProUGUI>();
            bool unlocked = career.IsSeasonUnlocked(season.seasonNumber);
            if (headerText != null)
            {
                string lang = LocalizationSystem.CurrentLanguage;
                string name = lang == "hi" && !string.IsNullOrEmpty(season.displayNameHi) ? season.displayNameHi : season.displayName;
                headerText.text = unlocked
                    ? $"Season {season.seasonNumber} — {name}  ★ {career.GetSeasonStars(season.seasonNumber)}/{season.MaxStars}  • Class {season.requiredCarClass}"
                    : $"Season {season.seasonNumber} — {name}  🔒 {season.starsToUnlock}★ needed";
            }
            _spawned.Add(header);
        }

        private void BuildNode(RaceEventData ev, CareerManager career)
        {
            NodeState state = GetNodeState(ev, career);
            GameObject node = nodePrefab != null
                ? Instantiate(nodePrefab, contentRoot)
                : CreateNodeObject(ev);
            node.name = $"Node_{ev.eventId}";

            var button = node.GetComponent<Button>() ?? node.AddComponent<Button>();
            button.interactable = state != NodeState.Locked;
            var image = node.GetComponent<Image>();
            if (image != null) image.color = ColourFor(state);

            var texts = node.GetComponentsInChildren<TextMeshProUGUI>();
            if (texts.Length > 0) texts[0].text = state == NodeState.Locked ? "🔒" : ev.displayName;
            if (texts.Length > 1)
            {
                int stars = career.GetStars(ev.eventId);
                texts[1].text = state == NodeState.Locked ? $"Class {ev.requiredClass}" : StarString(stars);
            }
            var bossTag = node.transform.Find("BossTag");
            if (bossTag != null) bossTag.gameObject.SetActive(ev.isBossRace);

            var captured = ev;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => OnNodeClicked(captured));
            _spawned.Add(node);
        }

        private GameObject CreateNodeObject(RaceEventData ev)
        {
            var node = new GameObject("Node");
            node.transform.SetParent(contentRoot, false);
            var rt = node.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 96);
            node.AddComponent<Image>();
            node.AddComponent<LayoutElement>().preferredHeight = 96;
            var title = new GameObject("Title").AddComponent<TextMeshProUGUI>();
            title.transform.SetParent(node.transform, false);
            title.rectTransform.anchorMin = new Vector2(0, 0.5f);
            title.rectTransform.anchorMax = new Vector2(0.7f, 1f);
            title.rectTransform.offsetMin = new Vector2(16, 8);
            title.rectTransform.offsetMax = new Vector2(-8, -8);
            title.fontSize = 26;
            title.alignment = TextAlignmentOptions.MidlineLeft;
            var stars = new GameObject("Stars").AddComponent<TextMeshProUGUI>();
            stars.transform.SetParent(node.transform, false);
            stars.rectTransform.anchorMin = new Vector2(0.7f, 0f);
            stars.rectTransform.anchorMax = new Vector2(1f, 1f);
            stars.rectTransform.offsetMin = new Vector2(0, 8);
            stars.rectTransform.offsetMax = new Vector2(-16, -8);
            stars.fontSize = 26;
            stars.alignment = TextAlignmentOptions.MidlineRight;
            return node;
        }

        public static NodeState GetNodeState(RaceEventData ev, CareerManager career)
        {
            if (!career.IsEventUnlocked(ev)) return NodeState.Locked;
            int stars = career.GetStars(ev.eventId);
            if (stars >= 3) return NodeState.Perfect;
            if (stars > 0) return NodeState.Completed;
            return NodeState.Available;
        }

        public static string StarString(int stars)
        {
            if (stars <= 0) return "☆☆☆";
            return new string('★', stars) + new string('☆', 3 - stars);
        }

        private static Color ColourFor(NodeState state) => state switch
        {
            NodeState.Locked => new Color(0.45f, 0.45f, 0.5f),
            NodeState.Available => new Color(0.95f, 0.62f, 0.10f),
            NodeState.Completed => new Color(0.20f, 0.70f, 0.35f),
            NodeState.Perfect => new Color(0.95f, 0.80f, 0.15f),
            _ => Color.white
        };

        private void OnNodeClicked(RaceEventData ev)
        {
            var modes = GameModeManager.Instance;
            if (modes != null) modes.StartCareerEvent(ev);
            else UIManager.Instance?.ShowToast(LocalizationSystem.Get("career_no_manager"));
        }

        private void ClearMap()
        {
            foreach (var go in _spawned) if (go != null) Destroy(go);
            _spawned.Clear();
        }
    }
}
