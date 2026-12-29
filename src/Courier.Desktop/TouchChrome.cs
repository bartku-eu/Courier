using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Courier;

public partial class MainWindow
{
    static bool IsTouchOrPen(IPointer pointer) => pointer.Type is PointerType.Touch or PointerType.Pen;

    static bool IsInteractiveChromeChild(Visual? source, Control bar)
    {
        for (var node = source; node != null && node != bar; node = node.GetVisualParent())
            if (node is Button or FlatTabSurface or TextBox or ComboBox or CheckBox or ToggleSwitch)
                return true;
        return false;
    }

    /// <summary>
    /// Drags a window by its custom title bar. Mouse keeps native BeginMoveDrag;
    /// touch and pen use explicit pointer capture and Position updates because
    /// native move drag is not started reliably for those pointer types.
    /// </summary>
    void AttachMoveDrag(Window window, Control bar, bool canMaximize)
    {
        IPointer? dragPointer = null;
        PixelPoint dragStartWindow = default;
        PixelPoint dragStartScreen = default;
        Point dragStartLocal = default;
        bool dragMoved = false;
        DateTime lastTapUtc = DateTime.MinValue;
        PixelPoint lastTapScreen = default;

        void EndDrag(IPointer pointer)
        {
            if (dragPointer != pointer) return;
            dragPointer = null;
            pointer.Capture(null);
            dragMoved = false;
        }

        bar.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (IsInteractiveChromeChild(e.Source as Visual, bar)) return;
            var props = e.GetCurrentPoint(bar).Properties;

            if (e.Pointer.Type == PointerType.Mouse)
            {
                if (!props.IsLeftButtonPressed) return;
                if (canMaximize && e.ClickCount == 2)
                    window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                else
                    window.BeginMoveDrag(e);
                e.Handled = true;
                return;
            }

            if (!IsTouchOrPen(e.Pointer) || props.IsRightButtonPressed) return;
            var screen = window.PointToScreen(e.GetPosition(window));
            var now = DateTime.UtcNow;
            if (canMaximize && now - lastTapUtc < TimeSpan.FromMilliseconds(550) &&
                Math.Abs(screen.X - lastTapScreen.X) <= 24 && Math.Abs(screen.Y - lastTapScreen.Y) <= 24)
            {
                lastTapUtc = DateTime.MinValue;
                window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                e.Handled = true;
                return;
            }

            lastTapUtc = now;
            lastTapScreen = screen;
            dragPointer = e.Pointer;
            dragStartWindow = window.Position;
            dragStartScreen = screen;
            dragStartLocal = e.GetPosition(window);
            dragMoved = false;
            e.Pointer.Capture(bar);
            e.Handled = true;
        }, RoutingStrategies.Tunnel, true);

        bar.PointerMoved += (_, e) =>
        {
            if (e.Pointer != dragPointer) return;
            var current = window.PointToScreen(e.GetPosition(window));
            var dx = current.X - dragStartScreen.X;
            var dy = current.Y - dragStartScreen.Y;
            if (!dragMoved && Math.Abs(dx) + Math.Abs(dy) < 4) return;

            if (!dragMoved)
            {
                dragMoved = true;
                if (window.WindowState == WindowState.Maximized)
                {
                    var scale = window.RenderScaling;
                    var ratioX = window.Bounds.Width > 0 ? dragStartLocal.X / window.Bounds.Width : 0.5;
                    var ratioY = Math.Min(1, dragStartLocal.Y / Math.Max(1, window.Bounds.Height));
                    window.WindowState = WindowState.Normal;
                    var left = (int)Math.Round(current.X - window.Bounds.Width * ratioX * scale);
                    var top = (int)Math.Round(current.Y - window.Bounds.Height * ratioY * scale);
                    dragStartWindow = new PixelPoint(left, top);
                    dragStartScreen = current;
                    window.Position = dragStartWindow;
                    e.Handled = true;
                    return;
                }
            }

            window.Position = new PixelPoint(dragStartWindow.X + dx, dragStartWindow.Y + dy);
            e.Handled = true;
        };

        bar.PointerReleased += (_, e) =>
        {
            if (e.Pointer != dragPointer) return;
            var moved = dragMoved;
            EndDrag(e.Pointer);
            if (moved) e.Handled = true;
        };
        bar.PointerCaptureLost += (_, _) =>
        {
            if (dragPointer != null) dragPointer = null;
            dragMoved = false;
        };
    }

    /// <summary>Horizontal split-pane resize for touch/pen; mouse stays on GridSplitter.</summary>
    void AttachTouchSplitter(Grid panels, GridSplitter splitter)
    {
        IPointer? pointer = null;
        double startX = 0, startLeft = 0, startRight = 0;
        const double minPane = 160;

        void End(IPointer p)
        {
            if (pointer != p) return;
            pointer = null;
            p.Capture(null);
        }

        splitter.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.Pointer.Type == PointerType.Mouse || !IsTouchOrPen(e.Pointer)) return;
            if (e.GetCurrentPoint(splitter).Properties.IsRightButtonPressed) return;
            if (panels.ColumnDefinitions.Count < 3) return;
            pointer = e.Pointer;
            startX = e.GetPosition(panels).X;
            startLeft = panels.ColumnDefinitions[0].ActualWidth;
            startRight = panels.ColumnDefinitions[2].ActualWidth;
            e.Pointer.Capture(splitter);
            e.Handled = true;
        }, RoutingStrategies.Tunnel, true);

        splitter.PointerMoved += (_, e) =>
        {
            if (e.Pointer != pointer || panels.ColumnDefinitions.Count < 3) return;
            var total = startLeft + startRight;
            if (total <= 0) return;
            var maxLeft = Math.Max(minPane, total - minPane);
            var left = Math.Clamp(startLeft + (e.GetPosition(panels).X - startX), Math.Min(minPane, maxLeft), maxLeft);
            panels.ColumnDefinitions[0].Width = new GridLength(left, GridUnitType.Star);
            panels.ColumnDefinitions[2].Width = new GridLength(total - left, GridUnitType.Star);
            e.Handled = true;
        };
        splitter.PointerReleased += (_, e) =>
        {
            if (e.Pointer != pointer) return;
            End(e.Pointer);
            e.Handled = true;
        };
        splitter.PointerCaptureLost += (_, _) =>
        {
            if (pointer != null) pointer = null;
        };
    }

    /// <summary>Opens the context menu after a touch/pen long press (released without scrolling).</summary>
    void AttachLongPressMenu(ListBox list, ContextMenu menu)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        var pointer = default(IPointer);
        ListBoxItem? pressedItem = null;
        Point start = default;
        bool longPressed = false;

        void Reset()
        {
            timer.Stop();
            pointer = null;
            pressedItem = null;
            longPressed = false;
        }

        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (pressedItem != null) longPressed = true;
        };

        list.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.Pointer.Type == PointerType.Mouse || !IsTouchOrPen(e.Pointer)) return;
            if (e.GetCurrentPoint(list).Properties.IsRightButtonPressed) return;
            pressedItem = (e.Source as Visual)?.GetSelfAndVisualAncestors().OfType<ListBoxItem>().FirstOrDefault();
            if (pressedItem == null) return;
            start = e.GetPosition(list);
            pointer = e.Pointer;
            longPressed = false;
            timer.Stop();
            timer.Start();
        }, RoutingStrategies.Tunnel, true);

        list.PointerMoved += (_, e) =>
        {
            if (pointer == null || e.Pointer != pointer) return;
            var p = e.GetPosition(list);
            if (Math.Abs(p.X - start.X) > 10 || Math.Abs(p.Y - start.Y) > 10) Reset();
        };
        list.PointerReleased += (_, e) =>
        {
            if (pointer != e.Pointer) return;
            timer.Stop();
            var open = longPressed && pressedItem != null;
            if (open && pressedItem != null)
            {
                if (!pressedItem.IsSelected)
                {
                    foreach (var item in list.Items.OfType<ListBoxItem>())
                        if (item != pressedItem) item.IsSelected = false;
                    pressedItem.IsSelected = true;
                }
                menu.Open(list);
                e.Handled = true;
            }
            Reset();
        };
        list.PointerCaptureLost += (_, _) => Reset();
        list.AddHandler(PointerWheelChangedEvent, (_, _) => Reset(), RoutingStrategies.Tunnel, true);
    }
}
