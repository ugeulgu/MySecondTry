using System;
using UnityEngine;

namespace MySecondTry.Combat
{
    public class ArrowInventory : MonoBehaviour
    {
        [Header("데이터 연결")]
        [Tooltip("최대 화살 수와 시작 화살 수를 읽어올 BowCombatData 에셋")]
        [SerializeField] private BowCombatData combatData;

        public int CurrentArrows { get; private set; }
        public int MaxArrows => combatData != null ? combatData.MaxArrows : 5;
        public bool HasArrows => CurrentArrows > 0;

        public event Action<int, int> OnArrowCountChanged;

        private void Awake()
        {
            CurrentArrows = combatData != null ? combatData.StartingArrows : 5;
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

        private void NotifyChanged()
        {
            OnArrowCountChanged?.Invoke(CurrentArrows, MaxArrows);
        }
    }
}
