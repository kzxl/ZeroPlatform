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
        private HitTestResult? FindNearestHit(Point mousePos)
        {
            double mouseDataX = XAxis.FromScreen(mousePos.X, PlotArea.Left, PlotArea.Width, invert: false);
            double mouseDataY = YAxis.FromScreen(mousePos.Y, PlotArea.Top, PlotArea.Height, invert: true);

            // 1. Check Bar Series
            if (BarSeriesList.Count > 0 && CategoryAxis.Count > 0)
            {
                int catIdx = CategoryAxis.GetCategoryAtScreen(mousePos.X, PlotArea.Left, PlotArea.Width);
                if (catIdx >= 0 && catIdx < CategoryAxis.Count)
                {
                    string cat = CategoryAxis.Categories[catIdx];
                    for (int i = 0; i < BarSeriesList.Count; i++)
                    {
                        var bs = BarSeriesList[i];
                        if (!bs.IsVisible) continue;
                        var item = bs.FindByCategory(cat);
                        if (item != null)
                        {
                            float px = CategoryAxis.GetSlotCenter(catIdx, PlotArea.Left, PlotArea.Width);
                            float py = YAxis.ToScreen(item.Value, PlotArea.Top, PlotArea.Height, invert: true);
                            return new HitTestResult(bs.Name, cat, $"{item.Value:F1}", new PointF(px, py), bs.FillColor);
                        }
                    }
                }
            }

            // 2. Check Scatter Series
            foreach (var sc in ScatterSeriesList)
            {
                if (!sc.IsVisible) continue;
                var pt = sc.FindNearest(mouseDataX, mouseDataY, 100.0);
                if (pt != null)
                {
                    float px = XAxis.ToScreen(pt.X, PlotArea.Left, PlotArea.Width, invert: false);
                    float py = YAxis.ToScreen(pt.Y, PlotArea.Top, PlotArea.Height, invert: true);
                    return new HitTestResult(sc.Name, $"X: {pt.X:F1}", $"Y: {pt.Y:F1}", new PointF(px, py), sc.DefaultColor);
                }
            }

            // 3. Fallback: Generic coordinate
            return new HitTestResult("Cursor", $"X: {mouseDataX:F1}", $"Y: {mouseDataY:F1}", mousePos, ChartPalette.CrosshairLine);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            // Check Legend Click
            if (e.Button == MouseButtons.Left && Legend.HandleClick(e.Location))
            {
                Invalidate();
                return;
            }

            if (e.Button == MouseButtons.Right)
            {
                _isPanning = true;
                _panStartPoint = e.Location;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _mousePos = e.Location;

            if (_isPanning)
            {
                float dx = e.X - _panStartPoint.X;
                float dy = e.Y - _panStartPoint.Y;

                double shiftX = -(dx / PlotArea.Width) * XAxis.Range;
                double shiftY = (dy / PlotArea.Height) * YAxis.Range;

                XAxis.SetRange(XAxis.Min + shiftX, XAxis.Max + shiftX);
                YAxis.SetRange(YAxis.Min + shiftY, YAxis.Max + shiftY);
                _panStartPoint = e.Location;
            }

            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right)
            {
                _isPanning = false;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            double zoomFactor = e.Delta > 0 ? 0.85 : 1.15;

            double midX = XAxis.FromScreen(e.X, PlotArea.Left, PlotArea.Width, invert: false);
            double midY = YAxis.FromScreen(e.Y, PlotArea.Top, PlotArea.Height, invert: true);

            double newSpanX = XAxis.Range * zoomFactor;
            double newSpanY = YAxis.Range * zoomFactor;

            XAxis.SetRange(midX - (newSpanX * 0.5), midX + (newSpanX * 0.5));
            YAxis.SetRange(midY - (newSpanY * 0.5), midY + (newSpanY * 0.5));

            Invalidate();
        }

    }
}
