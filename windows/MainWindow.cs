using System.Web;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using static Dev.Mobium.Shop.Ui;

namespace Dev.Mobium.Shop;

enum Tab { shop, cart, orders }

/// <summary>A screen over a tab's own: what it is, and the product or order it shows.</summary>
record Route(string Screen, string Id = "");

/// <summary>The store on Windows: a menu bar, the phone's three tabs down the side, and the screen.</summary>
partial class MainWindow : Window
{
    readonly Store shop = new();
    readonly Checkout checkout = new();
    readonly Dictionary<Tab, List<Route>> paths = Enum.GetValues<Tab>().ToDictionary(t => t, _ => new List<Route>());
    readonly ContentControl side = new() { Focusable = false }, body = new() { Focusable = false };
    readonly MenuItem backItem, bugsItem;
    Tab tab = Tab.shop;

    List<Route> Path => paths[tab];
    Route? Here => Path.LastOrDefault();

    public MainWindow()
    {
        Title = "Morpho Market";
        Width = 960;
        Height = 700;
        MinWidth = 820;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        MenuItem Item(string name, string keys, Key key, ModifierKeys mods, Action act)
        {
            var i = new MenuItem { Header = name, InputGestureText = keys };
            i.Click += (_, _) => act();
            if (key != Key.None) InputBindings.Add(new KeyBinding(new Command(act), key, mods));
            return i;
        }
        backItem = Item("Back", "Alt+Left", Key.Left, ModifierKeys.Alt, Back);
        bugsItem = Item("Bugs", "", Key.None, ModifierKeys.None, () => Push(new("bugs")));
        var menu = new Menu
        {
            Items =
            {
                new MenuItem
                {
                    Header = "Store",
                    Items =
                    {
                        Item("Shop", "Ctrl+1", Key.D1, ModifierKeys.Control, () => Go(Tab.shop)),
                        Item("Cart", "Ctrl+2", Key.D2, ModifierKeys.Control, () => Go(Tab.cart)),
                        // Not "Orders": the sidebar's button has that name, and a label should find one thing.
                        Item("Purchase History", "Ctrl+3", Key.D3, ModifierKeys.Control, () => Go(Tab.orders)),
                        new Separator(), backItem, new Separator(), bugsItem,
                    },
                },
            },
        };
        DockPanel.SetDock(menu, Dock.Top);
        DockPanel.SetDock(side, Dock.Left);
        Content = new DockPanel { Children = { menu, side, body } };

        SystemEvents.UserPreferenceChanged += ThemeChanged;
        Closed += (_, _) => SystemEvents.UserPreferenceChanged -= ThemeChanged;
        Render();
    }

