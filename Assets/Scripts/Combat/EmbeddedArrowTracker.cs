using System;
using System.Collections.Generic;
using UnityEngine;

namespace MySecondTry.Combat
{
    public class EmbeddedArrowTracker : MonoBehaviour
    {
        private readonly List<ArrowProjectile2D> embeddedArrows = new List<ArrowProjectile2D>();

        public int StuckArrowCount => embeddedArrows.Count;

        public event Action<int> OnStuckCountChanged;

        private void Start()
        {
            OnStuckCountChanged?.Invoke(embeddedArrows.Count);
        }

        public void RegisterEmbeddedArrow(ArrowProjectile2D arrow)
        {
            if (arrow == null || embeddedArrows.Contains(arrow))
            {
                return;
            }

            arrow.transform.SetParent(transform, true);
            embeddedArrows.Add(arrow);
            OnStuckCountChanged?.Invoke(embeddedArrows.Count);
        }

        public bool DislodgeOneArrow(Vector2 knockDirection)
        {
            while (embeddedArrows.Count > 0)
            {
                int lastIndex = embeddedArrows.Count - 1;
                ArrowProjectile2D arrow = embeddedArrows[lastIndex];
                embeddedArrows.RemoveAt(lastIndex);

                if (arrow == null)
                {
                    continue;
                }

                PopSingleArrow(arrow, knockDirection);
                OnStuckCountChanged?.Invoke(embeddedArrows.Count);
                return true;
            }

            OnStuckCountChanged?.Invoke(0);
            return false;
        }

        public int DislodgeAllArrows(Vector2 knockDirection)
        {
            if (embeddedArrows.Count == 0)
            {
                return 0;
            }

            int count = embeddedArrows.Count;

            for (int i = 0; i < embeddedArrows.Count; i++)
            {
                ArrowProjectile2D arrow = embeddedArrows[i];
                if (arrow == null)
                {
                    continue;
                }

                PopSingleArrow(arrow, knockDirection);
            }

            embeddedArrows.Clear();
            OnStuckCountChanged?.Invoke(0);
            return count;
        }

        private void PopSingleArrow(ArrowProjectile2D arrow, Vector2 knockDirection)
        {
            Vector2 baseDir = knockDirection.sqrMagnitude > 0.001f ? knockDirection.normalized : Vector2.right;

            BowCombatData data = arrow.CombatData;
            float minForce = data != null ? data.DislodgedPopForceMin : 4f;
            float maxForce = data != null ? data.DislodgedPopForceMax : 7.5f;
            float delay = data != null ? data.DislodgedRecallDelay : 0.5f;

            float horizontalSpread = UnityEngine.Random.Range(-0.8f, 0.8f);
            float verticalLift = UnityEngine.Random.Range(0.7f, 1.3f);
            Vector2 popDir = new Vector2(baseDir.x * 0.5f + horizontalSpread, verticalLift).normalized;
            Vector2 popVelocity = popDir * UnityEngine.Random.Range(minForce, maxForce);

            arrow.DislodgeFromEnemy(popVelocity, delay);
        }
    }
}
