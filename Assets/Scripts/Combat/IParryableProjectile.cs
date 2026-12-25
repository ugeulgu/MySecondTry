using UnityEngine;

namespace MySecondTry.Combat
{
    public enum ParryReflectMode
    {
        ReflectToMouse,
        ReflectBack,
        Destroy
    }

    public interface IParryableProjectile
    {
        bool CanBeParried { get; }
        void OnParried(Transform parrier, Vector2 reflectDirection, ParryReflectMode mode);
    }
}
