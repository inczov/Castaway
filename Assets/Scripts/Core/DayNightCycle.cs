using System;
using UnityEngine;

namespace Castaway.Core
{
    /// <summary>
    /// Five minute cycle: three minutes of day followed by two minutes of
    /// night. Drives the directional light, ambient colour, URP fog and the
    /// enemy spawner.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        [Header("Timing")]
        [SerializeField] private float cycleLength = 300f;
        [SerializeField] private float dayLength = 180f;
        [SerializeField] private float startTime = 45f;

        [Header("Sun")]
        [SerializeField] private Light sun;
        [SerializeField] private float dayIntensity = 1.25f;
        [SerializeField] private float nightIntensity = 0.06f;
        [SerializeField] private Color dayColor = new Color(1f, 0.95f, 0.82f);
        [SerializeField] private Color duskColor = new Color(1f, 0.55f, 0.3f);
        [SerializeField] private Color nightColor = new Color(0.35f, 0.45f, 0.75f);

        [Header("Atmosphere")]
        [SerializeField] private Color dayFog = new Color(0.6f, 0.73f, 0.82f);
        [SerializeField] private Color nightFog = new Color(0.025f, 0.04f, 0.075f);
        [SerializeField] private float dayFogDensity = 0.0036f;
        [SerializeField] private float nightFogDensity = 0.022f;
        [SerializeField] private Color dayAmbient = new Color(0.55f, 0.58f, 0.62f);
        [SerializeField] private Color nightAmbient = new Color(0.1f, 0.12f, 0.2f);
        [SerializeField] private Color daySkyTint = Color.white;
        [SerializeField] private Color nightSkyTint = new Color(0.42f, 0.5f, 0.78f);
        [SerializeField] private float daySkyExposure = 1f;
        [SerializeField] private float nightSkyExposure = 0.5f;
        [SerializeField] private float dayAmbientIntensity = 0.78f;
        [SerializeField] private float nightAmbientIntensity = 0.32f;
        [SerializeField] private float sunsetStart = 0.66f;
        [SerializeField] private float sunsetEnd = 0.96f;

        public event Action<bool> OnPhaseChanged;
        public event Action OnNightStarted;
        public event Action OnDayStarted;

        public float TimeOfDay { get; private set; }
        public int DayCount { get; private set; }
        public bool IsNight { get; private set; }
        public float CycleLength
        {
            get { return cycleLength; }
        }

        public float NormalizedTime
        {
            get { return cycleLength <= 0f ? 0f : Mathf.Repeat(TimeOfDay, cycleLength) / cycleLength; }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DayCount = 1;
            TimeOfDay = Mathf.Clamp(startTime, 0f, cycleLength - 0.01f);
        }

        private void Start()
        {
            Apply(TimeOfDay, true);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            TimeOfDay += Time.deltaTime;
            if (TimeOfDay >= cycleLength)
            {
                TimeOfDay -= cycleLength;
                DayCount++;
            }
            Apply(TimeOfDay, false);
        }

