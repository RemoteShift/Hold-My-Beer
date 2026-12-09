using System.Collections;
using UnityEngine;

/// <summary>
/// TESTING ONLY. Put on Gameplay/Enemies. The moment the real fight starts (this object is switched on by the
/// tutorial), every enemy under it is removed, so the level goes straight to the "enemies cleared" state and the
/// hat pickup can be tested without playing the fight.
///
/// It waits a few frames first on purpose: LevelManager only treats the level as started once it has seen enemies
/// (mostEnemiesSeen), so removing them before it has counted them would stop the level from ever clearing.
///
/// Untick "Clear Enemies On Start" to get the normal fight back, or delete this component when testing is done.
/// </summary>
public sealed class TestingClearEnemiesOnStart : MonoBehaviour
{
    [SerializeField] private bool clearEnemiesOnStart = true;
    [Tooltip("The level's manager. Enemies are only removed once it is running and has had time to count them.")]
    [SerializeField] private LevelManager level;
    [Tooltip("Frames to wait so LevelManager sees the full crowd before it is removed.")]
    [SerializeField, Min(2)] private int framesToWait = 3;

    private void OnEnable()
    {
        if (clearEnemiesOnStart) StartCoroutine(ClearEnemies());
    }

    private IEnumerator ClearEnemies()
    {
        // LevelManager stays off until the tutorial hands over to the real level
        while (level && !level.enabled) yield return null;
        for (var i = 0; i < framesToWait; i++) yield return null;

        var removed = 0;
        foreach (var enemy in GetComponentsInChildren<EnemyBrain>(false))
        {
            if (!enemy || enemy.IsDead) continue;
            // Despawn removes the enemy without death effects, so a Powder Keg doesn't blow up the test
            enemy.Despawn();
            removed++;
        }

        Debug.Log("[Testing] Removed " + removed + " enemies on level start, so the win condition can be tested straight away.", this);
    }
}
