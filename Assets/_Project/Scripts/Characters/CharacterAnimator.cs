using UnityEngine;

namespace DesiDrift.Characters
{
    /// <summary>
    /// Module 5: drives the cockpit / podium character Animator.
    ///
    /// Rig spec for the artist (all 8 characters share it):
    /// - Humanoid rig, 6,000-8,000 triangles, 1 material + 1 face texture.
    /// - Bones: Hips, Spine, Chest, Neck, Head, Shoulder/Arm/Forearm/Hand L+R,
    ///   Thigh/Shin/Foot L+R. Sheru uses the same rig with a quadruped pose
    ///   baked into the clips, not a different skeleton.
    /// - Animator parameters (exact names, all triggers unless noted):
    ///   Win, Lose, Takedown, Nitro, Crash, Cheer (triggers),
    ///   Speed (float, 0-1), IsDriving (bool), IsCelebrating (bool).
    /// - Clips: Idle, Drive, Win, Lose, Takedown, Nitro, Crash, Cheer.
    ///   If a clip is missing the call is a safe no-op and logs a warning,
    ///   so a placeholder rig never crashes a race.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform cockpitSeat;

        public Animator Animator => animator;
        public bool HasAnimator => animator != null;

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
        }

        public void SeatInCockpit()
        {
            if (cockpitSeat == null) return;
            transform.SetParent(cockpitSeat, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void SetDriving(bool driving) => SetBool("IsDriving", driving);
        public void SetSpeed(float normalizedSpeed) => SetFloat("Speed", Mathf.Clamp01(normalizedSpeed));
        public void SetCelebrating(bool celebrating) => SetBool("IsCelebrating", celebrating);

        public void PlayWin() => PlayTrigger("Win");
        public void PlayLose() => PlayTrigger("Lose");
        public void PlayTakedown() => PlayTrigger("Takedown");
        public void PlayNitro() => PlayTrigger("Nitro");
        public void PlayCrash() => PlayTrigger("Crash");
        public void PlayCheer() => PlayTrigger("Cheer");
        public void PlayIdle() => PlayTrigger("Idle");

        private void PlayTrigger(string triggerName)
        {
            if (animator == null) return;
            if (!HasParameter(triggerName, AnimatorControllerParameterType.Trigger))
            {
                Debug.LogWarning($"[CharacterAnimator] Animator is missing trigger '{triggerName}'. Add it to the Animator Controller.");
                return;
            }
            animator.SetTrigger(triggerName);
        }

        private void SetBool(string name, bool value)
        {
            if (animator == null) return;
            if (!HasParameter(name, AnimatorControllerParameterType.Bool)) return;
            animator.SetBool(name, value);
        }

        private void SetFloat(string name, float value)
        {
            if (animator == null) return;
            if (!HasParameter(name, AnimatorControllerParameterType.Float)) return;
            animator.SetFloat(name, value);
        }

        private bool HasParameter(string name, AnimatorControllerParameterType type)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return false;
            foreach (var parameter in animator.parameters)
                if (parameter.name == name && parameter.type == type) return true;
            return false;
        }
    }
}
