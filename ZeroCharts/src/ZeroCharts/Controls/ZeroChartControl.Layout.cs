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
    public partial class ZeroChartControl : Control
    {
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdatePlotArea();
        }

        private void UpdatePlotArea()
        {
            float paddingLeft = 60f;
            float paddingBottom = 40f;
            float paddingTop = 20f;
            float paddingRight = 20f;

            if (Legend.Placement == LegendPlacement.Top) paddingTop += 28f;
            else if (Legend.Placement == LegendPlacement.Bottom) paddingBottom += 28f;
            else if (Legend.Placement == LegendPlacement.Right) paddingRight += 120f;
            else if (Legend.Placement == LegendPlacement.Left) paddingLeft += 120f;

            PlotArea = new RectangleF(
                paddingLeft,
                paddingTop,
                Math.Max(10f, Width - paddingLeft - paddingRight),
                Math.Max(10f, Height - paddingTop - paddingBottom));
        }

        private void SyncLegend()
        {
            Legend.Clear();
            foreach (var s in LineSeriesList)
                Legend.AddEntry(s.Name, s.StrokeColor, s.IsVisible, v => { s.IsVisible = v; Invalidate(); });
            foreach (var s in AreaSeriesList)
                Legend.AddEntry(s.Name, s.StrokeColor, s.IsVisible, v => { s.IsVisible = v; Invalidate(); });
            foreach (var s in BarSeriesList)
                Legend.AddEntry(s.Name, s.FillColor, s.IsVisible, v => { s.IsVisible = v; Invalidate(); });
            foreach (var s in ScatterSeriesList)
                Legend.AddEntry(s.Name, s.DefaultColor, s.IsVisible, v => { s.IsVisible = v; Invalidate(); });
            foreach (var s in CandlestickSeriesList)
                Legend.AddEntry("Candlestick", s.BullishColor, s.IsVisible, v => { s.IsVisible = v; Invalidate(); });
            foreach (var s in RadarSeriesList)
                Legend.AddEntry(s.Name, s.StrokeColor, s.IsVisible, v => { s.IsVisible = v; Invalidate(); });
            foreach (var ps in PieSeriesList)
            {
                if (ps.IsVisible)
                {
                    for (int i = 0; i < ps.Count; i++)
                    {
                        var slice = ps.Slices[i];
                        Legend.AddEntry(slice.Label, slice.Color, true);
                    }
                }
            }
        }

    }
}
