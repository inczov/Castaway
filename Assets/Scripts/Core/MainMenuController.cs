using Castaway.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Castaway.Core
{
    /// <summary>
    /// Startup menu. Blocks simulation until the player chooses a mode.
    /// Singleplayer drops straight into the survival loop; the Online screen
    /// explains that network play is outside this offline vertical slice.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public static MainMenuController Instance { get; private set; }

        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject onlinePanel;
        [SerializeField] private GameObject hud;
        [SerializeField] private Button singleplayerButton;
        [SerializeField] private Button onlineButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private Text onlineText;
        [SerializeField] private Text menuTitleText;
        [SerializeField] private Text menuSubtitleText;
        [SerializeField] private Text singleLabel;
        [SerializeField] private Text onlineLabel;
        [SerializeField] private Text backLabel;
        [SerializeField] private Text menuHintText;
        [SerializeField] private Text languageLabel;

        private bool english;

        public bool IsMenuOpen { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            // The automated smoke test needs the simulation running.
            if (Application.isBatchMode)
            {
                StartSingleplayer();
            }
            else
            {
                ShowMenu();
            }
        }

        public void ShowMenu()
        {
            IsMenuOpen = true;
            Time.timeScale = 0f;
            if (menuPanel != null)
            {
                menuPanel.SetActive(true);
            }
            if (onlinePanel != null)
            {
                onlinePanel.SetActive(false);
            }
            if (hud != null)
            {
                hud.SetActive(false);
            }
            ApplyLanguage();
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ControlEnabled = false;
            }
            SetCursorLocked(false);
        }

        public void ShowOnline()
        {
            if (menuPanel != null)
            {
                menuPanel.SetActive(false);
            }
            if (onlinePanel != null)
            {
                onlinePanel.SetActive(true);
            }
            ApplyLanguage();
        }

        public void ToggleLanguage()
        {
            english = !english;
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            SetText(menuTitleText, "CASTAWAY", "CASTAWAY");
            SetText(menuSubtitleText, "ВЫЖИВАНИЕ В ОТКРЫТОМ МОРЕ", "A RAFT SURVIVAL VOYAGE");
            SetText(singleLabel, "ОДИНОЧНАЯ ИГРА", "SINGLEPLAYER");
            SetText(onlineLabel, "СЕТЕВОЕ ПЛАВАНИЕ", "ONLINE VOYAGE");
            SetText(backLabel, "НАЗАД", "BACK");
            SetText(languageLabel, "ЯЗЫК: RU", "LANGUAGE: EN");
            SetText(menuHintText,
                "WASD — движение  •  E — действие  •  ПРОБЕЛ — прыжок на остров  •  Tab — инвентарь  •  C — крафт  •  B — стройка",
                "WASD move  •  E interact  •  SPACE jump to island  •  Tab inventory  •  C crafting  •  B build");

            if (onlineText != null)
            {
                onlineText.text = english
                    ? "ONLINE VOYAGE\n\nNetwork play needs a dedicated server and matchmaking backend.\nThis vertical slice is a single-player survival prototype —\nraft building, islands and loot all run locally."
                    : "СЕТЕВОЕ ПЛАВАНИЕ\n\nДля онлайна нужен отдельный сервер и система подбора игроков.\nЭтот прототип — одиночный: плот, острова и добыча работают локально.";
            }
        }

        private void SetText(Text label, string russian, string englishText)
        {
            if (label != null)
            {
                label.text = english ? englishText : russian;
            }
        }

        public void StartSingleplayer()
        {
            IsMenuOpen = false;
            Time.timeScale = 1f;
            if (menuPanel != null)
            {
                menuPanel.SetActive(false);
            }
            if (onlinePanel != null)
            {
                onlinePanel.SetActive(false);
            }
            if (hud != null)
            {
                hud.SetActive(true);
            }
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ControlEnabled = true;
            }
            IsometricCamera camera = FindFirstObjectByType<IsometricCamera>();
            if (camera != null)
            {
                camera.ResetLook();
                camera.SetCursorLocked(true);
            }
            if (WorldMover.Instance != null)
            {
                WorldMover.Instance.ClearHolds();
            }
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
