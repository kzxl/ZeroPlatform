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
        private void RefreshInspector(CanvasNode? node)
        {
            _inspectorContent.Controls.Clear();

            if (node == null)
            {
                var lblEmpty = new Label
                {
                    Text = "No node selected.\n\nClick a node on the canvas to inspect its ports and parameters.",
                    ForeColor = TextMuted,
                    Dock = DockStyle.Top,
                    Height = 80
                };
                _inspectorContent.Controls.Add(lblEmpty);
                return;
            }

            int curY = 4;

            // Header Title
            var lblTitle = new Label
            {
                Text = node.Name,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = AccentCyan,
                Location = new Point(4, curY),
                AutoSize = true
            };
            _inspectorContent.Controls.Add(lblTitle);
            curY += 22;

            // Id & Type
            var lblMeta = new Label
            {
                Text = $"ID: {node.Id}\nType: {node.NodeType}\nCategory: {node.Category}",
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Regular),
                Location = new Point(4, curY),
                Size = new Size(210, 42)
            };
            _inspectorContent.Controls.Add(lblMeta);
            curY += 46;

            // Name edit
            var lblNamePrompt = new Label { Text = "Display Name:", ForeColor = TextPrimary, Location = new Point(4, curY), AutoSize = true };
            _inspectorContent.Controls.Add(lblNamePrompt);
            curY += 18;

            var txtName = new TextBox
            {
                Text = node.Name,
                Location = new Point(4, curY),
                Width = 200,
                BackColor = Color.FromArgb(32, 38, 52),
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle
            };
            txtName.TextChanged += (s, e) =>
            {
                node.Name = txtName.Text;
                lblTitle.Text = txtName.Text;
                Canvas.Invalidate();
            };
            _inspectorContent.Controls.Add(txtName);
            curY += 30;

            // Parameters section
            var lblParamHead = new Label
            {
                Text = "PARAMETERS",
                ForeColor = AccentCyan,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Location = new Point(4, curY),
                AutoSize = true
            };
            _inspectorContent.Controls.Add(lblParamHead);
            curY += 20;

            foreach (var kvp in node.Properties.ToList())
            {
                var lblKey = new Label
                {
                    Text = kvp.Key,
                    ForeColor = TextPrimary,
                    Location = new Point(4, curY),
                    AutoSize = true
                };
                _inspectorContent.Controls.Add(lblKey);
                curY += 16;

                var txtVal = new TextBox
                {
                    Text = kvp.Value,
                    Location = new Point(4, curY),
                    Width = 200,
                    BackColor = Color.FromArgb(32, 38, 52),
                    ForeColor = TextPrimary,
                    BorderStyle = BorderStyle.FixedSingle
                };
                string key = kvp.Key;
                txtVal.TextChanged += (s, e) =>
                {
                    node.Properties[key] = txtVal.Text;
                };
                _inspectorContent.Controls.Add(txtVal);
                curY += 28;
            }

            // Ports Overview
            curY += 6;
            var lblPorts = new Label
            {
                Text = $"Inputs: {node.Inputs.Count} | Outputs: {node.Outputs.Count}",
                ForeColor = TextMuted,
                Location = new Point(4, curY),
                AutoSize = true
            };
            _inspectorContent.Controls.Add(lblPorts);
            curY += 24;

            // Delete button
            var btnDel = new Button
            {
                Text = "🗑 Delete Node",
                ForeColor = AccentRed,
                BackColor = Color.FromArgb(36, 42, 56),
                FlatStyle = FlatStyle.Flat,
                Location = new Point(4, curY),
                Width = 200,
                Height = 28,
                Cursor = Cursors.Hand
            };
            btnDel.FlatAppearance.BorderColor = AccentRed;
            btnDel.Click += (s, e) =>
            {
                Canvas.RemoveNode(node);
                RefreshInspector(null);
            };
            _inspectorContent.Controls.Add(btnDel);
        }

        private void RefreshInspectorForConnection(CanvasConnection? conn)
        {
            _inspectorContent.Controls.Clear();

            if (conn == null)
            {
                RefreshInspector(null);
                return;
            }

            int curY = 4;
            var lblTitle = new Label
            {
                Text = "CONNECTION",
                Font = new Font("Segoe UI", 9.0f, FontStyle.Bold),
                ForeColor = AccentCyan,
                Location = new Point(4, curY),
                AutoSize = true
            };
            _inspectorContent.Controls.Add(lblTitle);
            curY += 24;

            var lblDetails = new Label
            {
                Text = $"From:\n  {conn.SourcePin.OwnerNode.Name}.{conn.SourcePin.Name}\n\nTo:\n  {conn.TargetPin.OwnerNode.Name}.{conn.TargetPin.Name}\n\nData Type:\n  {conn.SourcePin.DataType.Name}",
                ForeColor = TextPrimary,
                Location = new Point(4, curY),
                Size = new Size(210, 140)
            };
            _inspectorContent.Controls.Add(lblDetails);
            curY += 150;

            var btnDel = new Button
            {
                Text = "🗑 Remove Wire",
                ForeColor = AccentRed,
                BackColor = Color.FromArgb(36, 42, 56),
                FlatStyle = FlatStyle.Flat,
                Location = new Point(4, curY),
                Width = 200,
                Height = 28,
                Cursor = Cursors.Hand
            };
            btnDel.FlatAppearance.BorderColor = AccentRed;
            btnDel.Click += (s, e) =>
            {
                Canvas.RemoveConnection(conn);
                RefreshInspector(null);
            };
            _inspectorContent.Controls.Add(btnDel);
        }

    }
}