    class Command(Action act) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? _) => true;
        public void Execute(object? _) => act();
    }

    // Where the app is.

    void Go(Tab t)
    {
        tab = t;
        Path.Clear();
        Render();
    }

    void Push(Route r)
    {
        if (Here == r) return;
        Path.Add(r);
        Render();
    }

    void Back()
    {
        if (Here is not { } was) return;
        Path.RemoveAt(Path.Count - 1);
        // Back from payment: the lost-delivery bug forgets the delivery chosen.
        if (was.Screen == "payment" && shop.Bug("lost-delivery")) checkout.Method = Method.standard;
        Render();
    }

    void Home()
    {
        foreach (var p in paths.Values) p.Clear();
        tab = Tab.shop;
        checkout.Clear();
        ClearFilters();
        Render();
    }

    static object? DarkMode() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);

    object? theme = DarkMode();

    /// <summary>The config-reset bug, as on the phones: a theme change starts over.</summary>
    void ThemeChanged(object? _, UserPreferenceChangedEventArgs e) => Dispatcher.BeginInvoke(() =>
    {
        var now = DarkMode();
        if (Equals(now, theme)) return;
        theme = now;
        if (shop.Bug("config-reset")) Home();
    });

    /// <summary>
    /// mobiumshop://bugs?on=a,b&amp;off=c (off=all turns every bug off), and
    /// mobiumshop://reset. A link naming something that is not a bug is refused
    /// whole, before anything changes.
    /// </summary>
    public void Follow(string link)
    {
        if (Refuse(link) is { } why) Ask(this, why, "OK", "linkErrorOk", null, "");
    }

    string? Refuse(string link)
    {
        if (!Uri.TryCreate(link, UriKind.Absolute, out var url) || url.Scheme != "mobiumshop")
            return $"Not a link this app knows: {link}";
        var q = HttpUtility.ParseQueryString(url.Query);
        HashSet<string> Ids(string name) =>
            [.. (q[name] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
        switch (url.Host)
        {
            case "bugs":
                var all = Store.AllBugs.Select(b => b.Id).ToHashSet();
                var (on, off) = (Ids("on"), Ids("off"));
                if (off.Remove("all")) off.UnionWith(all);
                var unknown = on.Union(off).Except(all).Order().ToList();
                if (unknown.Count > 0) return $"Not a bug: {string.Join(", ", unknown)}";
                if (on.Count + off.Count == 0) return "The link names no bug: add on= or off=";
                shop.SetBugs(on, off);
                Render();
                return null;
            case "reset":
                shop.Reset();
                Home();
                return null;
            default:
                return $"Not a link this app knows: {link}";
        }
    }

    // Drawing. A change redraws the screen it is on, keeping the place
    // scrolled to and the control that has the keyboard.

    (Tab, Route?)? drawn;

    void Render()
    {
        var here = (tab, Here);
        var same = drawn == here;
        var offset = same ? scroller?.VerticalOffset ?? 0 : 0;
        var focused = same && Keyboard.FocusedElement is DependencyObject f ? AutomationProperties.GetAutomationId(f) : "";
        if (!same)
        {
            errors.Clear();
            notice = null;
            variant = null;
            qty = 1;
            giftEmail = "";
            codeText = same ? codeText : "";
        }
        drawn = here;
        scroller = null;

        backItem.IsEnabled = Here is not null;
        bugsItem.IsEnabled = Here?.Screen != "bugs";
        side.Content = Sidebar();

        var title = Text(Here?.Screen switch
        {
            null => tab switch { Tab.shop => "Morpho Market", Tab.cart => "Cart", _ => "Orders" },
            "product" => Catalog.Get(Here.Id).Name,
            "confirmation" => "Thank you",
            "receipt" => Here.Id,
            var s => char.ToUpperInvariant(s[0]) + s[1..],
        }, "screenTitle", 20, true);
        var head = Row(12, Here is null ? null : Button("‹ Back", "backBtn", Back).Named("Back"), title);
        head.Margin = new Thickness(20, 12, 20, 8);
        DockPanel.SetDock(head, Dock.Top);

        var screen = (FrameworkElement)(Here?.Screen switch
        {
            null => tab switch { Tab.shop => CatalogScreen(), Tab.cart => CartScreen(), _ => OrdersScreen() },
            "product" => ProductScreen(Catalog.Get(Here.Id)),
            "bugs" => BugsScreen(),
            "delivery" => DeliveryScreen(),
            "address" => AddressScreen(),
            "payment" => PaymentScreen(),
            "review" => ReviewScreen(),
            "confirmation" => ConfirmationScreen(Here.Id),
            _ => ReceiptScreen(Here.Id),
        });
        // The catalog and a product use the width; a form reads better narrow.
        if (!(Here is null && tab == Tab.shop) && Here?.Screen != "product") screen.MaxWidth = 640;
        body.Content = new DockPanel { Children = { head, screen } };
        UpdateLayout();
        if (offset > 0) scroller?.ScrollToVerticalOffset(offset);
        if (focused != "") (Find(body, focused) as UIElement)?.Focus();
    }

    ScrollViewer? scroller;

    ScrollViewer Scrolls(UIElement content, string? id = null)
    {
        scroller = Scroll(new Border { Padding = new Thickness(20, 8, 20, 20), Child = content }, id);
        return scroller;
    }

    static DependencyObject? Find(DependencyObject from, string id)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(from); i++)
        {
            var k = VisualTreeHelper.GetChild(from, i);
            if (AutomationProperties.GetAutomationId(k) == id) return k;
            if (Find(k, id) is { } found) return found;
        }
        return null;
    }

    UIElement Sidebar()
    {
        var mark = Mark(44);
        mark.HorizontalAlignment = HorizontalAlignment.Left;
        mark.Margin = new Thickness(6, 4, 0, 14);
        var tabs = new List<UIElement> { mark };
        foreach (var t in Enum.GetValues<Tab>())
        {
            var (icon, name) = t switch { Tab.shop => ("\uE719", "Shop"), Tab.cart => ("\uE7BF", "Cart"), _ => ("\uE8FD", "Orders") };
            var glyph = Text(icon, size: 16);
            glyph.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
            FrameworkElement inside = Row(12, glyph, Text(name));
            if (t == Tab.cart && shop.Badge > 0) inside = Ends(inside, Text($"{shop.Badge}", size: 12, bold: true));
            var b = Pill("", $"tab_{t}", tab == t, () => Go(t));
            b.Content = inside;
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.BorderThickness = new Thickness(0);
            b.Margin = new Thickness(0);
            b.Padding = new Thickness(12, 8, 12, 8);
            // Every tab is named in its label, as on the phones.
            tabs.Add(b.Named(t == Tab.cart ? $"Cart, {shop.Badge} item{(shop.Badge == 1 ? "" : "s")}" : name));
        }
        return new Border { Width = 180, Padding = new Thickness(12), Background = Faint, Child = Column(4, [.. tabs]) };
    }

    /// <summary>Runs something a little later, on the window's own thread.</summary>
    static void After(TimeSpan wait, Action act)
    {
        var t = new DispatcherTimer { Interval = wait };
        t.Tick += (_, _) =>
        {
            t.Stop();
            act();
        };
        t.Start();
    }
}
