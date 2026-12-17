using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TodoApp.Dialogs;

public partial class WallpaperCropDialog : Window
{
    private const double PreviewWidth = 660;
    private const double PreviewHeight = 390;
    private const double HandleSize = 16;
    private const double MinVisiblePixels = 64;

    private enum DragMode { None, Move, Resize }

    private readonly double _sourceAspect;
    private readonly double _ratio; // 归一化坐标下的 宽/高 比例
    private Rect _crop;
    private double _displayWidth;
    private double _displayHeight;
    private double _offsetX;
    private double _offsetY;

    private DragMode _dragMode;
    private string _dragHandle = "";
    private Point _dragStartPoint;
    private Rect _dragStartRect;

    public Rect CropRect { get; private set; }

    public WallpaperCropDialog(string imagePath, double targetAspect)
    {
        if (double.IsNaN(targetAspect) || double.IsInfinity(targetAspect) || targetAspect <= 0)
            targetAspect = 1260.0 / 820.0;

        var (bitmap, originalWidth, originalHeight, aspect) = LoadPreview(imagePath);
        InitializeComponent();

        PreviewImage.Source = bitmap;
        _sourceAspect = aspect;
        _ratio = targetAspect / _sourceAspect;

        var width = Math.Min(1.0, _ratio);
        var height = width / _ratio;
        _crop = new Rect((1 - width) / 2, (1 - height) / 2, width, height);

        Loaded += (_, _) => UpdateVisual();
    }

    private static (BitmapSource Bitmap, int Width, int Height, double Aspect) LoadPreview(string imagePath)
    {
        try
        {
            var bytes = File.ReadAllBytes(imagePath);
            int naturalWidth, naturalHeight;
            using (var probeStream = new MemoryStream(bytes, false))
            {
                var decoder = BitmapDecoder.Create(probeStream,
                    BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                if (decoder.Frames.Count == 0) throw new InvalidOperationException("No image frame.");
                var frame = decoder.Frames[0];
                naturalWidth = frame.PixelWidth;
                naturalHeight = frame.PixelHeight;
            }
            if (naturalWidth <= 0 || naturalHeight <= 0) throw new InvalidOperationException("Invalid image size.");

            using var stream = new MemoryStream(bytes, false);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            bmp.StreamSource = stream;
            if (naturalWidth > 1600) bmp.DecodePixelWidth = 1600;
            bmp.EndInit();
            bmp.Freeze();
            return (bmp, naturalWidth, naturalHeight, (double)naturalWidth / naturalHeight);
        }
        catch
        {
            throw new InvalidOperationException("Cannot load image.");
        }
    }

    private void UpdateVisual()
    {
        var hostW = PreviewHost.ActualWidth > 0 ? PreviewHost.ActualWidth : PreviewWidth;
        var hostH = PreviewHost.ActualHeight > 0 ? PreviewHost.ActualHeight : PreviewHeight;

        if (_sourceAspect >= hostW / hostH)
        {
            _displayWidth = hostW;
            _displayHeight = hostW / _sourceAspect;
            _offsetX = 0;
            _offsetY = (hostH - _displayHeight) / 2;
        }
        else
        {
            _displayHeight = hostH;
            _displayWidth = hostH * _sourceAspect;
            _offsetX = (hostW - _displayWidth) / 2;
            _offsetY = 0;
        }

        var left = _offsetX + _crop.X * _displayWidth;
        var top = _offsetY + _crop.Y * _displayHeight;
        var width = _crop.Width * _displayWidth;
        var height = _crop.Height * _displayHeight;
        var right = left + width;
        var bottom = top + height;

        SetRect(DimTop, 0, 0, hostW, top);
        SetRect(DimBottom, 0, bottom, hostW, Math.Max(0, hostH - bottom));
        SetRect(DimLeft, 0, top, left, height);
        SetRect(DimRight, right, top, Math.Max(0, hostW - right), height);

        SelectionFrame.Width = Math.Max(1, width);
        SelectionFrame.Height = Math.Max(1, height);
        Canvas.SetLeft(SelectionFrame, left);
        Canvas.SetTop(SelectionFrame, top);

        PositionHandle(HandleTL, left, top, hostW, hostH);
        PositionHandle(HandleTR, right, top, hostW, hostH);
        PositionHandle(HandleBL, left, bottom, hostW, hostH);
        PositionHandle(HandleBR, right, bottom, hostW, hostH);
    }

    private static void SetRect(FrameworkElement element, double left, double top, double width, double height)
    {
        Canvas.SetLeft(element, left);
        Canvas.SetTop(element, top);
        element.Width = Math.Max(0, width);
        element.Height = Math.Max(0, height);
    }

    private static void PositionHandle(FrameworkElement handle, double cx, double cy, double hostW, double hostH)
    {
        var x = Math.Clamp(cx - HandleSize / 2, 0, Math.Max(0, hostW - HandleSize));
        var y = Math.Clamp(cy - HandleSize / 2, 0, Math.Max(0, hostH - HandleSize));
        Canvas.SetLeft(handle, x);
        Canvas.SetTop(handle, y);
    }

    private void SelectionFrame_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragMode = DragMode.Move;
        _dragHandle = "";
        _dragStartPoint = e.GetPosition(OverlayCanvas);
        _dragStartRect = _crop;
        OverlayCanvas.CaptureMouse();
        e.Handled = true;
    }

