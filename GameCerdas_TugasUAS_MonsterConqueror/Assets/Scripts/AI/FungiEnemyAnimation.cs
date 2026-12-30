using UnityEngine;

namespace MonsterConqueror.AI
{
    /// <summary>Plays authored Fungi boss attacks and gives unrigged Fungi enemies a procedural strike.</summary>
    [DisallowMultipleComponent]
    public sealed class FungiEnemyAnimation : MonoBehaviour
    {
        private static readonly int AttackState = Animator.StringToHash("Base Layer.Attack");
        private Transform visual;
        private Animator animator;
        private Vector3 basePosition;
        private Quaternion baseRotation;
        private Vector3 baseScale;
        private float attackStarted = float.NegativeInfinity;
        private float attackDuration;
        private bool authoredAttack;

        public void Bind(Transform model)
        {
            visual = model;
            if (visual == null) return;
            animator = visual.GetComponentInChildren<Animator>(true);
            basePosition = visual.localPosition;
            baseRotation = visual.localRotation;
            baseScale = visual.localScale;
            authoredAttack = animator != null && animator.runtimeAnimatorController != null &&
                animator.HasState(0, AttackState);
        }

        public void PlayAttack(float windup = 0f)
        {
            if (visual == null) return;
            if (authoredAttack)
            {
                animator.Play(AttackState, 0, 0f);
                attackStarted = Time.time;
                attackDuration = Mathf.Max(0.35f, FindAttackLength());
                return;
            }

            // The Sporeling and Capmauler models have no rigged clips, so animate
            // their full silhouette with a quick lean, lunge, squash and recovery.
            attackStarted = Time.time;
            attackDuration = Mathf.Clamp(windup > 0f ? windup + 0.22f : 0.5f, 0.42f, 0.8f);
        }

        private float FindAttackLength()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return 0.6f;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                if (clip != null && clip.name == "Attack") return clip.length;
            return 0.6f;
        }

        private void LateUpdate()
        {
            if (visual == null || authoredAttack) return;

            float elapsed = Time.time - attackStarted;
            if (elapsed >= 0f && elapsed < attackDuration)
            {
                float t = elapsed / attackDuration;
                float pose;
                float pitch;
                if (t < 0.35f)
                {
                    pose = Mathf.SmoothStep(0f, 1f, t / 0.35f);
                    pitch = -13f * pose;
                }
                else if (t < 0.62f)
                {
                    pose = Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.27f);
                    pitch = Mathf.Lerp(-13f, 24f, pose);
                }
                else
                {
                    pose = Mathf.SmoothStep(1f, 0f, (t - 0.62f) / 0.38f);
                    pitch = 24f * pose;
                }

                visual.localPosition = basePosition + Vector3.forward * (0.22f * pose) - Vector3.up * (0.08f * pose);
                visual.localRotation = baseRotation * Quaternion.Euler(pitch, 0f, -5f * pose);
                visual.localScale = Vector3.Scale(baseScale, new Vector3(1f, 1f - 0.16f * pose, 1f + 0.1f * pose));
                return;
            }

            visual.localPosition = basePosition;
            visual.localRotation = baseRotation;
            visual.localScale = baseScale;
        }
    }
}
