using System.Collections;
using Castaway.Core;
using Castaway.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Castaway.UI
{
    /// <summary>
    /// HUD: vitals, clock, interaction prompt and short notifications.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Vitals")]
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image hungerFill;
        [SerializeField] private Image staminaFill;
        [SerializeField] private Text healthText;
        [SerializeField] private Text hungerText;
        [SerializeField] private Text staminaText;

        [Header("World")]
        [SerializeField] private DayNightCycle dayNight;
        [SerializeField] private Text clockText;
        [SerializeField] private Text phaseText;

        [Header("Messages")]
        [SerializeField] private Text promptText;
        [SerializeField] private Text notificationText;
        [SerializeField] private CanvasGroup notificationGroup;
        [SerializeField] private float notificationDuration = 2.5f;

        private Coroutine notificationRoutine;

        private void Start()
        {
            if (playerStats == null)
            {
                playerStats = PlayerStats.Instance;
            }
            if (dayNight == null)
            {
                dayNight = DayNightCycle.Instance;
            }
            SetPrompt(string.Empty);
            if (notificationGroup != null)
            {
                notificationGroup.alpha = 0f;
            }
        }

        private void Update()
        {
            if (playerStats != null)
            {
                if (healthFill != null)
                {
                    healthFill.fillAmount = Mathf.Clamp01(playerStats.Health / Mathf.Max(1f, playerStats.MaxHealth));
                }
                if (hungerFill != null)
                {
                    hungerFill.fillAmount = Mathf.Clamp01(playerStats.Hunger / Mathf.Max(1f, playerStats.MaxHunger));
                }
                if (staminaFill != null)
                {
                    staminaFill.fillAmount = Mathf.Clamp01(playerStats.Stamina / Mathf.Max(1f, playerStats.MaxStamina));
                }
                if (healthText != null)
                {
                    healthText.text = Mathf.CeilToInt(playerStats.Health).ToString();
                }
                if (hungerText != null)
                {
                    hungerText.text = Mathf.CeilToInt(playerStats.Hunger).ToString();
                }
                if (staminaText != null)
                {
                    staminaText.text = Mathf.CeilToInt(playerStats.Stamina).ToString();
                }
            }

            if (dayNight != null && clockText != null)
            {
                clockText.text = dayNight.GetClockText();
                if (phaseText != null)
                {
                    phaseText.text = dayNight.IsNight ? "NIGHT" : "DAY";
                }
            }
        }

        public void SetPrompt(string prompt)
        {
            if (promptText != null)
            {
                promptText.text = prompt;
            }
        }

        public void ShowNotification(string message)
        {
            if (notificationText == null)
            {
                return;
            }
            notificationText.text = message;
            if (notificationGroup != null)
            {
                notificationGroup.alpha = 1f;
            }
            if (notificationRoutine != null)
            {
                StopCoroutine(notificationRoutine);
            }
            notificationRoutine = StartCoroutine(FadeNotification());
        }

        private IEnumerator FadeNotification()
        {
            yield return new WaitForSecondsRealtime(notificationDuration);
            float time = 0f;
            while (time < 0.6f)
            {
                time += Time.unscaledDeltaTime;
                if (notificationGroup != null)
                {
                    notificationGroup.alpha = Mathf.Lerp(1f, 0f, time / 0.6f);
                }
                yield return null;
            }
            if (notificationGroup != null)
            {
                notificationGroup.alpha = 0f;
            }
            notificationRoutine = null;
        }
    }
}