    private void Handle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string corner }) return;
        _dragMode = DragMode.Resize;
        _dragHandle = corner;
        _dragStartPoint = e.GetPosition(OverlayCanvas);
        _dragStartRect = _crop;
        OverlayCanvas.CaptureMouse();
        e.Handled = true;
    }

    private void Overlay_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragMode == DragMode.None || !OverlayCanvas.IsMouseCaptured) return;

        var p = e.GetPosition(OverlayCanvas);
        if (_dragMode == DragMode.Move)
        {
            var dx = (p.X - _dragStartPoint.X) / _displayWidth;
            var dy = (p.Y - _dragStartPoint.Y) / _displayHeight;
            var x = Math.Clamp(_dragStartRect.X + dx, 0, Math.Max(0, 1 - _dragStartRect.Width));
            var y = Math.Clamp(_dragStartRect.Y + dy, 0, Math.Max(0, 1 - _dragStartRect.Height));
            _crop = new Rect(x, y, _dragStartRect.Width, _dragStartRect.Height);
            UpdateVisual();
            e.Handled = true;
            return;
        }

        var u = Math.Clamp((p.X - _offsetX) / _displayWidth, 0, 1);
        var v = Math.Clamp((p.Y - _offsetY) / _displayHeight, 0, 1);
        var r = _dragStartRect;
        var k = _ratio;

        double anchorX, anchorY, maxWidth, candidateWidth, candidateHeight;
        switch (_dragHandle)
        {
            case "TL":
                anchorX = r.X + r.Width;
                anchorY = r.Y + r.Height;
                maxWidth = Math.Min(anchorX, anchorY * k);
                candidateWidth = anchorX - u;
                candidateHeight = anchorY - v;
                break;
            case "TR":
                anchorX = r.X;
                anchorY = r.Y + r.Height;
                maxWidth = Math.Min(1 - anchorX, anchorY * k);
                candidateWidth = u - anchorX;
                candidateHeight = anchorY - v;
                break;
            case "BL":
                anchorX = r.X + r.Width;
                anchorY = r.Y;
                maxWidth = Math.Min(anchorX, (1 - anchorY) * k);
                candidateWidth = anchorX - u;
                candidateHeight = v - anchorY;
                break;
            default: // BR
                anchorX = r.X;
                anchorY = r.Y;
                maxWidth = Math.Min(1 - anchorX, (1 - anchorY) * k);
                candidateWidth = u - anchorX;
                candidateHeight = v - anchorY;
                break;
        }

        if (maxWidth <= 0) return;
        var minWidth = Math.Min(maxWidth,
            Math.Max(MinVisiblePixels / _displayWidth, MinVisiblePixels * k / _displayHeight));

        var width = Math.Clamp(Math.Min(candidateWidth, candidateHeight * k), minWidth, maxWidth);
        var height = width / k;

        double finalX, finalY;
        if (_dragHandle is "TL" or "BL")
            finalX = anchorX - width;
        else
            finalX = anchorX;

        if (_dragHandle is "TL" or "TR")
            finalY = anchorY - height;
        else
            finalY = anchorY;

        _crop = new Rect(
            Math.Clamp(finalX, 0, Math.Max(0, 1 - width)),
            Math.Clamp(finalY, 0, Math.Max(0, 1 - height)),
            width, height);
        UpdateVisual();
        e.Handled = true;
    }

    private void Overlay_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragMode == DragMode.None) return;
        EndDrag();
        e.Handled = true;
    }

    private void Overlay_LostMouseCapture(object sender, MouseEventArgs e) => EndDrag();

    private void EndDrag()
    {
        _dragMode = DragMode.None;
        _dragHandle = "";
        if (OverlayCanvas.IsMouseCaptured) OverlayCanvas.ReleaseMouseCapture();
    }

    private void Apply_Click(object sender, RoutedEventArgs e) => Confirm();

    private void Confirm()
    {
        CropRect = _crop;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void Root_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (PreviewHost.IsMouseOver) return;
        if (e.ButtonState != MouseButtonState.Pressed) return;
        try
        {
            DragMove();
        }
        catch
        {
            // ignore
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            Confirm();
            e.Handled = true;
        }
    }
}