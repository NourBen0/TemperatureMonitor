using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms.DataVisualization.Charting;

namespace TemperatureMonitor
{
    /// <summary>
    /// Gère le rendu temps réel du graphique de température.
    /// Conserve un historique des 30 dernières secondes.
    /// </summary>
    public class ChartRenderer
    {
        private readonly Chart _chart;
        private readonly Series _series;
        private readonly StripLine _highLine;
        private readonly StripLine _lowLine;
        private const int WindowSeconds = 30;

        public bool IsPaused { get; set; }

        public ChartRenderer(Chart chart)
        {
            _chart = chart;

            // Zone de traçage
            var area = new ChartArea("Main")
            {
                BackColor = Color.FromArgb(30, 30, 45),
                BackSecondaryColor = Color.FromArgb(20, 20, 35),
                BackGradientStyle = GradientStyle.TopBottom
            };

            // Axe X - temps
            area.AxisX.Title = "Temps";
            area.AxisX.TitleForeColor = Color.LightGray;
            area.AxisX.LabelStyle.ForeColor = Color.LightGray;
            area.AxisX.MajorGrid.LineColor = Color.FromArgb(60, 60, 80);
            area.AxisX.LineColor = Color.Gray;
            area.AxisX.LabelStyle.Format = "HH:mm:ss";
            area.AxisX.IntervalType = DateTimeIntervalType.Seconds;
            area.AxisX.Interval = 5;

            // Axe Y - température
            area.AxisY.Title = "Température (°C)";
            area.AxisY.TitleForeColor = Color.LightGray;
            area.AxisY.LabelStyle.ForeColor = Color.LightGray;
            area.AxisY.MajorGrid.LineColor = Color.FromArgb(60, 60, 80);
            area.AxisY.LineColor = Color.Gray;
            area.AxisY.IsStartedFromZero = false;
            area.AxisY.Minimum = double.NaN; // auto
            area.AxisY.Maximum = double.NaN; // auto

            // Lignes de seuil
            _highLine = new StripLine
            {
                IntervalOffset = 35,
                StripWidth = 0.01,
                BackColor = Color.Red,
                Text = "Seuil haut",
                ForeColor = Color.Red,
                Font = new System.Drawing.Font("Arial", 7)
            };
            _lowLine = new StripLine
            {
                IntervalOffset = 10,
                StripWidth = 0.01,
                BackColor = Color.DodgerBlue,
                Text = "Seuil bas",
                ForeColor = Color.DodgerBlue,
                Font = new System.Drawing.Font("Arial", 7)
            };
            area.AxisY.StripLines.Add(_highLine);
            area.AxisY.StripLines.Add(_lowLine);

            _chart.ChartAreas.Clear();
            _chart.ChartAreas.Add(area);

            // Légende
            var legend = new Legend
            {
                BackColor = Color.FromArgb(40, 40, 60),
                ForeColor = Color.LightGray
            };
            _chart.Legends.Clear();
            _chart.Legends.Add(legend);

            // Série principale
            _series = new Series("Température")
            {
                ChartType = SeriesChartType.Line,
                XValueType = ChartValueType.DateTime,
                Color = Color.LimeGreen,
                BorderWidth = 2,
                ChartArea = "Main"
            };
            _chart.Series.Clear();
            _chart.Series.Add(_series);

            _chart.BackColor = Color.FromArgb(20, 20, 35);
        }

        /// <summary>Ajoute un point et rafraîchit le graphique.</summary>
        public void AddPoint(TempData data, bool isAlarming)
        {
            if (IsPaused) return;

            // Couleur selon alarme
            _series.Color = isAlarming ? Color.OrangeRed : Color.LimeGreen;

            // Ajouter le point
            _series.Points.AddXY(data.Timestamp.ToOADate(), data.TemperatureCelsius);

            // Garder uniquement la fenêtre de 30 secondes
            DateTime cutoff = DateTime.Now.AddSeconds(-WindowSeconds);
            while (_series.Points.Count > 0 &&
                   DateTime.FromOADate(_series.Points[0].XValue) < cutoff)
            {
                _series.Points.RemoveAt(0);
            }

            // Mettre à jour les bornes de l'axe X
            var area = _chart.ChartAreas["Main"];
            area.AxisX.Minimum = cutoff.ToOADate();
            area.AxisX.Maximum = DateTime.Now.AddSeconds(1).ToOADate();

            _chart.Invalidate();
        }

        /// <summary>Met à jour les lignes de seuil affichées.</summary>
        public void UpdateThresholds(double low, double high)
        {
            _lowLine.IntervalOffset = low;
            _highLine.IntervalOffset = high;
            _chart.Invalidate();
        }
    }
}
