using System;

namespace TemperatureMonitor
{
    /// <summary>
    /// Représente une mesure de température horodatée.
    /// </summary>
    public class TempData
    {
        public DateTime Timestamp { get; set; }
        public double TemperatureCelsius { get; set; }

        public TempData(DateTime timestamp, double temperature)
        {
            Timestamp = timestamp;
            TemperatureCelsius = temperature;
        }
    }

    /// <summary>
    /// Configuration persistante de l'application (sérialisée en JSON).
    /// </summary>
    public class AppConfig
    {
        public string PortName { get; set; } = "COM1";
        public int BaudRate { get; set; } = 9600;
        public double ThresholdLow { get; set; } = 10.0;
        public double ThresholdHigh { get; set; } = 35.0;
        public bool BeepEnabled { get; set; } = true;
    }
}
