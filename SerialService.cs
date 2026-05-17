using System;
using System.IO.Ports;
using System.Threading;

namespace TemperatureMonitor
{
    /// <summary>
    /// Gère la communication avec le port série.
    /// Publie les données parsées via l'événement DataReceived.
    /// </summary>
    public class SerialService : IDisposable
    {
        private SerialPort? _port;
        private string _buffer = string.Empty;
        private bool _disposed;

        public event EventHandler<TempData>? DataReceived;
        public event EventHandler<string>? ErrorOccurred;
        public event EventHandler? Disconnected;

        public bool IsOpen => _port?.IsOpen ?? false;

        /// <summary>Ouvre le port série.</summary>
        public void Open(string portName, int baudRate = 9600)
        {
            if (_port != null && _port.IsOpen)
                Close();

            _port = new SerialPort(portName, baudRate)
            {
                NewLine = "\n",
                ReadTimeout = 3000,
                WriteTimeout = 1000,
                DtrEnable = true
            };

            _port.DataReceived += OnDataReceived;
            _port.ErrorReceived += OnErrorReceived;

            try
            {
                _port.Open();
                _buffer = string.Empty;
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"Impossible d'ouvrir {portName} : {ex.Message}");
                _port.DataReceived -= OnDataReceived;
                _port.ErrorReceived -= OnErrorReceived;
                _port.Dispose();
                _port = null;
                throw;
            }
        }

        /// <summary>Ferme le port série proprement.</summary>
        public void Close()
        {
            if (_port == null) return;

            _port.DataReceived -= OnDataReceived;
            _port.ErrorReceived -= OnErrorReceived;

            try
            {
                if (_port.IsOpen)
                    _port.Close();
            }
            catch { /* ignorer les erreurs à la fermeture */ }
            finally
            {
                _port.Dispose();
                _port = null;
                _buffer = string.Empty;
            }
        }

        private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            if (_port == null || !_port.IsOpen) return;

            try
            {
                string incoming = _port.ReadExisting();
                _buffer += incoming;

                // Traiter les lignes complètes (délimitées par \n)
                int newlineIndex;
                while ((newlineIndex = _buffer.IndexOf('\n')) >= 0)
                {
                    string line = _buffer[..newlineIndex].Trim();
                    _buffer = _buffer[(newlineIndex + 1)..];

                    if (!string.IsNullOrEmpty(line))
                        ParseAndPublish(line);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.IO.IOException)
            {
                ErrorOccurred?.Invoke(this, $"Erreur de lecture : {ex.Message}");
                Disconnected?.Invoke(this, EventArgs.Empty);
            }
        }

        private void OnErrorReceived(object sender, SerialErrorReceivedEventArgs e)
        {
            ErrorOccurred?.Invoke(this, $"Erreur série : {e.EventType}");
        }

        /// <summary>Parse une ligne "TEMP:23.5" et publie le résultat.</summary>
        private void ParseAndPublish(string line)
        {
            try
            {
                if (!line.StartsWith("TEMP:", StringComparison.OrdinalIgnoreCase))
                    return;

                string valueStr = line[5..].Trim();

                if (double.TryParse(valueStr,
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out double temp))
                {
                    var data = new TempData(DateTime.Now, temp);
                    DataReceived?.Invoke(this, data);
                }
                else
                {
                    ErrorOccurred?.Invoke(this, $"Format invalide ignoré : \"{line}\"");
                }
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"Erreur de parsing : {ex.Message}");
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                Close();
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }
    }
}
