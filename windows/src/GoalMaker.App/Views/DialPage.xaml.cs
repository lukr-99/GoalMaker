using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GoalMaker.App.Controls;
using GoalMaker.App.Theming;
using GoalMaker.App.ViewModels;
using GoalMaker.Core.Planning;

namespace GoalMaker.App.Views;

/// <summary>
/// The Day Dial (docs/day-dial.md). Behavior is in <see cref="DialViewModel"/> and <see cref="DialRing"/>;
/// this joins them, sizes the ring, washes the background with the hour's light and takes the page's keys.
/// </summary>
public partial class DialPage
{
    /// <summary>Under this width the callouts would be too small to read.</summary>
    private const double CalloutsNeed = 760;

    private readonly DialViewModel viewModel;
    private readonly ThemeApplier theme;

    public DialPage(DialViewModel viewModel, ThemeApplier theme)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        this.theme = theme;
        DataContext = viewModel;
        Ring.ViewModel = viewModel;
        Ring.IsOverTray = point => new Rect(TrayPanel.RenderSize).Contains(Ring.TranslatePoint(point, TrayPanel));
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        RingHost.SizeChanged += (_, e) =>
        {
            // Callouts need room beside the ring; without it the ring takes the whole width.
            var width = e.NewSize.Width >= CalloutsNeed ? DialRing.WideWidth : DialRing.NarrowWidth;
            Ring.Width = width;
            Draw();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Z && Keyboard.Modifiers == ModifierKeys.Control)
            {
                viewModel.Undo();
                e.Handled = true;
            }
        };
        Tray.PreviewKeyDown += OnTrayKey;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        viewModel.FaceChanged += OnFaceChanged;
        viewModel.Celebrate += OnCelebrate;
        viewModel.PropertyChanged += OnPropertyChanged;
        theme.Applied += OnFaceChanged;
        viewModel.Refresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        viewModel.FaceChanged -= OnFaceChanged;
        viewModel.Celebrate -= OnCelebrate;
        viewModel.PropertyChanged -= OnPropertyChanged;
        theme.Applied -= OnFaceChanged;
    }

    private void OnFaceChanged(object? sender, EventArgs e) => Draw();

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DialViewModel.SelectedId))
        {
            Draw();
        }
    }

    private void Draw()
    {
        Ring.MotionReduced = theme.MotionReduced;
        Ring.Redraw();
        TrayEmpty.Visibility = viewModel.Tray.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        TrayHint.Visibility = viewModel.Tray.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        HabitsPanel.Visibility = viewModel.Habits.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        Light();
    }

    private void Light()
    {
        // Tomorrow is looked at in the light of its morning.
        var sky = DialRules.Sky(viewModel.IsTomorrow ? viewModel.Wake + 60 : viewModel.ViewMinute);
        var alpha = DialRules.SafeAlpha(
            sky,
            sky.Alpha,
            [Hex("GM.BackgroundColor"), Hex("GM.SurfaceColor")],
            [Hex("GM.TextColor"), Hex("GM.TextMutedColor")]);
        Wash.Fill = new SolidColorBrush(Color.FromRgb((byte)sky.Red, (byte)sky.Green, (byte)sky.Blue));
        Wash.Opacity = alpha;
    }

    private string Hex(string key) => TryFindResource(key) is Color colour ? $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}" : "#000000";

    private void OnCelebrate(object? sender, EventArgs e)
    {
        if (!theme.MotionReduced && TryFindResource("GM.AccentBrush") is Brush accent && TryFindResource("GM.HeroAccentBrush") is Brush hero)
        {
            Burst.Burst([accent, hero]);
        }
    }

    // A press on a tray task starts a drag; let go without moving it picks the task. Its buttons keep their click.
    private void OnTrayPressed(object sender, MouseButtonEventArgs e)
    {
        for (var from = e.OriginalSource as DependencyObject; from is not null && !ReferenceEquals(from, sender); from = VisualTreeHelper.GetParent(from))
        {
            if (from is System.Windows.Controls.Primitives.ButtonBase)
            {
                return;
            }
        }

        if (sender is FrameworkElement { DataContext: DialTaskViewModel item })
        {
            Ring.BeginTrayDrag(item, e.GetPosition(Ring));
            e.Handled = true;
        }
    }

    private void OnTrayKey(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is not ListBoxItem { DataContext: DialTaskViewModel item } || Keyboard.Modifiers != ModifierKeys.None)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Enter:
                viewModel.PlaceNext(item.Id);
                break;
            case Key.Space:
                viewModel.ToggleDone(item.Id);
                break;
            case Key.T:
                viewModel.SendAway(item.Id);
                break;
            case Key.Delete:
                viewModel.Drop(item.Id);
                break;
            default:
                return;
        }

        e.Handled = true;
    }
}
