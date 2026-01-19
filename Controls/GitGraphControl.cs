using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Collections.Generic;
using System.Linq;

namespace Digit.Controls
{
    public class GitGraphControl : FrameworkElement
    {
        public static readonly DependencyProperty GraphDataProperty =
            DependencyProperty.Register("GraphData", typeof(Digit.Services.GraphData), typeof(GitGraphControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public Digit.Services.GraphData GraphData
        {
            get { return (Digit.Services.GraphData)GetValue(GraphDataProperty); }
            set { SetValue(GraphDataProperty, value); }
        }

        private const double RowHeight = 28.0;
        private const double LaneWidth = 14.0;
        private const double NodeRadius = 10.0; // Avatar circle radius
        
        private Digit.Services.GraphNode? _hoveredNode;
        private string? _hoveredBranchName;
        private Digit.Services.GraphNode? _draggedNode;
        private bool _isDragging = false;
        private DateTime _lastClickTime = DateTime.MinValue;
        private Digit.Services.GraphNode? _lastClickedNode = null;

        protected override Size MeasureOverride(Size availableSize)
        {
            if (GraphData == null || !GraphData.Nodes.Any()) return new Size(0, 0);
            return new Size(availableSize.Width, GraphData.Nodes.Count * RowHeight + 20);
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            InvalidateVisual();
        }

        private readonly List<Brush> _laneColors = new() 
        { 
            Brushes.DodgerBlue, Brushes.MediumSeaGreen, Brushes.Orange, Brushes.MediumOrchid, Brushes.HotPink, Brushes.Gold 
        };

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _hoveredNode = null;
            _hoveredBranchName = null;
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            
            if (GraphData == null || !GraphData.Nodes.Any()) return;
            
            var pos = e.GetPosition(this);
            
            // Find node under cursor
            Digit.Services.GraphNode? clickedNode = null;
            foreach (var node in GraphData.Nodes)
            {
                var center = GetPoint(node);
                var distance = (pos - center).Length;
                if (distance <= NodeRadius * 2)
                {
                    clickedNode = node;
                    break;
                }
            }
            
            if (clickedNode != null)
            {
                // Check for double-click (within 300ms and same node)
                var now = DateTime.Now;
                if (_lastClickedNode == clickedNode && (now - _lastClickTime).TotalMilliseconds < 300)
                {
                    // Double-click detected
                    var args = new BranchDoubleClickEventArgs
                    {
                        Commit = clickedNode.Commit
                    };
                    BranchDoubleClick?.Invoke(this, args);
                    _lastClickTime = DateTime.MinValue;
                    _lastClickedNode = null;
                    e.Handled = true;
                    return;
                }
                
                _lastClickTime = now;
                _lastClickedNode = clickedNode;
                _draggedNode = clickedNode;
                _isDragging = true;
                CaptureMouse();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            
            if (GraphData == null || !GraphData.Nodes.Any()) return;
            
            var pos = e.GetPosition(this);
            
            if (_isDragging && _draggedNode != null)
            {
                // Check if we're over another node (potential drop target)
                foreach (var node in GraphData.Nodes)
                {
                    if (node == _draggedNode) continue;
                    
                    var center = GetPoint(node);
                    var distance = (pos - center).Length;
                    if (distance <= NodeRadius * 2)
                    {
                        // Potential drop target - highlight it
                        _hoveredNode = node;
                        InvalidateVisual();
                        return;
                    }
                }
            }
            
            // Normal hover behavior
            _hoveredNode = null;
            _hoveredBranchName = null;
            
            // Find node under cursor
            foreach (var node in GraphData.Nodes)
            {
                var center = GetPoint(node);
                var distance = (pos - center).Length;
                if (distance <= NodeRadius * 2)
                {
                    _hoveredNode = node;
                    var branchRef = node.Commit.Refs.FirstOrDefault(r => r.Type == Digit.Services.RefType.Branch || r.Type == Digit.Services.RefType.RemoteBranch);
                    if (branchRef != null)
                    {
                        _hoveredBranchName = branchRef.Name;
                    }
                    InvalidateVisual();
                    break;
                }
            }
            
            if (_hoveredNode == null && !_isDragging)
            {
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            
            if (_isDragging && _draggedNode != null)
            {
                var pos = e.GetPosition(this);
                
                // Check if we dropped on another node
                foreach (var node in GraphData.Nodes)
                {
                    if (node == _draggedNode) continue;
                    
                    var center = GetPoint(node);
                    var distance = (pos - center).Length;
                    if (distance <= NodeRadius * 2)
                    {
                        // Show context menu for merge/rebase
                        ShowBranchContextMenu(_draggedNode, node, e.GetPosition(this));
                        break;
                    }
                }
                
                _isDragging = false;
                _draggedNode = null;
                ReleaseMouseCapture();
                InvalidateVisual();
            }
        }


        private void ShowBranchContextMenu(Digit.Services.GraphNode sourceNode, Digit.Services.GraphNode targetNode, System.Windows.Point position)
        {
            // This will be handled by the parent view/viewmodel
            // For now, we'll raise a custom event or use a dependency property callback
            var args = new BranchDragDropEventArgs
            {
                SourceCommit = sourceNode.Commit,
                TargetCommit = targetNode.Commit,
                Position = position
            };
            
            BranchDragDrop?.Invoke(this, args);
        }

        public event EventHandler<BranchDragDropEventArgs>? BranchDragDrop;
        public event EventHandler<BranchDoubleClickEventArgs>? BranchDoubleClick;

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            // Clip the drawing to the control's bounds
            drawingContext.PushClip(new RectangleGeometry(new Rect(RenderSize)));

            if (GraphData == null || !GraphData.Nodes.Any()) 
            {
                drawingContext.Pop();
                return;
            }

            // Draw Edges First (only if not fully collapsed)
            double laneWidth = GetLaneWidth();
            bool drawEdges = laneWidth > 2.0;

            if (drawEdges)
            {
                var edgePenThickness = 2.0;

                foreach (var edge in GraphData.Edges)
                {
                    var brush = _laneColors[edge.ColorIndex % _laneColors.Count];
                    var pen = new Pen(brush, edgePenThickness);
                    
                    var p1 = GetPoint(edge.From);
                    var p2 = GetPoint(edge.To);

                    if (edge.From.Lane == edge.To.Lane)
                    {
                        // Straight vertical line
                        drawingContext.DrawLine(pen, p1, p2);
                    }
                    else
                    {
                        // Rectangular path: vertical down, horizontal across, vertical down
                        var midY = p1.Y + (p2.Y - p1.Y) / 2;
                        var p1Down = new Point(p1.X, midY);
                        var p2Across = new Point(p2.X, midY);
                        
                        // Draw rectangular path
                        drawingContext.DrawLine(pen, p1, p1Down); // Vertical down from source
                        drawingContext.DrawLine(pen, p1Down, p2Across); // Horizontal across
                        drawingContext.DrawLine(pen, p2Across, p2); // Vertical down to target
                    }
                }
            }

            // Draw Nodes as Circles with Author Initials
        var authorColors = new List<Color>
        {
            Color.FromRgb(30, 144, 255),   // DodgerBlue
            Color.FromRgb(60, 179, 113),   // MediumSeaGreen
            Color.FromRgb(255, 140, 0),    // DarkOrange
            Color.FromRgb(186, 85, 211),   // MediumOrchid
            Color.FromRgb(255, 105, 180),  // HotPink
            Color.FromRgb(255, 215, 0)     // Gold
        };

            foreach (var node in GraphData.Nodes)
            {
                var center = GetPoint(node);
                
                // Check if Merge Commit (more than 1 parent)
                if (node.Commit.ParentShas.Count > 1)
                {
                    // Merge Commit: Small Dot
                    var radius = 4.0;
                    var brush = _laneColors[node.ColorIndex % _laneColors.Count];

                    // Highlight hovered
                    if (_hoveredNode == node)
                    {
                        drawingContext.DrawEllipse(Brushes.White, null, center, radius + 2, radius + 2);
                    }

                    drawingContext.DrawEllipse(brush, null, center, radius, radius);
                }
                else
                {
                    // Normal Commit: Avatar
                    var avatarRadius = 10.0; 
                    
                    // Highlight hovered node with outer ring
                    if (_hoveredNode == node)
                    {
                        drawingContext.DrawEllipse(Brushes.White, null, center, avatarRadius + 2, avatarRadius + 2);
                    }
                    
                    bool drawnGravatar = false;
                    if (!string.IsNullOrEmpty(node.Commit.GravatarUrl))
                    {
                        try 
                        {
                            var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                            bitmap.BeginInit();
                            bitmap.UriSource = new Uri(node.Commit.GravatarUrl);
                            bitmap.DecodePixelWidth = 40;
                            bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                            bitmap.EndInit();

                            var brush = new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill };
                            drawingContext.DrawEllipse(brush, new Pen(Brushes.White, 1.5), center, avatarRadius, avatarRadius);
                            drawnGravatar = true;
                        }
                        catch 
                        {
                            // Fallback to initials on error
                        }
                    }

                    if (!drawnGravatar)
                    {
                        // Get author color based on ColorIndex
                        var authorColor = authorColors[node.Commit.ColorIndex % authorColors.Count];
                        var authorBrush = new SolidColorBrush(authorColor);
                        
                        // Draw avatar circle background
                        drawingContext.DrawEllipse(authorBrush, new Pen(Brushes.White, 1.5), center, avatarRadius, avatarRadius);
                        
                        // Draw author initials
                        if (!string.IsNullOrEmpty(node.Commit.AuthorInitials))
                        {
                            var initialsText = new FormattedText(
                                node.Commit.AuthorInitials,
                                System.Globalization.CultureInfo.CurrentCulture,
                                FlowDirection.LeftToRight,
                                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                                9,
                                Brushes.White,
                                VisualTreeHelper.GetDpi(this).PixelsPerDip);
                            
                            var textPos = new Point(
                                center.X - initialsText.Width / 2,
                                center.Y - initialsText.Height / 2);
                            
                            drawingContext.DrawText(initialsText, textPos);
                        }
                    }
                }
            }
            
            // Draw tooltip for hovered branch
            if (_hoveredNode != null && !string.IsNullOrEmpty(_hoveredBranchName))
            {
                var center = GetPoint(_hoveredNode);
                var tooltipText = new FormattedText(
                    _hoveredBranchName,
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"),
                    11,
                    Brushes.White,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
                
                var tooltipRect = new Rect(
                    center.X + NodeRadius + 5,
                    center.Y - tooltipText.Height / 2,
                    tooltipText.Width + 8,
                    tooltipText.Height + 4);
                
                drawingContext.DrawRectangle(new SolidColorBrush(Color.FromArgb(220, 30, 30, 30)), new Pen(Brushes.Gray, 1), tooltipRect);
                drawingContext.DrawText(tooltipText, new Point(tooltipRect.X + 4, tooltipRect.Y + 2));
            }
            
            drawingContext.Pop();
        }

        private double GetLaneWidth()
        {
            double maxLaneWidth = 14.0;
            // Reserve space for the "collapsed" state (vertical line)
            double collapsedThreshold = 60.0; 
            double availableForLanes = Math.Max(0, ActualWidth - collapsedThreshold);
            int totalLanes = GraphData != null ? Math.Max(1, GraphData.MaxLanes) : 1;
            
            double laneWidth = Math.Min(maxLaneWidth, availableForLanes / totalLanes);
            
            // Force 0 if very small to ensure perfect alignment (single vertical line)
            if (laneWidth < 0.5) laneWidth = 0;
            
            return laneWidth;
        }

        private Point GetPoint(Digit.Services.GraphNode node)
        {
            double laneWidth = GetLaneWidth();
            // Center in X lane + Margin (increased to 24 for better visual separation)
            return new Point(24 + node.X * laneWidth, RowHeight / 2 + node.Y * RowHeight);
        }
    }
}
