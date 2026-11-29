using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using YukkuriMovieMaker.Plugin;

namespace MovingPreviewPlugin
{
    public partial class MovingPreviewControl : UserControl, ITimelineToolViewModel
    {
        private bool isPanning;
        private bool isSelecting;
        private Point dragStart;
        private Point lastPanPoint;

        public MovingPreviewControl() => InitializeComponent();

        public void SetTimelineToolInfo(TimelineToolInfo info)
        {
            if (DataContext is MovingPreviewViewModel oldVm)
                oldVm.Dispose();

            var vm = new MovingPreviewViewModel();
            vm.SetTimelineToolInfo(info);
            DataContext = vm;
        }

        private void OnMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (DataContext is not MovingPreviewViewModel vm)
                return;

            vm.ZoomAt(e.Delta > 0 ? 1.15 : 1.0 / 1.15,
                e.GetPosition(RootGrid), new Size(RootGrid.ActualWidth, RootGrid.ActualHeight));
            e.Handled = true;
        }

        private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is not MovingPreviewViewModel vm || vm.IsLocked)
                return;

            dragStart = e.GetPosition(RootGrid);
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                isSelecting = true;
                UpdateSelection(dragStart);
                SelectionRectangle.Visibility = Visibility.Visible;
            }
            else
            {
                isPanning = true;
                lastPanPoint = dragStart;
            }

            RootGrid.CaptureMouse();
            e.Handled = true;
        }

        private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (isSelecting && DataContext is MovingPreviewViewModel vm)
            {
                var rect = MakeSelection(dragStart, e.GetPosition(RootGrid));
                isSelecting = false;
                SelectionRectangle.Visibility = Visibility.Collapsed;
                if (rect.Width >= 8 && rect.Height >= 8)
                    vm.ZoomToRect(rect, new Size(RootGrid.ActualWidth, RootGrid.ActualHeight));
            }

            isPanning = false;
            if (RootGrid.IsMouseCaptured)
                RootGrid.ReleaseMouseCapture();
            e.Handled = true;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            var current = e.GetPosition(RootGrid);
            if (isSelecting)
                UpdateSelection(current);

            if (isPanning && DataContext is MovingPreviewViewModel vm)
            {
                vm.OffsetX += current.X - lastPanPoint.X;
                vm.OffsetY += current.Y - lastPanPoint.Y;
                lastPanPoint = current;
            }
        }

        private static Rect MakeSelection(Point a, Point b) => new Rect(a, b);

        private void UpdateSelection(Point current)
        {
            var rect = MakeSelection(dragStart, current);
            Canvas.SetLeft(SelectionRectangle, rect.Left);
            Canvas.SetTop(SelectionRectangle, rect.Top);
            SelectionRectangle.Width = rect.Width;
            SelectionRectangle.Height = rect.Height;
        }

        private void OnResetPosition(object sender, RoutedEventArgs e)
        {
            if (DataContext is MovingPreviewViewModel vm)
                vm.ResetView();
        }

        private void OnToggleLock(object sender, RoutedEventArgs e)
        {
            if (DataContext is MovingPreviewViewModel vm)
                vm.ToggleLock();
        }
    }
}
