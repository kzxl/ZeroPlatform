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
    /// <summary>
    /// Interactive Pipeline Studio hosting the node canvas, collapsible toolbox palette,
    /// dynamic property inspector, and continuous execution control toolbar.
    /// </summary>
    public partial class ZeroPipelineStudioControl : UserControl
    {
        // Core Visual Components
        public ZeroPipelineCanvas Canvas { get; }
        private readonly Panel _topToolbar;
        private readonly Panel _leftToolbox;
        private readonly Panel _rightInspector;
        private readonly Panel _toolboxContent;
        private readonly Panel _inspectorContent;

        // Toolbar Controls
        private readonly Button _btnRun;
        private readonly Button _btnStep;
        private readonly Button _btnPause;
        private readonly Button _btnReset;
        private readonly Button _btnFit;
        private readonly Button _btnLoad;
        private readonly Button _btnSave;
        private readonly Label _lblStatus;

        // Execution engine state
        private PipelineExecutor? _executor;
        private CancellationTokenSource? _continuousCts;
        private bool _isRunningContinuous;
        private long _cycleCount;
        private DateTime _lastCycleTime = DateTime.UtcNow;

        // Registered Node Types for Palette
        public List<PaletteNodeItem> AvailableNodes { get; } = new List<PaletteNodeItem>();

        // Colors
        private static readonly Color BgDark = Color.FromArgb(18, 21, 28);
        private static readonly Color PanelBg = Color.FromArgb(24, 29, 40);
        private static readonly Color HeaderBg = Color.FromArgb(32, 39, 54);
        private static readonly Color BorderColor = Color.FromArgb(45, 55, 75);
        private static readonly Color TextPrimary = Color.FromArgb(240, 245, 255);
        private static readonly Color TextMuted = Color.FromArgb(144, 164, 174);
        private static readonly Color AccentCyan = Color.FromArgb(0, 229, 255);
        private static readonly Color AccentGreen = Color.FromArgb(0, 230, 118);
        private static readonly Color AccentRed = Color.FromArgb(255, 23, 68);

        public ZeroPipelineStudioControl()
        {
            BackColor = BgDark;
            DoubleBuffered = true;
            Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);

            // 0. Center Canvas
            Canvas = new ZeroPipelineCanvas
            {
                Dock = DockStyle.Fill
            };

            // 1. Top Toolbar
            _topToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = PanelBg,
                Padding = new Padding(6, 6, 6, 6)
            };

            _btnRun = CreateToolbarButton("▶ Run", Color.FromArgb(0, 200, 83), (s, e) => ToggleRunContinuous());
            _btnStep = CreateToolbarButton("⏭ Step", Color.FromArgb(3, 169, 244), async (s, e) => await StepExecutionAsync());
            _btnPause = CreateToolbarButton("⏸ Pause", Color.FromArgb(255, 179, 0), (s, e) => PauseExecution());
            _btnReset = CreateToolbarButton("🔄 Reset", Color.FromArgb(120, 144, 156), async (s, e) => await ResetExecutionAsync());
            _btnFit = CreateToolbarButton("⛶ Fit", Color.FromArgb(149, 117, 205), (s, e) => Canvas.ZoomToFit());
            _btnLoad = CreateToolbarButton("📂 Load", Color.FromArgb(96, 125, 139), (s, e) => PromptLoadRecipe());
            _btnSave = CreateToolbarButton("💾 Save", Color.FromArgb(96, 125, 139), (s, e) => PromptSaveRecipe());

            _lblStatus = new Label
            {
                Text = "Status: Ready | Cycles: 0 | Exec: 0.00 ms",
                ForeColor = TextMuted,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Regular)
            };

            // Layout toolbar buttons from left
            var buttonFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                WrapContents = false,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            buttonFlow.Controls.Add(_btnRun);
            buttonFlow.Controls.Add(_btnStep);
            buttonFlow.Controls.Add(_btnPause);
            buttonFlow.Controls.Add(_btnReset);
            buttonFlow.Controls.Add(_btnFit);
            buttonFlow.Controls.Add(_btnLoad);
            buttonFlow.Controls.Add(_btnSave);

            _topToolbar.Controls.Add(_lblStatus);
            _topToolbar.Controls.Add(buttonFlow);

            // 2. Left Toolbox Panel
            _leftToolbox = new Panel
            {
                Dock = DockStyle.Left,
                Width = 210,
                BackColor = PanelBg
            };

            var toolboxHeader = CreatePanelHeader("TOOLBOX PALETTE", _leftToolbox, 210);
            _toolboxContent = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = PanelBg,
                Padding = new Padding(6)
            };
            _leftToolbox.Controls.Add(_toolboxContent);
            _leftToolbox.Controls.Add(toolboxHeader);

            // 3. Right Property Inspector Panel
            _rightInspector = new Panel
            {
                Dock = DockStyle.Right,
                Width = 240,
                BackColor = PanelBg
            };

            var inspectorHeader = CreatePanelHeader("PROPERTY INSPECTOR", _rightInspector, 240);
            _inspectorContent = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = PanelBg,
                Padding = new Padding(8)
            };
            _rightInspector.Controls.Add(_inspectorContent);
            _rightInspector.Controls.Add(inspectorHeader);

            Canvas.NodeSelected += (s, node) => RefreshInspector(node);
            Canvas.ConnectionSelected += (s, conn) => RefreshInspectorForConnection(conn);

            // Add controls
            Controls.Add(Canvas);
            Controls.Add(_leftToolbox);
            Controls.Add(_rightInspector);
            Controls.Add(_topToolbar);

            // Populate Toolbox items
            RegisterDefaultPaletteNodes();
            PopulateToolboxPalette();

            // Initial Inspector state
            RefreshInspector(null);
        }

        private Button CreateToolbarButton(string text, Color accent, EventHandler onClick)
        {
            var btn = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                ForeColor = TextPrimary,
                BackColor = Color.FromArgb(36, 43, 58),
                Font = new Font("Segoe UI", 8.0f, FontStyle.Bold),
                Height = 30,
                AutoSize = true,
                Cursor = Cursors.Hand,
                Margin = new Padding(2, 0, 4, 0)
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = accent;
            btn.Click += onClick;
            return btn;
        }

        private Panel CreatePanelHeader(string title, Panel parentPanel, int originalWidth)
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = HeaderBg,
                Padding = new Padding(6, 0, 4, 0)
            };

            var lbl = new Label
            {
                Text = title,
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Dock = DockStyle.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = true
            };

            var btnToggle = new Button
            {
                Text = "⮜",
                FlatStyle = FlatStyle.Flat,
                ForeColor = TextMuted,
                BackColor = Color.Transparent,
                Dock = DockStyle.Right,
                Width = 24,
                Cursor = Cursors.Hand
            };
            btnToggle.FlatAppearance.BorderSize = 0;

            bool isCollapsed = false;
            btnToggle.Click += (s, e) =>
            {
                isCollapsed = !isCollapsed;
                if (isCollapsed)
                {
                    parentPanel.Width = 28;
                    btnToggle.Text = "⮞";
                    lbl.Visible = false;
                }
                else
                {
                    parentPanel.Width = originalWidth;
                    btnToggle.Text = "⮜";
                    lbl.Visible = true;
                }
            };

            header.Controls.Add(btnToggle);
            header.Controls.Add(lbl);
            return header;
        }

        private void SafeInvoke(Action action)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(action); } catch { }
            }
            else
            {
                action();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                PauseExecution();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Descriptor for registered node palette items that can be spawned onto the canvas.
    /// </summary>
    public sealed class PaletteNodeItem
    {
        public string NodeType { get; }
        public string DisplayName { get; }
        public string Category { get; }
        public Color CategoryColor { get; }
        public Func<CanvasNode> CreateNode { get; }

        public PaletteNodeItem(string nodeType, string displayName, string category, Color categoryColor, Func<CanvasNode> createNode)
        {
            NodeType = nodeType;
            DisplayName = displayName;
            Category = category;
            CategoryColor = categoryColor;
            CreateNode = createNode;
        }

        public override string ToString() => $"{DisplayName} ({Category})";
    }
}
