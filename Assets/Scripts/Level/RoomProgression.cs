using System;
using UnityEngine;

/// <summary>Sequential room encounters. Each room's last survivor flees through its opened exit.</summary>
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
    [Range(0f, 1f)] public float healthRestoredPerRoom = 0.15f;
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
        // Keep checking earlier rooms too: a delayed fuse or projectile can kill a patron after we move on.
        for (int i = 0; i <= CurrentRoom; i++)
        {
            var room = rooms[i];
            int count = 0;
            EnemyBrain survivor = null;
            foreach (var enemy in room.roster)
                if (IsActiveEnemy(enemy)) { count++; survivor = enemy; }
            if (!room.open && count <= 1)
            {
                room.open = true;
                if (room.exitDoor) room.exitDoor.SetActive(false);
                RestorePlayerHealth();
            }
            if (count == 1)
            {
                // The next entrance is just beyond this room's door, before any still-locked doors.
                if (i < rooms.Length - 1) survivor.LeaveThrough(rooms[i + 1].entrance.center);
                else if (finalExit) survivor.LeaveThrough(finalExit.position);
            }
        }
        var current = rooms[CurrentRoom];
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
        foreach (var room in rooms)
            foreach (var enemy in room.roster)
                if (IsActiveEnemy(enemy)) remaining++;
        EnemiesCleared = remaining == 0;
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
