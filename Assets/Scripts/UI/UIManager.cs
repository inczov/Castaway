using Castaway.Core;
using Castaway.Crafting;
using Castaway.Player;
using Castaway.Raft;
using UnityEngine;

namespace Castaway.UI
{
    /// <summary>
    /// Owns every window and routes UI requests from gameplay systems.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("HUD")]
        [SerializeField] private HUDController hud;

        [Header("Windows")]
        [SerializeField] private GameObject inventoryPanel;
        [SerializeField] private GameObject craftingPanel;
        [SerializeField] private GameObject buildMenuPanel;
        [SerializeField] private GameObject chestPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject deathPanel;

        [Header("Controllers")]
        [SerializeField] private InventoryUI inventoryUI;
        [SerializeField] private CraftingUI craftingUI;
        [SerializeField] private BuildMenuUI buildMenuUI;
        [SerializeField] private ChestUI chestUI;

        public BuildMenuUI BuildMenu
        {
            get { return buildMenuUI; }
        }

        public bool IsAnyPanelOpen
        {
            get
            {
                return IsOpen(inventoryPanel) || IsOpen(craftingPanel) || IsOpen(buildMenuPanel)
                    || IsOpen(chestPanel) || IsOpen(pausePanel) || IsOpen(deathPanel);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Start()
        {
            SetPanel(inventoryPanel, false);
            SetPanel(craftingPanel, false);
            SetPanel(buildMenuPanel, false);
            SetPanel(chestPanel, false);
            SetPanel(pausePanel, false);
            SetPanel(deathPanel, false);
        }

        private void Update()
        {
            // Every menu, window and build mode needs a visible cursor. The
            // first-person camera only reads mouse look while it is locked.
            bool menuOpen = MainMenuController.Instance != null && MainMenuController.Instance.IsMenuOpen;
            if (menuOpen || IsAnyPanelOpen)
            {
                if (Cursor.lockState != CursorLockMode.None)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
            else if (Time.timeScale > 0f && PlayerController.Instance != null
                && PlayerController.Instance.IsAboardRaft
                && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (Time.timeScale <= 0f)
            {
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (IsOpen(inventoryPanel) || IsOpen(craftingPanel) || IsOpen(chestPanel))
                {
                    CloseAllPanels();
                }
                else
                {
                    ToggleInventory();
                }
            }
            if (Input.GetKeyDown(KeyCode.C))
            {
                if (IsOpen(craftingPanel))
                {
                    SetPanel(craftingPanel, false);
                }
                else
                {
                    OpenCrafting(CraftingStation.None);
                }
            }
        }

        public void ToggleInventory()
        {
            bool open = !IsOpen(inventoryPanel);
            CloseAllPanels();
            SetPanel(inventoryPanel, open);
            if (open && inventoryUI != null)
            {
                inventoryUI.Refresh();
            }
        }

        public void OpenCrafting(CraftingStation station)
        {
            CloseAllPanels();
            SetPanel(craftingPanel, true);
            if (craftingUI != null)
            {
                craftingUI.Open(station);
            }
        }

        public void OpenChest(StorageChest chest)
        {
            CloseAllPanels();
            SetPanel(chestPanel, true);
            if (chestUI != null)
            {
                chestUI.Open(chest);
            }
        }

        public void SetBuildMenu(bool visible)
        {
            SetPanel(buildMenuPanel, visible);
            if (visible && buildMenuUI != null)
            {
                buildMenuUI.Refresh();
            }
        }

        public void SetPausePanel(bool visible)
        {
            SetPanel(pausePanel, visible);
        }

        public void ShowDeathPanel(bool visible)
        {
            SetPanel(deathPanel, visible);
        }

        public void CloseAllPanels()
        {
            SetPanel(inventoryPanel, false);
            SetPanel(craftingPanel, false);
            SetPanel(chestPanel, false);
        }

        public bool CloseTopPanel()
        {
            if (IsOpen(chestPanel))
            {
                SetPanel(chestPanel, false);
                if (chestUI != null)
                {
                    chestUI.Close();
                }
                return true;
            }
            if (IsOpen(craftingPanel))
            {
                SetPanel(craftingPanel, false);
                return true;
            }
            if (IsOpen(inventoryPanel))
            {
                SetPanel(inventoryPanel, false);
                return true;
            }
            if (IsOpen(pausePanel))
            {
                SetPanel(pausePanel, false);
                return true;
            }
            return false;
        }

        public void SetPrompt(string prompt)
        {
            if (hud != null)
            {
                hud.SetPrompt(prompt);
            }
        }

        public void ShowNotification(string message)
        {
            if (hud != null)
            {
                hud.ShowNotification(message);
            }
            else
            {
                Debug.Log("Castaway: " + message);
            }
        }

        private static bool IsOpen(GameObject panel)
        {
            return panel != null && panel.activeSelf;
        }

        private static void SetPanel(GameObject panel, bool visible)
        {
            if (panel != null)
            {
                panel.SetActive(visible);
            }
        }
    }
}