        private void Apply(float time, bool force)
        {
            bool night = time >= dayLength;
            if (night != IsNight || force)
            {
                IsNight = night;
                OnPhaseChanged?.Invoke(IsNight);
                if (IsNight)
                {
                    OnNightStarted?.Invoke();
                }
                else
                {
                    OnDayStarted?.Invoke();
                }
            }

            float cycleProgress = Mathf.Repeat(time, cycleLength) / Mathf.Max(0.01f, cycleLength);
            float dayPortion = Mathf.Clamp01(dayLength / Mathf.Max(0.01f, cycleLength));
            float dayProgress = Mathf.Clamp01(cycleProgress / Mathf.Max(0.0001f, dayPortion));
            float nightProgress = Mathf.Clamp01((cycleProgress - dayPortion) / Mathf.Max(0.01f, 1f - dayPortion));
            float lightCurve;
            float nightFactor;
            if (!night)
            {
                // Bell curve across the day: dawn -> noon -> dusk.
                lightCurve = Mathf.Sin(dayProgress * Mathf.PI);
                nightFactor = 0f;
            }
            else
            {
                // Darkness peaks at midnight and fades back towards dawn.
                nightFactor = Mathf.Sin(nightProgress * Mathf.PI);
                lightCurve = (1f - nightFactor) * 0.12f;
            }

            float sunsetBlend = night
                ? 0f
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sunsetStart, sunsetEnd, dayProgress));
            float nightBlend = night
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.16f, nightProgress))
                    * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 1f, nightProgress)))
                : 0f;

            if (sun != null)
            {
                // Directional light X rotation: 90 = straight down, 0 = horizon,
                // negative = shining upwards. Keep it above the horizon.
                float elevation = night ? 55f : Mathf.Lerp(8f, 80f, lightCurve);
                sun.transform.rotation = Quaternion.Euler(elevation, 35f, 0f);
                sun.intensity = Mathf.Lerp(nightIntensity, dayIntensity, lightCurve);
                Color baseColor = night
                    ? Color.Lerp(duskColor, nightColor, nightFactor)
                    : Color.Lerp(duskColor, dayColor, lightCurve);
                sun.color = baseColor;
                sun.enabled = true;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(dayFog, nightFog, nightFactor);
            RenderSettings.fogDensity = Mathf.Lerp(dayFogDensity, nightFogDensity, nightFactor);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = Mathf.Lerp(dayAmbientIntensity, nightAmbientIntensity, nightFactor);
            RenderSettings.ambientLight = Color.Lerp(dayAmbient, nightAmbient, nightFactor);

            Material skybox = RenderSettings.skybox;
            if (skybox != null)
            {
                Color tint = Color.Lerp(daySkyTint, new Color(1f, 0.78f, 0.62f), sunsetBlend);
                tint = Color.Lerp(tint, nightSkyTint, nightBlend);
                if (skybox.HasProperty("_Tint"))
                {
                    skybox.SetColor("_Tint", tint);
                }
                if (skybox.HasProperty("_SkyTint"))
                {
                    skybox.SetColor("_SkyTint", tint);
                }
                if (skybox.HasProperty("_Sunset"))
                {
                    skybox.SetFloat("_Sunset", sunsetBlend);
                }
                if (skybox.HasProperty("_Night"))
                {
                    skybox.SetFloat("_Night", nightBlend);
                }
                if (skybox.HasProperty("_Exposure"))
                {
                    skybox.SetFloat("_Exposure", Mathf.Lerp(daySkyExposure, nightSkyExposure, nightBlend));
                }

                // Feed the ocean shader with the panorama we are currently
                // showing so wave reflections stay in sync with the sky.
                string panoramaName = night ? "_TexNight" : sunsetBlend > 0.35f ? "_TexSunset" : "_TexDay";
                if (skybox.HasProperty(panoramaName))
                {
                    Texture panorama = skybox.GetTexture(panoramaName);
                    if (panorama != null)
                    {
                        Shader.SetGlobalTexture("_CastawaySkyMap", panorama);
                    }
                }
            }
        }

        public string GetClockText()
        {
            float time = Mathf.Repeat(TimeOfDay, cycleLength);
            float hours;
            if (time < dayLength)
            {
                hours = 6f + (time / Mathf.Max(0.01f, dayLength)) * 12f;
            }
            else
            {
                float nightProgress = (time - dayLength) / Mathf.Max(0.01f, cycleLength - dayLength);
                hours = 18f + nightProgress * 12f;
            }
            hours = Mathf.Repeat(hours, 24f);
            int hour = Mathf.FloorToInt(hours);
            int minute = Mathf.FloorToInt((hours - hour) * 60f);
            return string.Format("Day {0}  {1:00}:{2:00}", DayCount, hour, minute);
        }

        public void SetTime(float time, int day)
        {
            TimeOfDay = Mathf.Repeat(time, cycleLength);
            DayCount = Mathf.Max(1, day);
            Apply(TimeOfDay, true);
        }
    }
}
