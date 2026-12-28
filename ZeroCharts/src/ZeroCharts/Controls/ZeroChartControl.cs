using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using ZeroCharts.Axis;
using ZeroCharts.DataModels;
using ZeroCharts.Interaction;

namespace ZeroCharts.Controls
{
    /// <summary>
    /// Hardware-accelerated industrial telemetry and analytical chart control for WinForms.
    /// Supports Line, Area, Bar, Candlestick, Scatter, Pie/Doughnut, Radar, Heatmap, and Gantt charts.
    /// </summary>
    public partial class ZeroChartControl : Control
    {
        public ChartAxis XAxis { get; } = new ChartAxis("X Axis");
        public ChartAxis YAxis { get; } = new ChartAxis("Y Axis");
        public CategoryAxis CategoryAxis { get; } = new CategoryAxis("Categories");

        // Series Collections
        public List<LineSeries> LineSeriesList { get; } = new List<LineSeries>();
        public List<AreaSeries> AreaSeriesList { get; } = new List<AreaSeries>();
        public List<BarSeries> BarSeriesList { get; } = new List<BarSeries>();
        public List<CandlestickSeries> CandlestickSeriesList { get; } = new List<CandlestickSeries>();
        public List<ScatterSeries> ScatterSeriesList { get; } = new List<ScatterSeries>();
        public List<PieSeries> PieSeriesList { get; } = new List<PieSeries>();
        public List<RadarSeries> RadarSeriesList { get; } = new List<RadarSeries>();
        public List<GanttSeries> GanttSeriesList { get; } = new List<GanttSeries>();
        public HeatmapSeries? ActiveHeatmap { get; set; }

        public ChartLegend Legend { get; } = new ChartLegend();

        public bool ShowCrosshair { get; set; } = true;
        public bool ShowGrid { get; set; } = true;
        public bool ShowTooltip { get; set; } = true;

        private Point _mousePos = new Point(-1, -1);
        private bool _isPanning = false;
        private Point _panStartPoint;

        public RectangleF PlotArea { get; private set; }

        public ZeroChartControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);

            BackColor = ChartPalette.BackgroundDark;
            ForeColor = ChartPalette.AxisText;
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        }

        #region Add Series Helpers

        public void AddSeries(LineSeries series)
        {
            if (series != null) { LineSeriesList.Add(series); AutoFit(); }
        }

        public void AddSeries(AreaSeries series)
        {
            if (series != null) { AreaSeriesList.Add(series); AutoFit(); }
        }

        public void AddSeries(BarSeries series)
        {
            if (series != null) { BarSeriesList.Add(series); AutoFit(); }
        }

        public void AddSeries(CandlestickSeries series)
        {
            if (series != null) { CandlestickSeriesList.Add(series); AutoFit(); }
        }

        public void AddSeries(ScatterSeries series)
        {
            if (series != null) { ScatterSeriesList.Add(series); AutoFit(); }
        }

        public void AddSeries(PieSeries series)
        {
            if (series != null) { PieSeriesList.Add(series); Invalidate(); }
        }

        public void AddSeries(RadarSeries series)
        {
            if (series != null) { RadarSeriesList.Add(series); Invalidate(); }
        }

        public void AddSeries(GanttSeries series)
        {
            if (series != null) { GanttSeriesList.Add(series); AutoFit(); }
        }

        #endregion

        public void AutoFit()
        {
            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;

            foreach (var ls in LineSeriesList)
            {
                if (ls.Count > 0 && ls.IsVisible)
                {
                    if (ls.MinX < minX) minX = ls.MinX;
                    if (ls.MaxX > maxX) maxX = ls.MaxX;
                    if (ls.MinY < minY) minY = ls.MinY;
                    if (ls.MaxY > maxY) maxY = ls.MaxY;
                }
            }

            foreach (var as_ in AreaSeriesList)
            {
                if (as_.Count > 0 && as_.IsVisible)
                {
                    if (as_.MinX < minX) minX = as_.MinX;
                    if (as_.MaxX > maxX) maxX = as_.MaxX;
                    if (as_.MinY < minY) minY = as_.MinY;
                    if (as_.MaxY > maxY) maxY = as_.MaxY;
                    if (as_.Baseline < minY) minY = as_.Baseline;
                }
            }

            foreach (var sc in ScatterSeriesList)
            {
                if (sc.Count > 0 && sc.IsVisible)
                {
                    if (sc.MinX < minX) minX = sc.MinX;
                    if (sc.MaxX > maxX) maxX = sc.MaxX;
                    if (sc.MinY < minY) minY = sc.MinY;
                    if (sc.MaxY > maxY) maxY = sc.MaxY;
                }
            }

            // Sync categories for Bar series
            var catSet = new List<string>();
            foreach (var bs in BarSeriesList)
            {
                if (bs.Count > 0 && bs.IsVisible)
                {
                    if (bs.MinValue < minY) minY = bs.MinValue;
                    if (bs.MaxValue > maxY) maxY = bs.MaxValue;

                    for (int i = 0; i < bs.Count; i++)
                    {
                        string c = bs.Items[i].Category;
                        if (!catSet.Contains(c)) catSet.Add(c);
                    }
                }
            }
            if (catSet.Count > 0)
            {
                CategoryAxis.SetCategories(catSet);
                if (minX == double.MaxValue)
                {
                    minX = 0;
                    maxX = Math.Max(1, catSet.Count);
                }
            }

            foreach (var cs in CandlestickSeriesList)
            {
                if (cs.Count > 0 && cs.IsVisible)
                {
                    if (cs.MinPrice < minY) minY = cs.MinPrice;
                    if (cs.MaxPrice > maxY) maxY = cs.MaxPrice;
                    double tMin = cs.MinTime.Ticks;
                    double tMax = cs.MaxTime.Ticks;
                    if (tMin < minX) minX = tMin;
                    if (tMax > maxX) maxX = tMax;
                }
            }

            if (minX < maxX) XAxis.SetRange(minX, maxX);
            if (minY < maxY)
            {
                double margin = (maxY - minY) * 0.06;
                YAxis.SetRange(minY - margin, maxY + margin);
            }

            Invalidate();
        }

        #region Render Routines

        #endregion

        #region Export & Snapshot APIs

        /// <summary>
        /// Captures the chart directly into a System.Drawing.Bitmap in memory.
        /// </summary>
        public Bitmap ToBitmap(int width = 0, int height = 0)
        {
            int w = width > 0 ? width : Math.Max(Width, 400);
            int h = height > 0 ? height : Math.Max(Height, 300);

            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                RenderChart(g, new Rectangle(0, 0, w, h));
            }
            return bmp;
        }

        /// <summary>
        /// Saves high-resolution chart snapshot to disk.
        /// </summary>
        public void SaveImage(string filePath, ImageFormat? format = null, int width = 0, int height = 0)
        {
            if (string.IsNullOrEmpty(filePath)) throw new ArgumentNullException(nameof(filePath));
            using var bmp = ToBitmap(width, height);
            bmp.Save(filePath, format ?? ImageFormat.Png);
        }

        #endregion

        #region Mouse Interactions

        #endregion
    }
}
