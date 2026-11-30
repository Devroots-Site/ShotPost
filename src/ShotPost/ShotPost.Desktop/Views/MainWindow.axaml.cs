using Avalonia;
using Avalonia.Controls;

namespace ShotPost.Views;

public partial class MainWindow : Window
{
    /// <summary>Below this window width the navigation moves to the top (class "compact").</summary>
    private const double CompactBreakpoint = 760;

    public MainWindow()
    {
        InitializeComponent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ClientSizeProperty)
            Classes.Set("compact", ClientSize.Width < CompactBreakpoint);
    }
}
