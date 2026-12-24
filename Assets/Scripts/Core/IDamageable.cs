using UnityEngine;

namespace MySecondTry.Core
{
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector2 hitDirection);
    }
}
