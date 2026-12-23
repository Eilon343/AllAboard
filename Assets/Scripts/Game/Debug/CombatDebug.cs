#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Debug key for fights: Z sinks the enemy the player is fighting now.
/// Creates itself at start, so no scene needs it. Not in release builds.
/// </summary>
public sealed class CombatDebug : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create() => DontDestroyOnLoad(new GameObject(nameof(CombatDebug), typeof(CombatDebug)));

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame)
            SinkEnemy();
    }

    private static void SinkEnemy()
    {
        var combat = FindAnyObjectByType<CombatEncounter>();
        if (combat == null || combat.CurrentState != CombatEncounter.State.Fighting) return;   // no fight now

        combat.Enemy.TakeHit(combat.Enemy.Health.CurrentHp);
    }
}
#endif
