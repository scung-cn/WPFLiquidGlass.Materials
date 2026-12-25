using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WPFLiquidGlass.Materials;

[TemplatePart(Name = "PART_Frame", Type = typeof(Border))]
[TemplatePart(Name = "PART_Interior", Type = typeof(Grid))]
[TemplatePart(Name = "PART_Surface", Type = typeof(Border))]
[TemplatePart(Name = "PART_Highlight", Type = typeof(Rectangle))]
public sealed class LiquidGlassBorder : ContentControl
{
    public static readonly DependencyProperty BackdropProperty = DependencyProperty.Register(
        nameof(Backdrop), typeof(FrameworkElement), typeof(LiquidGlassBorder),
        new PropertyMetadata(null, OnBackdropChanged));

    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius), typeof(double), typeof(LiquidGlassBorder),
        new PropertyMetadata(18.0, OnGeometryChanged), IsNonNegative);

    public static readonly DependencyProperty BlurRadiusProperty = DependencyProperty.Register(
        nameof(BlurRadius), typeof(double), typeof(LiquidGlassBorder),
        new PropertyMetadata(2.0, OnBlurChanged), IsNonNegative);

    public static readonly DependencyProperty RefractionProperty = DependencyProperty.Register(
        nameof(Refraction), typeof(double), typeof(LiquidGlassBorder),
        new PropertyMetadata(2.0, OnOpticsChanged), IsNonNegative);

    public static readonly DependencyProperty DispersionProperty = DependencyProperty.Register(
        nameof(Dispersion), typeof(double), typeof(LiquidGlassBorder),
        new PropertyMetadata(5.0, OnOpticsChanged), IsNonNegative);

    public static readonly DependencyProperty EdgeWidthProperty = DependencyProperty.Register(
        nameof(EdgeWidth), typeof(double), typeof(LiquidGlassBorder),
        new PropertyMetadata(6.0, OnOpticsChanged), IsNonNegative);

    public static readonly DependencyProperty HighlightBrushProperty = DependencyProperty.Register(
        nameof(HighlightBrush), typeof(Brush), typeof(LiquidGlassBorder));

    private readonly LiquidGlassEffect _material = new();
    private Border? _frame;
    private Grid? _interior;
    private Border? _surface;
    private Rectangle? _highlight;
    private FrameworkElement? _captureSource;
    private bool _refreshQueued;
    private bool _refreshRequested;
    private int _captureVersion;

    static LiquidGlassBorder()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(LiquidGlassBorder),
            new FrameworkPropertyMetadata(typeof(LiquidGlassBorder)));
        BorderThicknessProperty.OverrideMetadata(typeof(LiquidGlassBorder),
            new FrameworkPropertyMetadata(OnGeometryChanged));
    }

    public LiquidGlassBorder()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsVisibleChanged += (_, _) => RefreshBackdrop();
    }

    /// <summary>The background visual. When unset, the control looks for an overlapping sibling below it.</summary>
    public FrameworkElement? Backdrop { get => (FrameworkElement?)GetValue(BackdropProperty); set => SetValue(BackdropProperty, value); }

    public double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
    public double BlurRadius { get => (double)GetValue(BlurRadiusProperty); set => SetValue(BlurRadiusProperty, value); }
    public double Refraction { get => (double)GetValue(RefractionProperty); set => SetValue(RefractionProperty, value); }
    public double Dispersion { get => (double)GetValue(DispersionProperty); set => SetValue(DispersionProperty, value); }
    public double EdgeWidth { get => (double)GetValue(EdgeWidthProperty); set => SetValue(EdgeWidthProperty, value); }
    public Brush? HighlightBrush { get => (Brush?)GetValue(HighlightBrushProperty); set => SetValue(HighlightBrushProperty, value); }

    public override void OnApplyTemplate()
    {
        ClearCapture();
        if (_interior is not null)
            _interior.SizeChanged -= OnInteriorSizeChanged;

        base.OnApplyTemplate();
        _frame = GetTemplateChild("PART_Frame") as Border;
        _interior = GetTemplateChild("PART_Interior") as Grid;
        _surface = GetTemplateChild("PART_Surface") as Border;
        _highlight = GetTemplateChild("PART_Highlight") as Rectangle;
        if (_interior is not null)
            _interior.SizeChanged += OnInteriorSizeChanged;

        UpdateGeometry();
        UpdateOptics();
        RefreshBackdrop();
    }

    /// <summary>Queues a capture after a background change that does not affect WPF layout.</summary>
    public void RefreshBackdrop()
    {
        if (!IsLoaded || !IsVisible || _surface is null || Dispatcher.HasShutdownStarted)
            return;

        _refreshRequested = true;
        if (_refreshQueued)
            return;

        _refreshQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(UpdateBackdropAsync));
    }

    private async void UpdateBackdropAsync()
    {
        _refreshRequested = false;
        try
        {
            if (!IsLoaded || !IsVisible || _surface is not { ActualWidth: > 0, ActualHeight: > 0 } surface)
                return;

            var source = ResolveBackdrop();
            SetCaptureSource(source);
            if (source is null)
                return;

            int version = _captureVersion;
            var bounds = new Rect(0, 0, surface.ActualWidth, surface.ActualHeight);
            var sourceBounds = surface.TransformToVisual(source).TransformBounds(bounds);
            var bitmap = BackdropBitmap.Capture(source, sourceBounds, bounds, VisualTreeHelper.GetDpi(surface));
            double blurRadius = BlurRadius;
            var blurred = blurRadius == 0 ? bitmap : await Task.Run(() => BackdropBitmap.Blur(bitmap, blurRadius));

            if (!IsLoaded || !IsVisible || version != _captureVersion || !CanSample(source, surface))
                return;

            _material.Input = CreateImageBrush(bitmap);
            _material.BlurredInput = ReferenceEquals(bitmap, blurred) ? _material.Input : CreateImageBrush(blurred);
            surface.Effect = _material;
        }
        finally
        {
            _refreshQueued = false;
            if (_refreshRequested)
                RefreshBackdrop();
        }
    }

    private FrameworkElement? ResolveBackdrop()
    {
        if (Backdrop is { } source)
            return CanSample(source, this) ? source : null;
        if (VisualTreeHelper.GetParent(this) is not Panel panel)
            return null;

        int ownZ = Panel.GetZIndex(this);
        int ownIndex = panel.Children.IndexOf(this);
        int bestZ = int.MinValue;
        FrameworkElement? best = null;
        var bounds = new Rect(RenderSize);
        for (int i = 0; i < panel.Children.Count; i++)
        {
            if (panel.Children[i] is not FrameworkElement candidate || candidate is LiquidGlassBorder)
                continue;

            int z = Panel.GetZIndex(candidate);
            if (z > ownZ || (z == ownZ && i >= ownIndex) || z < bestZ || !CanSample(candidate, this))
                continue;

            var candidateBounds = candidate.TransformToVisual(this).TransformBounds(new Rect(candidate.RenderSize));
            if (Rect.Intersect(bounds, candidateBounds) is { Width: > 0, Height: > 0 })
            {
                best = candidate;
                bestZ = z;
            }
        }

        return best;
    }

    private bool CanSample(FrameworkElement candidate, Visual relativeTo)
    {
        return candidate.IsVisible && candidate.ActualWidth > 0 && candidate.ActualHeight > 0
            && !ReferenceEquals(candidate, this) && !candidate.IsAncestorOf(this) && !IsAncestorOf(candidate)
            && PresentationSource.FromVisual(relativeTo) is { } presentation
            && ReferenceEquals(presentation, PresentationSource.FromVisual(candidate));
    }

    private void SetCaptureSource(FrameworkElement? source)
    {
        if (ReferenceEquals(source, _captureSource))
            return;

        var handler = new ScrollChangedEventHandler(OnBackdropScrolled);
        _captureSource?.RemoveHandler(ScrollViewer.ScrollChangedEvent, handler);
        ClearCapture();
        _captureSource = source;
        _captureSource?.AddHandler(ScrollViewer.ScrollChangedEvent, handler, true);
    }

    private void ClearCapture()
    {
        _captureVersion++;
        if (_surface is not null)
            _surface.Effect = null;
        _material.Input = null;
        _material.BlurredInput = null;
    }

    private void UpdateGeometry()
    {
        if (_frame is not null)
            _frame.CornerRadius = new CornerRadius(CornerRadius);
        if (_interior is null)
            return;

        Thickness border = BorderThickness;
        double sizeLimit = Math.Min(_interior.ActualWidth, _interior.ActualHeight) / 2;
        double innerRadius = Math.Clamp(CornerRadius - (border.Left + border.Top + border.Right + border.Bottom) / 8, 0, sizeLimit);
        _interior.Clip = new RectangleGeometry(new Rect(_interior.RenderSize), innerRadius, innerRadius);
        if (_highlight is not null)
            _highlight.RadiusX = _highlight.RadiusY = Math.Max(0, innerRadius - _highlight.StrokeThickness / 2);
        _material.BorderSize = new Point(_interior.ActualWidth, _interior.ActualHeight);
        _material.CornerRadius = innerRadius;
    }

    private void UpdateOptics()
    {
        _material.RefractionDips = Refraction;
        _material.DispersionDips = Dispersion;
        _material.EffectWidth = EdgeWidth;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        LayoutUpdated += OnLayoutUpdated;
        RefreshBackdrop();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        LayoutUpdated -= OnLayoutUpdated;
        SetCaptureSource(null);
    }

    private void OnLayoutUpdated(object? sender, EventArgs e) => RefreshBackdrop();
    private void OnBackdropScrolled(object sender, ScrollChangedEventArgs e) => RefreshBackdrop();

    private void OnInteriorSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateGeometry();
        RefreshBackdrop();
    }

    private static void OnBackdropChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var glass = (LiquidGlassBorder)sender;
        glass.SetCaptureSource(null);
        glass.RefreshBackdrop();
    }

    private static void OnGeometryChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        => ((LiquidGlassBorder)sender).UpdateGeometry();

    private static void OnBlurChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        => ((LiquidGlassBorder)sender).RefreshBackdrop();

    private static void OnOpticsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        => ((LiquidGlassBorder)sender).UpdateOptics();

    private static bool IsNonNegative(object value) => value is double number && double.IsFinite(number) && number >= 0;

    private static ImageBrush CreateImageBrush(ImageSource bitmap)
    {
        var brush = new ImageBrush(bitmap);
        brush.Freeze();
        return brush;
    }
}
