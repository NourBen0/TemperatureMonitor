using System;
using System.Collections.Generic;
using System.Media;
using System.Windows.Forms;

namespace TemperatureMonitor
{
    /// <summary>
    /// Gère les seuils d'alerte, le clignotement du label et le bip sonore.
    /// </summary>
    public class AlertManager
    {
        private readonly Label _alarmLabel;
        private readonly System.Windows.Forms.Timer _blinkTimer;
        private readonly List<string> _log = new();

        public double ThresholdLow { get; set; } = 10.0;
        public double ThresholdHigh { get; set; } = 35.0;
        public bool BeepEnabled { get; set; } = true;
        public bool IsAlarming { get; private set; }

        public IReadOnlyList<string> Log => _log.AsReadOnly();

        public AlertManager(Label alarmLabel)
        {
            _alarmLabel = alarmLabel;
            _alarmLabel.Visible = false;

            _blinkTimer = new System.Windows.Forms.Timer { Interval = 500 };
            _blinkTimer.Tick += (s, e) => _alarmLabel.Visible = !_alarmLabel.Visible;
        }

        /// <summary>Évalue la température et déclenche/stoppe les alarmes.</summary>
        public AlarmStatus Evaluate(TempData data)
        {
            bool outOfRange = data.TemperatureCelsius < ThresholdLow
                           || data.TemperatureCelsius > ThresholdHigh;

            if (outOfRange)
            {
                if (!IsAlarming)
                {
                    IsAlarming = true;
                    StartAlarm(data);
                }
            }
            else
            {
                if (IsAlarming)
                {
                    IsAlarming = false;
                    StopAlarm();
                }
            }

            return outOfRange ? AlarmStatus.Active : AlarmStatus.Normal;
        }

        private void StartAlarm(TempData data)
        {
            string direction = data.TemperatureCelsius < ThresholdLow ? "BASSE" : "HAUTE";
            string entry = $"[{data.Timestamp:yyyy-MM-dd HH:mm:ss}] ALARME {direction} : {data.TemperatureCelsius:F1}°C";
            _log.Add(entry);

            _blinkTimer.Start();

            if (BeepEnabled)
            {
                try { SystemSounds.Beep.Play(); }
                catch { /* ignorer si pas de son */ }
            }
        }

        private void StopAlarm()
        {
            _blinkTimer.Stop();
            _alarmLabel.Visible = false;
        }

        public void Dispose()
        {
            _blinkTimer.Dispose();
        }
    }

    public enum AlarmStatus { Normal, Active }
}
