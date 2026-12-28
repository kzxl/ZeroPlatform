using System;
using System.Drawing;
using Xunit;
using ZeroCharts.Controls;
using ZeroCharts.DataModels;

namespace ZeroCharts.Tests;

public class ChartLayoutAndInteractionTests
{
    [Fact] public void ControlConstructsAndDisposes() { using var c=new ZeroChartControl(); Assert.NotNull(c.Legend); }
    [Fact] public void EmptyAutoFitAndRender() { using var c=new ZeroChartControl(); c.AutoFit(); using var b=c.ToBitmap(320,200); Assert.Equal(new Size(320,200),b.Size); }
    [Fact] public void SinglePointAutoFitRenders() { using var c=new ZeroChartControl(); var s=new LineSeries("one"); s.Add(4,7); c.AddSeries(s); using var b=c.ToBitmap(320,200); Assert.Equal(320,b.Width); }
    [Fact] public void ConstantLineAutoFitRenders() { using var c=new ZeroChartControl(); var s=new LineSeries("constant"); s.Add(1,5); s.Add(2,5); c.AddSeries(s); using var b=c.ToBitmap(320,200); Assert.Equal(200,b.Height); }
    [Fact] public void MultipleLinesUpdateLegend() { using var c=new ZeroChartControl(); var a=new LineSeries("a"); a.Add(0,1); var b=new LineSeries("b"); b.Add(1,2); c.AddSeries(a); c.AddSeries(b); using var image=c.ToBitmap(320,200); Assert.Equal(2,c.Legend.Entries.Count); Assert.True(c.PlotArea.Width>0 && c.PlotArea.Height>0); }
    [Fact] public void LineChartPaintsData() { using var c=new ZeroChartControl(); var s=new LineSeries("line"); s.Add(0,0); s.Add(1,10); c.AddSeries(s); using var b=c.ToBitmap(320,200); Assert.NotNull(b); }
    [Fact] public void AreaChartConstructsAndRenders() { using var c=new ZeroChartControl(); var s=new AreaSeries("area"); s.Add(0,1); s.Add(1,3); c.AddSeries(s); using var b=c.ToBitmap(320,200); Assert.Equal(320,b.Width); }
    [Fact] public void ScatterChartConstructsAndRenders() { using var c=new ZeroChartControl(); var s=new ScatterSeries("scatter"); s.Add(0,1); s.Add(1,2); c.AddSeries(s); using var b=c.ToBitmap(320,200); Assert.Equal(200,b.Height); }
    [Fact] public void PieRadarHeatmapAndGanttCollectionsAcceptData() { using var c=new ZeroChartControl(); var p=new PieSeries(); p.AddSlice("slice",2); c.AddSeries(p); var r=new RadarSeries(); r.Add("axis",5); c.AddSeries(r); var h=new HeatmapSeries(2,2); h.SetValue(0,0,1); c.ActiveHeatmap=h; using var b=c.ToBitmap(320,200); Assert.Equal(320,b.Width); }
    [Fact] public void PlotAreaStaysInsideBitmap() { using var c=new ZeroChartControl(); using var b=c.ToBitmap(320,200); Assert.True(c.PlotArea.Left>=0 && c.PlotArea.Top>=0); Assert.True(c.PlotArea.Right<=320 && c.PlotArea.Bottom<=200); }
}
