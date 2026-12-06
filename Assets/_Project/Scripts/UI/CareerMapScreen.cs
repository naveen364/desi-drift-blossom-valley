using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DesiDrift.Career;
using DesiDrift.Core;

namespace DesiDrift.UI
{
    /// <summary>Career map screen: hosts CareerMapUI, back button, total stars, star-milestone claim.</summary>
    public class CareerMapScreen : BaseScreen
    {
        [SerializeField] private CareerMapUI careerMapUI;
        [SerializeField] private Button backButton;
        [SerializeField] private Button claimMilestonesButton;
        [SerializeField] private TMP_Text totalStarsText;
        [SerializeField] private TMP_Text milestoneText;

        private void Awake()
        {
            if (UIManager.Instance != null) UIManager.Instance.RegisterScreen(this, stateForThisScreen);
        }

        private void Start()
        {
            backButton?.onClick.AddListener(() => GoTo(GameState.MainMenu));
            claimMilestonesButton?.onClick.AddListener(ClaimMilestones);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            careerMapUI?.BuildMap();
            RefreshMilestones();
        }

        private void RefreshMilestones()
        {
            var career = CareerManager.Instance;
            var rewards = RewardsManager.Instance;
            if (career == null || rewards == null) return;
            if (totalStarsText != null) totalStarsText.text = $"★ {career.GetTotalStars()} / {career.GetMaxStars()}";
            var claimable = rewards.GetStarMilestoneRewards(career.GetTotalStars());
            if (milestoneText != null)
                milestoneText.text = claimable.Count > 0
                    ? $"{claimable.Count} {LocalizationSystem.Get("rewards")} ready!"
                    : string.Empty;
            if (claimMilestonesButton != null) claimMilestonesButton.interactable = claimable.Count > 0;
        }

        private void ClaimMilestones()
        {
            var career = CareerManager.Instance;
            var rewards = RewardsManager.Instance;
            if (career == null || rewards == null) return;
            var claimed = rewards.ClaimStarMilestones(career.GetTotalStars());
            if (claimed.Count > 0)
                UIManager.Instance?.ShowToast(string.Join(", ", claimed.ConvertAll(r => r.label)));
            RefreshMilestones();
        }
    }
}
