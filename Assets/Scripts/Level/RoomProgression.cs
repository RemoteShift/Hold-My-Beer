using System;
using UnityEngine;

/// <summary>Sequential room encounters. Opening a door does not remove its surviving enemy.</summary>
[DefaultExecutionOrder(-200)]
public sealed class RoomProgression : MonoBehaviour
{
    [Serializable]
    public class Room
    {
        public GameObject enemies;
        public GameObject exitDoor;
        public Bounds entrance;
        [NonSerialized] public EnemyBrain[] roster;
        [NonSerialized] public bool open;
    }
    public Room[] rooms;
    public LevelManager level;
    public Transform finalExit;
    [Tooltip("Share of the player's maximum health given back each time a room is finished.")]
    [Range(0f, 1f)] public float healthRestoredPerRoom = 0.5f;
    public int CurrentRoom { get; private set; }
    public bool EnemiesCleared { get; private set; }

    private void Awake()
    {
        for (int i = 0; i < rooms.Length; i++)
        {
            rooms[i].roster = rooms[i].enemies.GetComponentsInChildren<EnemyBrain>(true);
            rooms[i].enemies.SetActive(i == 0);
            if (rooms[i].exitDoor) rooms[i].exitDoor.SetActive(true);
        }
    }

    private static bool IsActiveEnemy(EnemyBrain enemy) => enemy && enemy.isActiveAndEnabled && !enemy.IsDead;

    private void Update()
    {
        if (Time.timeScale <= 0f || EnemiesCleared || rooms.Length == 0) return;
        var current = rooms[CurrentRoom];
        int count = 0;
        foreach (var enemy in current.roster) if (IsActiveEnemy(enemy)) count++;
        if (!current.open && count <= 1)
        {
            current.open = true;
            if (current.exitDoor) current.exitDoor.SetActive(false);
            RestorePlayerHealth();
        }
        if (CurrentRoom < rooms.Length - 1)
        {
            if (current.open && LocomotionController.TryGetInstance(out var player) &&
                rooms[CurrentRoom + 1].entrance.Contains(player.transform.position))
            {
                CurrentRoom++;
                rooms[CurrentRoom].enemies.SetActive(true);
            }
            return;
        }
        int remaining = 0;
        EnemyBrain last = null;
        foreach (var room in rooms)
            foreach (var enemy in room.roster)
                if (IsActiveEnemy(enemy)) { remaining++; last = enemy; }
        if (remaining == 1 && finalExit)
            last.LeaveThrough(finalExit.position);
        EnemiesCleared = remaining == 0;
        if (EnemiesCleared)
        {
            var hud = FindFirstObjectByType<BeerHud>(FindObjectsInactive.Include);
            if (hud) hud.ShowDarleneObjective(this);
        }
    }

    // The reward for finishing a room: a top-up before the next one
    private void RestorePlayerHealth()
    {
        if (healthRestoredPerRoom <= 0f || !LocomotionController.TryGetInstance(out var player)) return;
        if (player.TryGetComponent(out PlayerHealth health)) health.Heal(health.MaxHealth * healthRestoredPerRoom);
    }

    public bool ClaimDarlene()
    {
        if (!EnemiesCleared || level.IsComplete) return false;
        level.CompleteLevel();
        return true;
    }
}
