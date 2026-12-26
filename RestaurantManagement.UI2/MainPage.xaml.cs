namespace RestaurantManagement.UI2;
public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
        SizeChanged += OnPageSizeChanged;
    }

    private void OnPageSizeChanged(object? sender, EventArgs e)
    {
        var compact = Width < 900;
        Sidebar.IsVisible = !compact;
        RootGrid.ColumnDefinitions[0].Width = compact ? new GridLength(0) : new GridLength(230);
        StatsGrid.ColumnDefinitions = compact
            ? new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Star) }
            : new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Star), new(GridLength.Star), new(GridLength.Star) };
        StatsGrid.RowDefinitions = compact
            ? new RowDefinitionCollection { new(GridLength.Auto), new(GridLength.Auto) }
            : new RowDefinitionCollection { new(GridLength.Auto) };
        for (var i = 0; i < StatsGrid.Children.Count; i++)
        {
            if (StatsGrid.Children[i] is Border card)
            {
                Grid.SetRow(card, compact ? i / 2 : 0);
                Grid.SetColumn(card, compact ? i % 2 : i);
            }
        }
        if (compact)
        {
            PanelsGrid.ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Star) };
            foreach (var child in PanelsGrid.Children) Grid.SetColumn(child, 0);
            PanelsGrid.RowDefinitions = new RowDefinitionCollection { new(GridLength.Auto), new(GridLength.Auto) };
            for (var i = 0; i < PanelsGrid.Children.Count; i++) Grid.SetRow(PanelsGrid.Children[i], i);
        }
        else
        {
            PanelsGrid.ColumnDefinitions = new ColumnDefinitionCollection { new(1.5, GridUnitType.Star), new(GridLength.Star) };
            PanelsGrid.RowDefinitions = new RowDefinitionCollection { new(GridLength.Auto) };
            for (var i = 0; i < PanelsGrid.Children.Count; i++) { Grid.SetRow(PanelsGrid.Children[i], 0); Grid.SetColumn(PanelsGrid.Children[i], i); }
        }
    }
}