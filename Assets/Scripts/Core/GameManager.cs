using System.Collections;
using Castaway.Crafting;
using Castaway.Player;
using Castaway.Raft;
using Castaway.UI;
using Castaway.World;
using UnityEngine;

namespace Castaway.Core
{
    public enum GameState
    {
        Playing,
        Paused,
        Dead
    }

    /// <summary>
    /// Central game flow: pause, death/respawn, save/load and shared service
    /// references. Everything else talks to this through Instance.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private RaftGridSystem raftGrid;
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private GameDatabase database;
        [SerializeField] private Transform respawnPoint;

        private Coroutine respawnRoutine;

        public GameState State { get; private set; } = GameState.Playing;

        public GameDatabase Database
        {
            get { return database; }
        }

        public RaftGridSystem RaftGrid
        {
            get { return raftGrid; }
        }

        public DayNightCycle DayNight
        {
            get { return dayNightCycle; }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = 60;
        }

        private void Start()
        {
            if (playerStats == null)
            {
                playerStats = PlayerStats.Instance;
            }
            if (playerStats != null)
            {
                playerStats.OnDied += HandlePlayerDeath;
            }
        }

        private void OnDestroy()
        {
            if (playerStats != null)
            {
                playerStats.OnDied -= HandlePlayerDeath;
            }
            if (Instance == this)
            {
                Instance = null;
                // Never leave the next scene frozen if we are torn down while paused.
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            if (MainMenuController.Instance != null && MainMenuController.Instance.IsMenuOpen)
            {
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
            }
            if (Input.GetKeyDown(KeyCode.F5))
            {
                SaveGame();
            }
            if (Input.GetKeyDown(KeyCode.F9))
            {
                LoadGame();
            }
        }

        public void TogglePause()
        {
            if (State == GameState.Dead)
            {
                return;
            }
            if (State == GameState.Paused)
            {
                State = GameState.Playing;
                Time.timeScale = 1f;
                IsometricCamera firstPersonCamera = FindFirstObjectByType<IsometricCamera>();
                if (firstPersonCamera != null)
                {
                    firstPersonCamera.SetCursorLocked(true);
                }
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.SetPausePanel(false);
                }
                return;
            }
            BuildingSystem buildingSystem = FindFirstObjectByType<BuildingSystem>();
            if (buildingSystem != null && buildingSystem.IsBuildMode)
            {
                buildingSystem.ToggleBuildMode();
                return;
            }
            if (UIManager.Instance != null && UIManager.Instance.CloseTopPanel())
            {
                return;
            }
            State = GameState.Paused;
            Time.timeScale = 0f;
            IsometricCamera cameraToUnlock = FindFirstObjectByType<IsometricCamera>();
            if (cameraToUnlock != null)
            {
                cameraToUnlock.SetCursorLocked(false);
            }
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetPausePanel(true);
            }
        }

        private void HandlePlayerDeath()
        {
            if (State == GameState.Dead)
            {
                return;
            }
            State = GameState.Dead;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowDeathPanel(true);
            }
            respawnRoutine = StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSecondsRealtime(3f);
            respawnRoutine = null;
            RespawnPlayer(true);
        }

        public void RespawnPlayer(bool resetStats)
        {
            // A pending death-screen respawn must not fire later and overwrite
            // stats that were just restored from a save (F9 on the death screen).
            if (respawnRoutine != null)
            {
                StopCoroutine(respawnRoutine);
                respawnRoutine = null;
            }
            if (playerStats == null)
            {
                playerStats = PlayerStats.Instance;
            }
            if (playerStats != null && resetStats)
            {
                playerStats.ResetAfterRespawn();
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.Teleport(GetRespawnPoint());
                PlayerController.Instance.SetAboardRaft(true);
                PlayerController.Instance.ControlEnabled = true;
            }

            if (WorldMover.Instance != null)
            {
                WorldMover.Instance.ClearHolds();
            }
            if (IslandSpawner.Instance != null)
            {
                IslandSpawner.Instance.ReleaseExploredIslands();
            }
            if (RaftController.Instance != null)
            {
                RaftController.Instance.LeaveHelm();
            }

            State = GameState.Playing;
            Time.timeScale = 1f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowDeathPanel(false);
                UIManager.Instance.SetPausePanel(false);
            }
        }

        public void ReturnPlayerToRaft(float damage)
        {
            if (playerStats == null)
            {
                playerStats = PlayerStats.Instance;
            }
            if (playerStats != null)
            {
                playerStats.TakeDamage(damage);
            }
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.Teleport(GetRespawnPoint());
                PlayerController.Instance.SetAboardRaft(true);
            }
            if (WorldMover.Instance != null)
            {
                WorldMover.Instance.ClearHolds();
            }
            if (IslandSpawner.Instance != null)
            {
                IslandSpawner.Instance.ReleaseExploredIslands();
            }
        }

        public Vector3 GetRespawnPoint()
        {
            if (respawnPoint != null)
            {
                return respawnPoint.position;
            }
            return new Vector3(0f, 1.4f, 0f);
        }

        public void SaveGame()
        {
            if (playerStats == null || inventory == null || raftGrid == null || dayNightCycle == null)
            {
                Notify("Save failed: missing references.");
                return;
            }
            if (State == GameState.Dead || playerStats.IsDead)
            {
                // A save made at 0 health would load back as a dead player.
                Notify("You can't save while down.");
                return;
            }

            SaveGameData data = new SaveGameData();
            data.player.health = playerStats.Health;
            data.player.hunger = playerStats.Hunger;
            data.player.stamina = playerStats.Stamina;
            data.inventory = inventory.CaptureSave();
            data.raft = raftGrid.CaptureSave();
            data.timeOfDay = dayNightCycle.TimeOfDay;
            data.dayCount = dayNightCycle.DayCount;
            SaveSystem.Save(data);
            Notify("Game saved.");
        }

        public void LoadGame()
        {
            SaveGameData data = SaveSystem.Load();
            if (data == null)
            {
                Notify("No save file found.");
                return;
            }

            if (playerStats != null)
            {
                playerStats.ApplySaveData(data.player.health, data.player.hunger, data.player.stamina);
            }
            if (inventory != null && database != null)
            {
                inventory.ApplySave(data.inventory, database);
            }
            if (raftGrid != null)
            {
                raftGrid.ApplySave(data.raft);
            }
            if (dayNightCycle != null)
            {
                dayNightCycle.SetTime(data.timeOfDay, data.dayCount);
            }
            RespawnPlayer(false);
            Notify("Game loaded.");
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Notify(string message)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowNotification(message);
            }
            else
            {
                Debug.Log("Castaway: " + message);
            }
        }
    }
}
