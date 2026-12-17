using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Dev.Mobium.Shop;

// The small pieces every screen is made of. Ids are UI Automation ids, and
// the same as the other apps' test ids.

/// <summary>A part of a screen with an id of its own: a panel has no presence in UI Automation.</summary>
class Part : Border
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    class Peer(Part p) : FrameworkElementAutomationPeer(p)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override bool IsControlElementCore() => true;
    }
}

/// <summary>A button that can be the chosen one of several, and says so.</summary>
class Pill : Button
{
    public bool Chosen { get; init; }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    class Peer(Pill p) : ButtonAutomationPeer(p), ISelectionItemProvider
    {
        public override object GetPattern(PatternInterface i) => i == PatternInterface.SelectionItem ? this : base.GetPattern(i);
        public bool IsSelected => ((Pill)Owner).Chosen;
        public IRawElementProviderSimple? SelectionContainer => null;
        public void AddToSelection() => Select();
        public void RemoveFromSelection() { }
        public void Select() => ((IInvokeProvider)this).Invoke();
    }
}

static class Ui
{
    public static readonly Color Morpho = Color.FromRgb(0x15, 0x65, 0xC0);
    public static readonly Brush MorphoBrush = new SolidColorBrush(Morpho);
    public static readonly Brush Tint = new SolidColorBrush(Color.FromArgb(0x38, 0x15, 0x65, 0xC0));
    public static readonly Brush Faint = new SolidColorBrush(Color.FromArgb(0x1C, 0x80, 0x80, 0x80));
    public static readonly Brush Edge = new SolidColorBrush(Color.FromArgb(0x80, 0x80, 0x80, 0x80));
    public static readonly Brush Red = new SolidColorBrush(Color.FromRgb(0xD3, 0x2F, 0x2F));

    public static T Id<T>(this T e, string? id) where T : DependencyObject
    {
        if (id is not null) AutomationProperties.SetAutomationId(e, id);
        return e;
    }

    public static T Named<T>(this T e, string name) where T : DependencyObject
    {
        AutomationProperties.SetName(e, name);
        return e;
    }

    public static TextBlock Text(string s, string? id = null, double size = 14, bool bold = false, Brush? color = null)
    {
        var t = new TextBlock
        {
            Text = s, FontSize = size, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        };
        if (color is not null) t.Foreground = color;
        return t.Id(id);
    }

    public static Button Button(string s, string? id, Action act, bool main = false, bool enabled = true)
    {
        var b = new Button { Content = s, Padding = new Thickness(14, 6, 14, 6), IsEnabled = enabled };
        if (main)
        {
            if (Application.Current.TryFindResource("AccentButtonStyle") is Style accent) b.Style = accent;
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.Margin = new Thickness(0, 8, 0, 0);
        }
        b.Click += (_, _) => act();
        return b.Id(id);
    }

    public static Pill Pill(string s, string id, bool chosen, Action act)
    {
        var b = new Pill
        {
            Content = s, Chosen = chosen, Padding = new Thickness(12, 5, 12, 5), Margin = new Thickness(0, 0, 8, 0),
            BorderBrush = chosen ? MorphoBrush : Edge, Background = chosen ? Tint : Brushes.Transparent,
        };
        b.Click += (_, _) => act();
        return b.Id(id);
    }

    public static StackPanel Column(double gap, params UIElement?[] kids) => Stack(Orientation.Vertical, gap, kids);
    public static StackPanel Row(double gap, params UIElement?[] kids) => Stack(Orientation.Horizontal, gap, kids);

    static StackPanel Stack(Orientation o, double gap, UIElement?[] kids)
    {
        var p = new StackPanel { Orientation = o };
        foreach (var k in kids.OfType<FrameworkElement>())
        {
            if (p.Children.Count > 0)
            {
                var m = k.Margin;
                k.Margin = o == Orientation.Vertical ? new Thickness(m.Left, m.Top + gap, m.Right, m.Bottom)
                    : new Thickness(m.Left + gap, m.Top, m.Right, m.Bottom);
            }
            p.Children.Add(k);
        }
        return p;
    }

