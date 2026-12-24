using System;
using UnityEngine;

namespace MySecondTry.Combat
{
    public class ArrowInventory : MonoBehaviour
    {
        [Header("데이터 연결")]
        [Tooltip("최대 화살 수와 시작 화살 수를 읽어올 BowCombatData 에셋")]
        [SerializeField] private BowCombatData combatData;

        private int runtimeMaxArrows;

        public int CurrentArrows { get; private set; }
        public int MaxArrows => runtimeMaxArrows > 0 ? runtimeMaxArrows : (combatData != null ? combatData.MaxArrows : 5);
        public bool HasArrows => CurrentArrows > 0;

        public event Action<int, int> OnArrowCountChanged;

        private void Awake()
        {
            runtimeMaxArrows = combatData != null ? combatData.MaxArrows : 5;
            CurrentArrows = combatData != null ? combatData.StartingArrows : runtimeMaxArrows;
        }

        private void Start()
        {
            NotifyChanged();
        }

        public bool TryConsumeArrow()
        {
            if (CurrentArrows <= 0)
            {
                return false;
            }

            CurrentArrows--;
            NotifyChanged();
            return true;
        }

        public void AddArrows(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            int nextCount = Mathf.Clamp(CurrentArrows + amount, 0, MaxArrows);
            if (nextCount == CurrentArrows)
            {
                return;
            }

            CurrentArrows = nextCount;
            NotifyChanged();
        }

        public void RefillAll()
        {
            if (CurrentArrows == MaxArrows)
            {
                return;
            }

            CurrentArrows = MaxArrows;
            NotifyChanged();
        }

        public void IncreaseMaxArrows(int amount, bool alsoAddCurrent = true)
        {
            if (amount <= 0)
            {
                return;
            }

            runtimeMaxArrows = MaxArrows + amount;
            if (alsoAddCurrent)
            {
                CurrentArrows = Mathf.Clamp(CurrentArrows + amount, 0, runtimeMaxArrows);
            }

            NotifyChanged();
        }

        private void NotifyChanged()
        {
            OnArrowCountChanged?.Invoke(CurrentArrows, MaxArrows);
        }
    }
}
