using System;
using System.IO.Ports;
using System.Threading;
using System.Threading.Tasks;

namespace TemperatureMonitor
{
    /// <summary>
    /// Simulateur de sonde de température intégré.
    /// Génère des données réalistes et les injecte DIRECTEMENT
    /// dans l'application (sans port COM virtuel nécessaire).
    /// </summary>
    public class SimulatorService : IDisposable
    {
        private CancellationTokenSource? _cts;
        private bool _disposed;
        private double _currentTemp = 22.0;
        private readonly Random _rng = new();

        public bool IsRunning => _cts != null && !_cts.IsCancellationRequested;

        /// <summary>
        /// Événement déclenché toutes les 500 ms avec une donnée simulée.
        /// L'abonné peut l'utiliser directement sans port série.
        /// </summary>
        public event EventHandler<TempData>? DataGenerated;

        /// <summary>Démarre la simulation interne (pas de port COM requis).</summary>
        public void Start()
        {
            if (IsRunning) return;

            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    // Simulation réaliste : dérive lente + bruit
                    double drift = (_rng.NextDouble() - 0.5) * 0.3;
                    double noise = (_rng.NextDouble() - 0.5) * 0.1;

                    // Variation lente autour de 22°C avec des pics occasionnels
                    if (_rng.NextDouble() < 0.02) // 2% de chance de pic
                        _currentTemp += (_rng.NextDouble() > 0.5 ? 15 : -15);

                    _currentTemp = Math.Clamp(_currentTemp + drift + noise, -5, 55);

                    // Correction vers 22°C (tendance centrale)
                    _currentTemp += (22.0 - _currentTemp) * 0.02;

                    var data = new TempData(DateTime.Now, Math.Round(_currentTemp, 1));
                    DataGenerated?.Invoke(this, data);

                    try
                    {
                        await Task.Delay(500, token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }, token);
        }

        /// <summary>Arrête la simulation.</summary>
        public void Stop()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                Stop();
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }
    }
}
