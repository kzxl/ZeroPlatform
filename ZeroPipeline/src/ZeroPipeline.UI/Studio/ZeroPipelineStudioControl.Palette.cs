using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZeroPipeline.Core.Execution;
using ZeroPipeline.Core.Graph;
using ZeroPipeline.Core.Nodes;
using ZeroPipeline.Core.Ports;
using ZeroPipeline.Nodes.Comm;
using ZeroPipeline.Nodes.Inference;
using ZeroPipeline.Nodes.Inspection;
using ZeroPipeline.Nodes.Storage;
using ZeroPipeline.Nodes.Vision;
using ZeroPipeline.Recipe.Builder;
using ZeroPipeline.Recipe.Models;
using ZeroPipeline.Recipe.Registry;
using ZeroPipeline.Recipe.Serialization;
using ZeroPipeline.UI.Controls;
using ZeroPipeline.UI.Models;

namespace ZeroPipeline.UI.Studio
{
    public partial class ZeroPipelineStudioControl : UserControl
    {
        private void RegisterDefaultPaletteNodes()
        {
            AvailableNodes.Clear();
            AvailableNodes.Add(new PaletteNodeItem("SyntheticCameraNode", "Camera (Vision)", "Vision", Color.FromArgb(0, 229, 255), () =>
            {
                var n = new CanvasNode("cam_" + Guid.NewGuid().ToString("N").Substring(0, 4), "Synthetic Camera", "SyntheticCameraNode", "Vision");
                n.AddOutputPin("Frame", typeof(byte[]));
                n.AddOutputPin("FrameIndex", typeof(long));
                n.Properties["Width"] = "640";
                n.Properties["Height"] = "480";
                n.Properties["FrameRate"] = "30";
                return n;
            }));

            AvailableNodes.Add(new PaletteNodeItem("ImageThresholdNode", "Threshold (Vision)", "Vision", Color.FromArgb(0, 229, 255), () =>
            {
                var n = new CanvasNode("thresh_" + Guid.NewGuid().ToString("N").Substring(0, 4), "Image Threshold", "ImageThresholdNode", "Vision");
                n.AddInputPin("SourceImage", typeof(byte[]));
                n.AddOutputPin("BinaryImage", typeof(byte[]));
                n.Properties["Threshold"] = "128";
                n.Properties["Invert"] = "false";
                return n;
            }));

            AvailableNodes.Add(new PaletteNodeItem("MetrologyCaliperNode", "Caliper (Metrology)", "Inspection", Color.FromArgb(179, 136, 255), () =>
            {
                var n = new CanvasNode("caliper_" + Guid.NewGuid().ToString("N").Substring(0, 4), "Metrology Caliper", "MetrologyCaliperNode", "Inspection");
                n.AddInputPin("Image", typeof(byte[]));
                n.AddOutputPin("Measurement", typeof(InspectionResult));
                n.Properties["ExpectedWidthMm"] = "45.0";
                n.Properties["ToleranceMm"] = "0.05";
                return n;
            }));

            AvailableNodes.Add(new PaletteNodeItem("BarcodeReaderNode", "Barcode Reader", "Inspection", Color.FromArgb(255, 152, 0), () =>
            {
                var n = new CanvasNode("barcode_" + Guid.NewGuid().ToString("N").Substring(0, 4), "Barcode Reader", "BarcodeReaderNode", "Inspection");
                n.AddInputPin("Image", typeof(byte[]));
                n.AddOutputPin("Barcode", typeof(string));
                n.Properties["Symbology"] = "Code128";
                return n;
            }));

            AvailableNodes.Add(new PaletteNodeItem("TensorInferenceNode", "AI Tensor Inference", "Inference", Color.FromArgb(255, 215, 0), () =>
            {
                var n = new CanvasNode("ai_" + Guid.NewGuid().ToString("N").Substring(0, 4), "Tensor Inference", "TensorInferenceNode", "Inference");
                n.AddInputPin("InputTensor", typeof(object));
                n.AddOutputPin("OutputTensor", typeof(object));
                n.Properties["ModelPath"] = "models/inspection_model.onnx";
                return n;
            }));

            AvailableNodes.Add(new PaletteNodeItem("TsdbStorageNode", "TSDB Storage Sink", "Storage", Color.FromArgb(0, 255, 136), () =>
            {
                var n = new CanvasNode("tsdb_" + Guid.NewGuid().ToString("N").Substring(0, 4), "TSDB Sink", "TsdbStorageNode", "Storage");
                n.AddInputPin("Record", typeof(InspectionResult));
                n.Properties["RetentionDays"] = "30";
                return n;
            }));

            AvailableNodes.Add(new PaletteNodeItem("ModbusSinkNode", "Modbus / PLC Sink", "Comm", Color.FromArgb(244, 67, 54), () =>
            {
                var n = new CanvasNode("plc_" + Guid.NewGuid().ToString("N").Substring(0, 4), "Modbus PLC", "ModbusSinkNode", "Comm");
                n.AddInputPin("Inspection", typeof(InspectionResult));
                n.Properties["IpAddress"] = "192.168.1.100";
                n.Properties["Port"] = "502";
                return n;
            }));
        }

        private void PopulateToolboxPalette()
        {
            _toolboxContent.Controls.Clear();

            var groups = AvailableNodes.GroupBy(n => n.Category);
            int currentY = 4;

            foreach (var group in groups)
            {
                var lblCat = new Label
                {
                    Text = group.Key.ToUpperInvariant(),
                    ForeColor = AccentCyan,
                    Font = new Font("Segoe UI", 7.25f, FontStyle.Bold),
                    Location = new Point(4, currentY),
                    AutoSize = true
                };
                _toolboxContent.Controls.Add(lblCat);
                currentY += 18;

                foreach (var item in group)
                {
                    var btn = new Button
                    {
                        Text = "+ " + item.DisplayName,
                        FlatStyle = FlatStyle.Flat,
                        ForeColor = TextPrimary,
                        BackColor = Color.FromArgb(32, 38, 52),
                        Font = new Font("Segoe UI", 8.0f, FontStyle.Regular),
                        Location = new Point(4, currentY),
                        Size = new Size(_toolboxContent.Width - 16, 26),
                        TextAlign = ContentAlignment.MiddleLeft,
                        Cursor = Cursors.Hand
                    };
                    btn.FlatAppearance.BorderSize = 1;
                    btn.FlatAppearance.BorderColor = Color.FromArgb(45, 55, 75);

                    var currentItem = item;
                    btn.Click += (s, e) => SpawnNodeFromPalette(currentItem);

                    _toolboxContent.Controls.Add(btn);
                    currentY += 30;
                }

                currentY += 8;
            }
        }

        private void SpawnNodeFromPalette(PaletteNodeItem item)
        {
            var node = item.CreateNode();
            // Stagger position
            int count = Canvas.Nodes.Count;
            node.X = 80f + (count % 5) * 40f;
            node.Y = 80f + (count % 5) * 30f;
            Canvas.AddNode(node);
        }

    }
}
