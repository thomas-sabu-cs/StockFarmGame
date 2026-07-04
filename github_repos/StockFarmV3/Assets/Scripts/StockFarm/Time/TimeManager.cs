using System;
using UnityEngine;

namespace StockFarm
{
    /// <summary>
    /// Drives in-game time. A day runs on a continuous clock for the day/night
    /// visual transition, but gameplay progression (crop growth, market) is
    /// purely day-stepped: it only advances when the player "sleeps"/ends the
    /// day, OR when the day-clock naturally rolls past its end.
    ///
    /// The visual transition is done by tinting a full-screen overlay
    /// (managed by GameWorld) from day -> dusk -> night.
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        [Tooltip("Real seconds for one in-game day to elapse on the clock.")]
        public float secondsPerDay = 120f;

        public int Day { get; private set; } = 1;

        // 0..1 fraction through the current day (0 = dawn, 1 = end of day).
        public float DayProgress { get; private set; }

        private GameWorld _world;
        private bool _running;

        /// <summary>Raised when a new day begins. Argument = new day number.</summary>
        public event Action<int> OnNewDay;
        /// <summary>Raised every frame the clock advances (for UI/visuals).</summary>
        public event Action OnTimeTick;

        public void Initialise(GameWorld world, int startDay)
        {
            _world = world;
            Day = startDay;
            DayProgress = 0f;
            _running = true;
        }

        private void Update()
        {
            if (!_running) return;

            DayProgress += Time.deltaTime / Mathf.Max(1f, secondsPerDay);
            OnTimeTick?.Invoke();

            if (DayProgress >= 1f)
            {
                // Day naturally ended — advance.
                AdvanceToNextDay();
            }
        }

        /// <summary>
        /// Sleep / end-day mechanic. Player triggers this to skip to the next
        /// morning regardless of remaining day time.
        /// </summary>
        public void Sleep()
        {
            AdvanceToNextDay();
        }

        private void AdvanceToNextDay()
        {
            Day++;
            DayProgress = 0f;
            OnNewDay?.Invoke(Day);
        }

        public void SetDay(int day)
        {
            Day = day;
            DayProgress = 0f;
        }

        // ---- Day/night visual helpers ----------------------------------

        /// <summary>
        /// Returns the overlay colour for the current time of day. Transparent
        /// at midday, warm at dusk, dark blue at night.
        /// </summary>
        public Color GetAmbientOverlay()
        {
            // Build a simple curve over the day.
            // 0.0-0.6 : daytime (clear)
            // 0.6-0.85: dusk (warm orange, increasing alpha)
            // 0.85-1.0: night (dark blue, high alpha)
            float p = DayProgress;
            if (p < 0.6f)
            {
                float a = Mathf.Lerp(0f, 0.05f, p / 0.6f);
                return new Color(0.1f, 0.1f, 0.2f, a);
            }
            if (p < 0.85f)
            {
                float t = (p - 0.6f) / 0.25f;
                Color dusk = new Color(0.85f, 0.45f, 0.20f, Mathf.Lerp(0.05f, 0.30f, t));
                return dusk;
            }
            float tn = (p - 0.85f) / 0.15f;
            return new Color(0.08f, 0.10f, 0.30f, Mathf.Lerp(0.30f, 0.55f, tn));
        }

        /// <summary>Friendly clock string for the HUD, e.g. "Day 3  •  6:00 PM".</summary>
        public string GetClockString()
        {
            // Map day progress to a 6 AM -> 12 AM (midnight) window.
            float startHour = 6f;
            float hours = startHour + DayProgress * 18f; // 18-hour playable day
            int h = Mathf.FloorToInt(hours);
            int m = Mathf.FloorToInt((hours - h) * 60f);
            string ampm = h >= 12 && h < 24 ? "PM" : "AM";
            int displayH = h % 12; if (displayH == 0) displayH = 12;
            return $"Day {Day}  •  {displayH}:{m:00} {ampm}";
        }
    }
}