    /// <summary>
    /// One thing at the left and one at the right, read in that order: a
    /// DockPanel needs the right one first, and a screen reader then said
    /// each amount before what it is.
    /// </summary>
    public static Grid Ends(UIElement left, UIElement right)
    {
        var g = new Grid { ColumnDefinitions = { new(), new() { Width = GridLength.Auto } }, Children = { left, right } };
        Grid.SetColumn(right, 1);
        return g;
    }

    public static ScrollViewer Scroll(UIElement content, string? id) => new ScrollViewer
    {
        Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false,
    }.Id(id);

    /// <summary>A product's photograph, filling its frame. Decorative, so it has no presence for a screen reader.</summary>
    public static FrameworkElement Photo(string id, double width, double height)
    {
        var b = new Border { Height = height, CornerRadius = new CornerRadius(10) };
        if (width > 0) b.Width = width;
        b.Background = new ImageBrush(new BitmapImage(new Uri($"pack://application:,,,/Products/product_{id}.jpg")))
            { Stretch = Stretch.UniformToFill };
        return b;
    }

    /// <summary>A choice among a few options: a button that opens a menu.</summary>
    public static Button Choice(string id, string label, IEnumerable<(string Id, string Label)> options, Action<string> pick)
    {
        var b = new Button { Content = label, Padding = new Thickness(12, 5, 12, 5) };
        var menu = new ContextMenu { PlacementTarget = b, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var (oid, olabel) in options)
        {
            var i = new MenuItem { Header = olabel }.Id(oid);
            i.Click += (_, _) => pick(oid);
            menu.Items.Add(i);
        }
        b.Click += (_, _) => menu.IsOpen = true;
        return b.Id(id);
    }

    /// <summary>The Mobium mark, drawn from mobium-mark.svg's numbers, as the other apps draw it.</summary>
    public static FrameworkElement Mark(double size)
    {
        var c = new Canvas { Width = 586, Height = 580 };
        foreach (var (from, to, x1, x2, d) in new[]
        {
            ("#763CFB", "#5832FA", 3, 196, "M3,224 C283,264 229,593 3,579 Z"),
            ("#02BCC1", "#01CBDD", 392, 583, "M585,224 C305,264 359,593 585,579 Z"),
            ("#4C59FC", "#3552FD", 0, 290, "M8,0 C156,9 306,154 290,358 C106,202 -38,254 8,0 Z"),
            ("#0F70FC", "#00BAFC", 298, 585, "M580,0 C432,9 282,154 298,358 C482,202 626,254 580,0 Z"),
        })
            c.Children.Add(new Path
            {
                Data = Geometry.Parse(d),
                Fill = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(from),
                    (Color)ColorConverter.ConvertFromString(to), new Point(x1, 0), new Point(x2, 0))
                    { MappingMode = BrushMappingMode.Absolute },
            });
        return new Viewbox { Child = c, Width = size, Height = size };
    }

    /// <summary>Asks before something is lost. The answer is one of the two buttons, never a key held over.</summary>
    public static bool Ask(Window owner, string question, string yes, string yesId, string? no, string noId)
    {
        var w = new Window
        {
            Owner = owner, Title = "Please confirm", WindowStartupLocation = WindowStartupLocation.CenterOwner,
            SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, MinWidth = 320,
        };
        var buttons = Row(8, Button(yes, yesId, () => w.DialogResult = true));
        if (no is not null)
        {
            var cancel = Button(no, noId, () => w.DialogResult = false);
            cancel.IsCancel = true;
            cancel.Margin = new Thickness(8, 0, 0, 0);
            buttons.Children.Add(cancel);
        }
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        w.Content = new Border { Padding = new Thickness(22), Child = Column(20, Text(question, size: 15), buttons) };
        return w.ShowDialog() == true;
    }
}
