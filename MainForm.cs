using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace TemperatureMonitor
{
    public partial class MainForm : Form
    {
        // Services
        private readonly SerialService _serialService = new();
        private readonly SimulatorService _simulatorService = new();
        private ChartRenderer? _chartRenderer;
        private AlertManager? _alertManager;

        // Données
        private readonly List<TempData> _dataHistory = new();
        private AppConfig _config = new();

        // Contrôles UI (définis ici pour que le Designer.cs soit minimal)
        private ComboBox cmbPorts = null!;
        private ComboBox cmbBaud = null!;
        private Button btnConnect = null!;
        private Button btnSimulator = null!;
        private Button btnPause = null!;
        private Button btnExport = null!;
        private Button btnLog = null!;
        private Label lblStatus = null!;
        private Label lblTemp = null!;
        private Label lblAlarm = null!;
        private NumericUpDown nudTempLow = null!;
        private NumericUpDown nudTempHigh = null!;
        private CheckBox chkBeep = null!;
        private Chart chart = null!;
        private RichTextBox rtbLog = null!;
        private StatusStrip statusStrip = null!;
        private ToolStripStatusLabel tsslStatus = null!;

        public MainForm()
        {
            InitializeComponent();
            BuildUI();
            WireEvents();
            LoadConfig();
            PopulateComPorts();
        }

        // ─────────────────────────────────────────────
        // Construction de l'UI par code (pas de .Designer.cs nécessaire)
        // ─────────────────────────────────────────────
        private void BuildUI()
        {
            Text = "🌡 Temperature Monitor – IHM Temps Réel";
            Size = new Size(1150, 720);
            MinimumSize = new Size(900, 600);
            BackColor = Color.FromArgb(25, 25, 40);
            ForeColor = Color.WhiteSmoke;
            Font = new Font("Segoe UI", 9f);

            // ── Panneau de gauche (contrôles) ──────────────────
            var panelLeft = new Panel
            {
                Dock = DockStyle.Left,
                Width = 280,
                BackColor = Color.FromArgb(35, 35, 55),
                Padding = new Padding(10)
            };

            int y = 10;

            // Section : Connexion série
            AddSectionLabel(panelLeft, "🔌 PORT SÉRIE", ref y);

            cmbPorts = AddCombo(panelLeft, "Port COM :", ref y, 130);
            cmbBaud = AddCombo(panelLeft, "Baud rate :", ref y, 130);
            cmbBaud.Items.AddRange(new object[] { "9600", "19200", "38400", "115200" });
            cmbBaud.SelectedItem = "9600";

            btnConnect = AddButton(panelLeft, "Connecter", Color.FromArgb(30, 130, 70), ref y);
            btnConnect.Width = 248;

            // Section : Simulateur
            AddSectionLabel(panelLeft, "🔬 SIMULATEUR INTÉGRÉ", ref y);

            btnSimulator = AddButton(panelLeft, "▶ Démarrer la simulation", Color.FromArgb(60, 100, 170), ref y);
            btnSimulator.Width = 248;

            // Section : Température actuelle
            AddSectionLabel(panelLeft, "🌡 TEMPÉRATURE ACTUELLE", ref y);

            lblTemp = new Label
            {
                Text = "-- °C",
                Font = new Font("Segoe UI", 28, FontStyle.Bold),
                ForeColor = Color.LimeGreen,
                Location = new Point(10, y),
                Size = new Size(258, 55),
                TextAlign = ContentAlignment.MiddleCenter
            };
            panelLeft.Controls.Add(lblTemp);
            y += 60;

            lblAlarm = new Label
            {
                Text = "⚠ ALARME !",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.Red,
                BackColor = Color.FromArgb(80, 0, 0),
                Location = new Point(10, y),
                Size = new Size(258, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            panelLeft.Controls.Add(lblAlarm);
            y += 44;

            // Section : Seuils
            AddSectionLabel(panelLeft, "⚙ SEUILS D'ALERTE", ref y);

            nudTempLow = AddNumeric(panelLeft, "Seuil bas (°C) :", ref y, -50, 100, 10);
            nudTempHigh = AddNumeric(panelLeft, "Seuil haut (°C) :", ref y, -50, 200, 35);

            chkBeep = new CheckBox
            {
                Text = "Bip sonore activé",
                Checked = true,
                Location = new Point(10, y),
                Size = new Size(258, 24),
                ForeColor = Color.LightGray
            };
            panelLeft.Controls.Add(chkBeep);
            y += 30;

            // Section : Actions
            AddSectionLabel(panelLeft, "📁 ACTIONS", ref y);

            btnPause = AddButton(panelLeft, "⏸ Pause affichage", Color.FromArgb(120, 80, 20), ref y);
            btnPause.Width = 248;

            btnExport = AddButton(panelLeft, "💾 Exporter CSV", Color.FromArgb(80, 60, 140), ref y);
            btnExport.Width = 248;

            btnLog = AddButton(panelLeft, "📋 Voir journal alarmes", Color.FromArgb(60, 60, 80), ref y);
            btnLog.Width = 248;

            // Statut connexion
            lblStatus = new Label
            {
                Text = "● Déconnecté",
                ForeColor = Color.Gray,
                Location = new Point(10, y + 5),
                Size = new Size(258, 22),
                Font = new Font("Segoe UI", 8.5f)
            };
            panelLeft.Controls.Add(lblStatus);

            // ── Panneau de droite (graphique + log) ──────────
            var panelRight = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(20, 20, 35),
                Padding = new Padding(8)
            };

            chart = new Chart
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(20, 20, 35)
            };

            // Log interne (masqué par défaut)
            rtbLog = new RichTextBox
            {
                Dock = DockStyle.Bottom,
                Height = 0,  // masqué initialement
                BackColor = Color.FromArgb(15, 15, 25),
                ForeColor = Color.LightGreen,
                Font = new Font("Consolas", 8.5f),
                ReadOnly = true,
                BorderStyle = BorderStyle.None
            };

            panelRight.Controls.Add(chart);
            panelRight.Controls.Add(rtbLog);

            // Barre de statut
            statusStrip = new StatusStrip { BackColor = Color.FromArgb(30, 30, 50) };
            tsslStatus = new ToolStripStatusLabel("Prêt. Choisissez un port ou démarrez la simulation.")
            {
                ForeColor = Color.LightGray
            };
            statusStrip.Items.Add(tsslStatus);

            Controls.Add(panelRight);
            Controls.Add(panelLeft);
            Controls.Add(statusStrip);
        }

        // ─────────────────────────────────────────────
        // Helpers de construction UI
        // ─────────────────────────────────────────────
        private static void AddSectionLabel(Panel p, string text, ref int y)
        {
            y += 6;
            var lbl = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(120, 160, 220),
                Location = new Point(10, y),
                Size = new Size(258, 18)
            };
            p.Controls.Add(lbl);
            y += 22;

            // Ligne séparatrice
            var sep = new Panel
            {
                Location = new Point(10, y),
                Size = new Size(248, 1),
                BackColor = Color.FromArgb(70, 70, 100)
            };
            p.Controls.Add(sep);
            y += 6;
        }

        private static ComboBox AddCombo(Panel p, string label, ref int y, int comboWidth)
        {
            var lbl = new Label
            {
                Text = label,
                Location = new Point(10, y + 3),
                Size = new Size(100, 18),
                ForeColor = Color.LightGray,
                Font = new Font("Segoe UI", 8.5f)
            };
            var cmb = new ComboBox
            {
                Location = new Point(115, y),
                Size = new Size(comboWidth, 22),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(50, 50, 70),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            p.Controls.Add(lbl);
            p.Controls.Add(cmb);
            y += 28;
            return cmb;
        }

        private static Button AddButton(Panel p, string text, Color backColor, ref int y)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(10, y),
                Size = new Size(248, 30),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            btn.FlatAppearance.BorderSize = 0;
            p.Controls.Add(btn);
            y += 36;
            return btn;
        }

        private static NumericUpDown AddNumeric(Panel p, string label, ref int y, decimal min, decimal max, decimal val)
        {
            var lbl = new Label
            {
                Text = label,
                Location = new Point(10, y + 3),
                Size = new Size(130, 18),
                ForeColor = Color.LightGray,
                Font = new Font("Segoe UI", 8.5f)
            };
            var nud = new NumericUpDown
            {
                Location = new Point(145, y),
                Size = new Size(120, 22),
                Minimum = min,
                Maximum = max,
                Value = val,
                DecimalPlaces = 1,
                Increment = 0.5m,
                BackColor = Color.FromArgb(50, 50, 70),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            p.Controls.Add(lbl);
            p.Controls.Add(nud);
            y += 28;
            return nud;
        }

        // ─────────────────────────────────────────────
        // Câblage des événements
        // ─────────────────────────────────────────────
        private void WireEvents()
        {
            Load += MainForm_Load;
            FormClosing += MainForm_FormClosing;

            btnConnect.Click += BtnConnect_Click;
            btnSimulator.Click += BtnSimulator_Click;
            btnPause.Click += BtnPause_Click;
            btnExport.Click += BtnExport_Click;
            btnLog.Click += BtnLog_Click;

            nudTempLow.ValueChanged += ThresholdChanged;
            nudTempHigh.ValueChanged += ThresholdChanged;
            chkBeep.CheckedChanged += (s, e) =>
            {
                if (_alertManager != null)
                    _alertManager.BeepEnabled = chkBeep.Checked;
            };

            // Événements SerialService
            _serialService.DataReceived += OnDataArrived;
            _serialService.ErrorOccurred += OnSerialError;
            _serialService.Disconnected += OnDisconnected;

            // Événement SimulatorService
            _simulatorService.DataGenerated += OnDataArrived;
        }

        // ─────────────────────────────────────────────
        // Chargement / sauvegarde config
        // ─────────────────────────────────────────────
        private void LoadConfig()
        {
            _config = ConfigService.Load();
            nudTempLow.Value = (decimal)_config.ThresholdLow;
            nudTempHigh.Value = (decimal)_config.ThresholdHigh;
            chkBeep.Checked = _config.BeepEnabled;
        }

        private void SaveConfig()
        {
            _config.ThresholdLow = (double)nudTempLow.Value;
            _config.ThresholdHigh = (double)nudTempHigh.Value;
            _config.BeepEnabled = chkBeep.Checked;
            if (cmbPorts.SelectedItem != null)
                _config.PortName = cmbPorts.SelectedItem.ToString()!;
            ConfigService.Save(_config);
        }

        // ─────────────────────────────────────────────
        // Initialisation du formulaire
        // ─────────────────────────────────────────────
        private void MainForm_Load(object? sender, EventArgs e)
        {
            _chartRenderer = new ChartRenderer(chart);
            _alertManager = new AlertManager(lblAlarm)
            {
                ThresholdLow = (double)nudTempLow.Value,
                ThresholdHigh = (double)nudTempHigh.Value,
                BeepEnabled = chkBeep.Checked
            };
            _chartRenderer.UpdateThresholds((double)nudTempLow.Value, (double)nudTempHigh.Value);
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            SaveConfig();
            _serialService.Close();
            _simulatorService.Stop();
            _alertManager?.Dispose();
        }

        // ─────────────────────────────────────────────
        // Gestion des données entrantes (thread-safe)
        // ─────────────────────────────────────────────
        private void OnDataArrived(object? sender, TempData data)
        {
            // Invoke pour retourner sur le thread UI
            if (InvokeRequired)
            {
                BeginInvoke(new Action<object?, TempData>(OnDataArrived), sender, data);
                return;
            }

            _dataHistory.Add(data);

            // Limiter l'historique mémoire à 10 000 points
            if (_dataHistory.Count > 10000)
                _dataHistory.RemoveAt(0);

            // Mise à jour affichage
            lblTemp.Text = $"{data.TemperatureCelsius:F1} °C";

            var status = _alertManager!.Evaluate(data);
            bool alarming = status == AlarmStatus.Active;
            lblTemp.ForeColor = alarming ? Color.OrangeRed : Color.LimeGreen;

            _chartRenderer!.AddPoint(data, alarming);

            tsslStatus.Text = $"Dernière mesure : {data.TemperatureCelsius:F1}°C à {data.Timestamp:HH:mm:ss}  |  {_dataHistory.Count} points";
        }

        private void OnSerialError(object? sender, string message)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<object?, string>(OnSerialError), sender, message);
                return;
            }
            LogMessage($"⚠ {message}");
            tsslStatus.Text = $"Erreur : {message}";
        }

        private void OnDisconnected(object? sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<object?, EventArgs>(OnDisconnected), sender, e);
                return;
            }
            SetConnectionState(false);
            LogMessage("⛔ Périphérique déconnecté.");
        }

        // ─────────────────────────────────────────────
        // Bouton : Connexion série
        // ─────────────────────────────────────────────
        private void BtnConnect_Click(object? sender, EventArgs e)
        {
            if (_serialService.IsOpen)
            {
                _serialService.Close();
                SetConnectionState(false);
                LogMessage("Connexion série fermée.");
                return;
            }

            if (cmbPorts.SelectedItem == null)
            {
                MessageBox.Show("Veuillez sélectionner un port COM.", "Port manquant",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string port = cmbPorts.SelectedItem.ToString()!;
            int baud = int.Parse(cmbBaud.SelectedItem?.ToString() ?? "9600");

            try
            {
                _serialService.Open(port, baud);
                SetConnectionState(true);
                LogMessage($"✅ Connecté sur {port} à {baud} bauds.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Échec de connexion :\n{ex.Message}", "Erreur",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ─────────────────────────────────────────────
        // Bouton : Simulateur intégré
        // ─────────────────────────────────────────────
        private void BtnSimulator_Click(object? sender, EventArgs e)
        {
            if (_simulatorService.IsRunning)
            {
                _simulatorService.Stop();
                btnSimulator.Text = "▶ Démarrer la simulation";
                btnSimulator.BackColor = Color.FromArgb(60, 100, 170);
                LogMessage("Simulation arrêtée.");
                tsslStatus.Text = "Simulation arrêtée.";
            }
            else
            {
                _simulatorService.Start();
                btnSimulator.Text = "⏹ Arrêter la simulation";
                btnSimulator.BackColor = Color.FromArgb(160, 60, 40);
                LogMessage("Simulation démarrée.");
                tsslStatus.Text = "Simulation en cours...";
            }
        }

        // ─────────────────────────────────────────────
        // Bouton : Pause / Reprise
        // ─────────────────────────────────────────────
        private void BtnPause_Click(object? sender, EventArgs e)
        {
            if (_chartRenderer == null) return;

            _chartRenderer.IsPaused = !_chartRenderer.IsPaused;
            btnPause.Text = _chartRenderer.IsPaused ? "▶ Reprendre" : "⏸ Pause affichage";
            btnPause.BackColor = _chartRenderer.IsPaused
                ? Color.FromArgb(160, 80, 20)
                : Color.FromArgb(120, 80, 20);
        }

        // ─────────────────────────────────────────────
        // Bouton : Export CSV
        // ─────────────────────────────────────────────
        private void BtnExport_Click(object? sender, EventArgs e)
        {
            if (_dataHistory.Count == 0)
            {
                MessageBox.Show("Aucune donnée à exporter.", "Export CSV",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dlg = new SaveFileDialog
            {
                Title = "Exporter les données de température",
                Filter = "Fichiers CSV (*.csv)|*.csv|Tous les fichiers (*.*)|*.*",
                DefaultExt = "csv",
                FileName = $"temperatures_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };

            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Timestamp;TemperatureCelsius");

                foreach (var d in _dataHistory)
                    sb.AppendLine($"{d.Timestamp:yyyy-MM-dd HH:mm:ss.fff};{d.TemperatureCelsius.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}");

                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);

                MessageBox.Show($"✅ {_dataHistory.Count} mesures exportées vers :\n{dlg.FileName}",
                    "Export réussi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LogMessage($"Export CSV : {dlg.FileName} ({_dataHistory.Count} lignes)");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors de l'export :\n{ex.Message}", "Erreur",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ─────────────────────────────────────────────
        // Bouton : Afficher/masquer le journal
        // ─────────────────────────────────────────────
        private void BtnLog_Click(object? sender, EventArgs e)
        {
            bool show = rtbLog.Height == 0;
            rtbLog.Height = show ? 150 : 0;
            btnLog.Text = show ? "📋 Masquer le journal" : "📋 Voir journal alarmes";

            if (show && _alertManager != null)
            {
                rtbLog.Clear();
                foreach (var entry in _alertManager.Log)
                    rtbLog.AppendText(entry + Environment.NewLine);

                if (_alertManager.Log.Count == 0)
                    rtbLog.AppendText("(Aucune alarme enregistrée)");
            }
        }

        // ─────────────────────────────────────────────
        // Changement de seuils
        // ─────────────────────────────────────────────
        private void ThresholdChanged(object? sender, EventArgs e)
        {
            if (_alertManager == null || _chartRenderer == null) return;

            double low = (double)nudTempLow.Value;
            double high = (double)nudTempHigh.Value;

            if (low >= high)
            {
                MessageBox.Show("Le seuil bas doit être inférieur au seuil haut.", "Seuils invalides",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _alertManager.ThresholdLow = low;
            _alertManager.ThresholdHigh = high;
            _chartRenderer.UpdateThresholds(low, high);
        }

        // ─────────────────────────────────────────────
        // Helpers d'état et de log
        // ─────────────────────────────────────────────
        private void SetConnectionState(bool connected)
        {
            btnConnect.Text = connected ? "Déconnecter" : "Connecter";
            btnConnect.BackColor = connected
                ? Color.FromArgb(140, 40, 40)
                : Color.FromArgb(30, 130, 70);
            lblStatus.Text = connected ? "● Connecté" : "● Déconnecté";
            lblStatus.ForeColor = connected ? Color.LimeGreen : Color.Gray;
        }

        private void PopulateComPorts()
        {
            cmbPorts.Items.Clear();
            string[] ports = SerialPort.GetPortNames();
            cmbPorts.Items.AddRange(ports.Length > 0 ? ports : new[] { "(aucun)" });
            cmbPorts.SelectedIndex = 0;

            // Pré-sélectionner le dernier port connu
            if (!string.IsNullOrEmpty(_config.PortName))
            {
                int idx = cmbPorts.FindStringExact(_config.PortName);
                if (idx >= 0) cmbPorts.SelectedIndex = idx;
            }
        }

        private void LogMessage(string message)
        {
            rtbLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        }
    }
}
