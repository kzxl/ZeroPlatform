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
        public void AttachExecutor(PipelineExecutor executor)
        {
            if (_executor != null)
            {
                _executor.NodeExecuting -= OnNodeExecuting;
                _executor.NodeCompleted -= OnNodeCompleted;
                _executor.NodeFaulted -= OnNodeFaulted;
            }

            _executor = executor;

            if (_executor != null)
            {
                _executor.NodeExecuting += OnNodeExecuting;
                _executor.NodeCompleted += OnNodeCompleted;
                _executor.NodeFaulted += OnNodeFaulted;
            }
        }

        private void OnNodeExecuting(IPipelineNode node, PipelineContext ctx)
        {
            SafeInvoke(() =>
            {
                var cNode = Canvas.Nodes.FirstOrDefault(n => n.Id == node.Id || n.Name == node.Name);
                if (cNode != null)
                {
                    cNode.SetManualExecutionState(NodeState.Running);
                    Canvas.Invalidate();
                }
            });
        }

        private void OnNodeCompleted(IPipelineNode node, double durationMs)
        {
            SafeInvoke(() =>
            {
                var cNode = Canvas.Nodes.FirstOrDefault(n => n.Id == node.Id || n.Name == node.Name);
                if (cNode != null)
                {
                    cNode.SetManualExecutionState(NodeState.Completed, durationMs, cNode.ExecutionCount + 1);
                    Canvas.Invalidate();
                }
            });
        }

        private void OnNodeFaulted(IPipelineNode node, Exception ex)
        {
            SafeInvoke(() =>
            {
                var cNode = Canvas.Nodes.FirstOrDefault(n => n.Id == node.Id || n.Name == node.Name);
                if (cNode != null)
                {
                    cNode.SetManualExecutionState(NodeState.Faulted);
                    Canvas.Invalidate();
                }
            });
        }

        public async Task StepExecutionAsync()
        {
            if (_executor == null)
            {
                BuildExecutorFromCanvas();
            }

            if (_executor == null) return;

            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                await _executor.ExecuteStepAsync().ConfigureAwait(false);
                sw.Stop();

                _cycleCount++;
                SafeInvoke(() =>
                {
                    _lblStatus.Text = $"Status: Stepped | Cycles: {_cycleCount} | Last: {sw.Elapsed.TotalMilliseconds:F2} ms";
                    Canvas.Invalidate();
                });
            }
            catch (Exception ex)
            {
                SafeInvoke(() =>
                {
                    _lblStatus.Text = $"Status: Faulted ({ex.Message})";
                    Canvas.Invalidate();
                });
            }
        }

        public void ToggleRunContinuous()
        {
            if (_isRunningContinuous)
            {
                PauseExecution();
            }
            else
            {
                StartContinuousExecution();
            }
        }

        public void StartContinuousExecution()
        {
            if (_isRunningContinuous) return;

            if (_executor == null)
            {
                BuildExecutorFromCanvas();
            }

            if (_executor == null) return;

            _isRunningContinuous = true;
            _btnRun.Text = "⏹ Stop";
            _btnRun.BackColor = AccentRed;
            _continuousCts = new CancellationTokenSource();

            var token = _continuousCts.Token;
            Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    try
                    {
                        await _executor.ExecuteStepAsync(cancellationToken: token).ConfigureAwait(false);
                        _cycleCount++;
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        SafeInvoke(() =>
                        {
                            _lblStatus.Text = $"Fault: {ex.Message}";
                        });
                        break;
                    }

                    sw.Stop();
                    double elapsed = sw.Elapsed.TotalMilliseconds;

                    SafeInvoke(() =>
                    {
                        _lblStatus.Text = $"Status: Running | Cycles: {_cycleCount} | Step: {elapsed:F2} ms";
                    });

                    // Modest yield to keep UI responsive
                    await Task.Delay(10, token).ConfigureAwait(false);
                }

                SafeInvoke(() =>
                {
                    _isRunningContinuous = false;
                    _btnRun.Text = "▶ Run";
                    _btnRun.BackColor = Color.FromArgb(0, 200, 83);
                    _lblStatus.Text = $"Status: Stopped | Cycles: {_cycleCount}";
                    Canvas.Invalidate();
                });
            }, token);
        }

        public void PauseExecution()
        {
            if (_continuousCts != null)
            {
                _continuousCts.Cancel();
                _continuousCts.Dispose();
                _continuousCts = null;
            }

            _isRunningContinuous = false;
            _btnRun.Text = "▶ Run";
            _btnRun.BackColor = Color.FromArgb(0, 200, 83);
            _lblStatus.Text = $"Status: Paused | Cycles: {_cycleCount}";
        }

        public async Task ResetExecutionAsync()
        {
            PauseExecution();

            if (_executor != null)
            {
                await _executor.ResetAsync().ConfigureAwait(false);
            }

            _cycleCount = 0;
            foreach (var node in Canvas.Nodes)
            {
                node.SetManualExecutionState(NodeState.Idle, 0, 0);
            }

            SafeInvoke(() =>
            {
                _lblStatus.Text = "Status: Reset | Cycles: 0";
                Canvas.Invalidate();
            });
        }

        private void BuildExecutorFromCanvas()
        {
            try
            {
                var recipe = ExportToRecipe();
                var builder = new RecipeGraphBuilder();
                var graph = builder.BuildGraph(recipe);
                AttachExecutor(new PipelineExecutor(graph));
            }
            catch (Exception ex)
            {
                _lblStatus.Text = $"Build Error: {ex.Message}";
            }
        }

        public RecipeModel ExportToRecipe(string recipeName = "Canvas Recipe")
        {
            var recipe = new RecipeModel
            {
                Name = recipeName,
                CreatedAtUtc = DateTime.UtcNow
            };

            foreach (var node in Canvas.Nodes)
            {
                var nodeModel = new NodeRecipeModel
                {
                    Id = node.Id,
                    Name = node.Name,
                    NodeType = node.NodeType
                };

                // Store node coordinates in parameters for full visual state persistence
                nodeModel.Parameters["__X"] = node.X.ToString(CultureInfo.InvariantCulture);
                nodeModel.Parameters["__Y"] = node.Y.ToString(CultureInfo.InvariantCulture);

                foreach (var p in node.Properties)
                {
                    nodeModel.Parameters[p.Key] = p.Value;
                }

                recipe.Nodes.Add(nodeModel);
            }

            foreach (var conn in Canvas.Connections)
            {
                recipe.Connections.Add(new ConnectionRecipeModel
                {
                    SourceNodeId = conn.SourcePin.OwnerNode.Id,
                    SourcePortName = conn.SourcePin.Name,
                    TargetNodeId = conn.TargetPin.OwnerNode.Id,
                    TargetPortName = conn.TargetPin.Name
                });
            }

            return recipe;
        }

        public void LoadFromRecipe(RecipeModel recipe)
        {
            if (recipe == null) return;

            Canvas.Clear();
            var nodeMap = new Dictionary<string, CanvasNode>(StringComparer.OrdinalIgnoreCase);

            foreach (var nodeModel in recipe.Nodes)
            {
                float x = 100f, y = 100f;
                if (nodeModel.Parameters.TryGetValue("__X", out var xStr) && float.TryParse(xStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedX))
                    x = parsedX;
                if (nodeModel.Parameters.TryGetValue("__Y", out var yStr) && float.TryParse(yStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedY))
                    y = parsedY;

                // Lookup in palette to get pin signatures
                var paletteItem = AvailableNodes.FirstOrDefault(a => string.Equals(a.NodeType, nodeModel.NodeType, StringComparison.OrdinalIgnoreCase));
                CanvasNode cNode;
                if (paletteItem != null)
                {
                    cNode = paletteItem.CreateNode();
                    cNode.Id = nodeModel.Id;
                    cNode.Name = nodeModel.Name;
                    cNode.X = x;
                    cNode.Y = y;
                }
                else
                {
                    cNode = new CanvasNode(nodeModel.Id, nodeModel.Name, nodeModel.NodeType, "General", x, y);
                }

                // Copy user parameters
                foreach (var kvp in nodeModel.Parameters)
                {
                    if (kvp.Key.StartsWith("__")) continue;
                    cNode.Properties[kvp.Key] = kvp.Value;
                }

                Canvas.AddNode(cNode);
                nodeMap[cNode.Id] = cNode;
                if (!string.IsNullOrEmpty(cNode.Name))
                {
                    nodeMap[cNode.Name] = cNode;
                }
            }

            // Connect pins
            foreach (var connModel in recipe.Connections)
            {
                if (nodeMap.TryGetValue(connModel.SourceNodeId, out var srcNode) &&
                    nodeMap.TryGetValue(connModel.TargetNodeId, out var tgtNode))
                {
                    var srcPin = srcNode.Outputs.FirstOrDefault(p => string.Equals(p.Name, connModel.SourcePortName, StringComparison.OrdinalIgnoreCase));
                    var tgtPin = tgtNode.Inputs.FirstOrDefault(p => string.Equals(p.Name, connModel.TargetPortName, StringComparison.OrdinalIgnoreCase));

                    if (srcPin != null && tgtPin != null)
                    {
                        Canvas.Connect(srcPin, tgtPin);
                    }
                }
            }

            Canvas.ZoomToFit();
        }

        public string SaveRecipeJson()
        {
            var recipe = ExportToRecipe();
            return RecipeJsonSerializer.Serialize(recipe);
        }

        public void LoadRecipeJson(string json)
        {
            var recipe = RecipeJsonSerializer.Deserialize(json);
            LoadFromRecipe(recipe);
        }

        private void PromptSaveRecipe()
        {
            using var sfd = new SaveFileDialog
            {
                Filter = "Pipeline Recipe (*.recipe.json)|*.recipe.json|All Files (*.*)|*.*",
                FileName = "inspection_pipeline.recipe.json"
            };

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string json = SaveRecipeJson();
                    File.WriteAllText(sfd.FileName, json);
                    _lblStatus.Text = $"Saved: {Path.GetFileName(sfd.FileName)}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error saving recipe: {ex.Message}", "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void PromptLoadRecipe()
        {
            using var ofd = new OpenFileDialog
            {
                Filter = "Pipeline Recipe (*.recipe.json)|*.recipe.json|All Files (*.*)|*.*"
            };

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string json = File.ReadAllText(ofd.FileName);
                    LoadRecipeJson(json);
                    _lblStatus.Text = $"Loaded: {Path.GetFileName(ofd.FileName)}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading recipe: {ex.Message}", "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

    }
}
