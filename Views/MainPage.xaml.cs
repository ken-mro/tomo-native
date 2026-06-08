using Tomo.ViewModels;
using Tomo.Views.Controls;

namespace Tomo.Views;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _vm;
    private readonly RingDrawable _ring = new();

    public MainPage(MainViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
        Ring.Drawable = _ring;
        _vm.RingChanged += UpdateRing;
        UpdateRing();
        DeviceDisplay.Current.MainDisplayInfoChanged += OnDisplayChanged;
    }

    private void OnDisplayChanged(object? sender, DisplayInfoChangedEventArgs e) => ApplyOrientationFromDisplay();

    private void UpdateRing()
    {
        _ring.Progress = _vm.Progress;
        _ring.Accent = ResColor("Accent", "#f0564b");
        _ring.Track = ResColor("Track", "#143a2a28");
        Ring.Invalidate();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.OnResumed();
        ApplyOrientationFromDisplay();
    }

    // ---- ring dial: drag around the ring to adjust the time while paused ----
    // One full turn = 60 minutes (clockwise adds), snapped to whole minutes in the
    // engine. Ports useRingDial.ts. The drag is relative to a base captured on press,
    // so it stays stable even as the displayed remaining time updates mid-drag.
    private const double MinutesPerRevolution = 60;
    private bool _dialing;
    private double _cx, _cy, _lastAngle, _totalAngle;
    private long _baseMs;

    private void OnRingStart(object? sender, TouchEventArgs e)
    {
        if (!_vm.CanAdjust || e.Touches.Length == 0) return;
        // Stop the surrounding ScrollView from stealing the drag (otherwise it
        // claims the gesture after the first vertical move and the dial freezes).
        LockScroll(true);
        _cx = Ring.Width / 2;
        _cy = Ring.Height / 2;
        _lastAngle = AngleOf(e.Touches[0]);
        _baseMs = _vm.RemainingMs;
        _totalAngle = 0;
        _dialing = true;
    }

    private void OnRingDrag(object? sender, TouchEventArgs e)
    {
        if (!_dialing || e.Touches.Length == 0) return;
        var a = AngleOf(e.Touches[0]);
        // Per-move delta, unwrapped across the ±180° seam (screen-y grows down, so a
        // clockwise drag yields a positive delta → adds time).
        var step = a - _lastAngle;
        if (step > Math.PI) step -= 2 * Math.PI;
        else if (step < -Math.PI) step += 2 * Math.PI;
        _totalAngle += step;
        _lastAngle = a;
        var minutes = (long)Math.Round(_totalAngle / (2 * Math.PI) * MinutesPerRevolution);
        _vm.AdjustRemaining(_baseMs + minutes * 60_000L);
    }

    private void OnRingEnd(object? sender, TouchEventArgs e)
    {
        _dialing = false;
        LockScroll(false);
    }

    private double AngleOf(PointF p) => Math.Atan2(p.Y - _cy, p.X - _cx);

    /// <summary>
    /// Keep the surrounding ScrollView from stealing an in-progress ring drag. Android
    /// just blocks the parent's touch interception (auto-resets next gesture); iOS/Mac
    /// temporarily disable the UIScrollView's own scrolling and restore it on release.
    /// </summary>
    private void LockScroll(bool locked)
    {
#if ANDROID
        if (locked && Ring?.Handler?.PlatformView is Android.Views.View v)
            v.Parent?.RequestDisallowInterceptTouchEvent(true);
#elif IOS || MACCATALYST
        if (PageScroll?.Handler?.PlatformView is UIKit.UIScrollView sv)
            sv.ScrollEnabled = !locked;
#endif
    }

    // ---- orientation: reflow the card to a compact two-column landscape layout ----
    // Mirrors the web app's landscape PWA view (ring on the left; tabs, banner and the
    // controls column on the right). Only short landscape (phones) reflows — a tall,
    // wide window (e.g. desktop / tablet) keeps the centered portrait card, like the web.
    private bool? _landscape;

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        // OnSizeAllocated can report stale (pre-rotation) dimensions, so the actual
        // decision is read from DeviceDisplay; this just re-triggers the check.
        ApplyOrientationFromDisplay();
    }

    private void ApplyOrientationFromDisplay()
    {
        var info = DeviceDisplay.Current.MainDisplayInfo;
        var heightDip = info.Density > 0 ? info.Height / info.Density : info.Height;
        // Only short (phone) landscape reflows to the compact two-column layout — a
        // tall, wide window (tablet/desktop) keeps the centered card, like the web app.
        var landscape = info.Orientation == DisplayOrientation.Landscape && heightDip < 600;
        if (_landscape == landscape) return;
        _landscape = landscape;
        ApplyOrientation(landscape);
    }

    private void ApplyOrientation(bool landscape)
    {
        if (landscape)
        {
            // No scrolling in landscape: the compact two-column layout is sized to fit
            // the short landscape viewport, so the whole timer is visible at once (the
            // user asked for no up/down scrolling here — only Settings scrolls). With
            // scrolling off the ScrollView bounds its content to the viewport, so the
            // card's "*" row gets a real height and the card centers within it.
            PageScroll.Orientation = ScrollOrientation.Neither;
            CardBorder.VerticalOptions = LayoutOptions.Center;

            // Wider card + tighter padding so the right column fits the tabs without
            // clipping and the whole card fits the short landscape height. Mirrors the
            // web app's landscape layout (a wider card, compact spacing).
            RootGrid.MaximumWidthRequest = 760;
            RootGrid.Padding = new Thickness(14, 8);
            CardBorder.Padding = new Thickness(18, 14);

            CardGrid.ColumnDefinitions = Cols(GridLength.Auto, GridLength.Star);
            CardGrid.RowDefinitions = Rows(GridLength.Auto, GridLength.Auto, GridLength.Star);
            CardGrid.RowSpacing = 10;

            Place(RingView, row: 0, col: 0, rowSpan: 3);
            RingView.VerticalOptions = LayoutOptions.Center;
            RingView.WidthRequest = RingView.HeightRequest = 184;

            Place(TabsView, row: 0, col: 1);
            Place(BannerView, row: 1, col: 1);
            Place(SideView, row: 2, col: 1);
            SideView.Spacing = 10;

            RingTime.FontSize = 46;
            RingMode.IsVisible = false;
            BannerSubLabel.IsVisible = false;
        }
        else
        {
            // Portrait can be taller than the screen on small devices, so allow scroll.
            PageScroll.Orientation = ScrollOrientation.Vertical;
            CardBorder.VerticalOptions = LayoutOptions.Start;

            RootGrid.MaximumWidthRequest = 480;
            RootGrid.Padding = new Thickness(18, 18, 18, 32);
            CardBorder.Padding = new Thickness(24, 26, 24, 30);

            CardGrid.ColumnDefinitions = Cols(GridLength.Star);
            CardGrid.RowDefinitions = Rows(GridLength.Auto, GridLength.Auto, GridLength.Auto, GridLength.Auto);
            CardGrid.RowSpacing = 20;

            Place(RingView, row: 2, col: 0, rowSpan: 1);
            RingView.VerticalOptions = LayoutOptions.Center;
            RingView.WidthRequest = RingView.HeightRequest = 260;

            Place(TabsView, row: 0, col: 0);
            Place(BannerView, row: 1, col: 0);
            Place(SideView, row: 3, col: 0);
            SideView.Spacing = 20;

            RingTime.FontSize = 60;
            RingMode.IsVisible = true;
            BannerSubLabel.IsVisible = true;
        }

        Ring.Invalidate();
    }

    private static ColumnDefinitionCollection Cols(params GridLength[] widths)
    {
        var c = new ColumnDefinitionCollection();
        foreach (var w in widths) c.Add(new ColumnDefinition(w));
        return c;
    }

    private static RowDefinitionCollection Rows(params GridLength[] heights)
    {
        var r = new RowDefinitionCollection();
        foreach (var h in heights) r.Add(new RowDefinition(h));
        return r;
    }

    private static void Place(BindableObject view, int row, int col, int rowSpan = 1, int colSpan = 1)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, col);
        Grid.SetRowSpan(view, rowSpan);
        Grid.SetColumnSpan(view, colSpan);
    }

    private static Color ResColor(string key, string fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var v) == true && v is Color c
            ? c
            : Color.FromArgb(fallback);
}
