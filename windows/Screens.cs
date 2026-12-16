using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using static Dev.Mobium.Shop.Pricing;
using static Dev.Mobium.Shop.Ui;

namespace Dev.Mobium.Shop;

// The screens, with the other apps' ids.

partial class MainWindow
{
    // The catalog.

    static readonly (string Id, string Label)[] Sorts =
        [("featured", "Featured"), ("price_asc", "Price: low to high"), ("price_desc", "Price: high to low"), ("name", "Name")];

    string query = "", sort = "featured";
    string? category;
    bool priceOpen, waiting;
    int low, high = 60;

    void ClearFilters()
    {
        (query, sort, category, priceOpen, low, high) = ("", "featured", null, false, 0, 60);
    }

    static int ListPrice(Product p) => p.Digital ? Catalog.GiftAmounts.Values.Min() : p.Cents;
    static string PriceText(Product p) => p.Digital ? $"{Money(2500)} or {Money(5000)}" : Money(p.Cents);

    List<Product> Shown()
    {
        var list = Catalog.All.Where(p => (category is null || p.Category == category)
            && p.Name.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
            && ListPrice(p) >= low * 100 && ListPrice(p) <= high * 100);
        // sort-as-text compares prices as they are written.
        IEnumerable<Product> ByPrice() => shop.Bug("sort-as-text")
            ? list.OrderBy(p => Money(ListPrice(p)), StringComparer.Ordinal) : list.OrderBy(ListPrice);
        return [.. sort switch
        {
            "name" => list.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase),
            "price_asc" => ByPrice(),
            "price_desc" => ByPrice().Reverse(),
            _ => list,
        }];
    }

    UIElement CatalogScreen()
    {
        // Typing and dragging redraw the results alone, so the field and the
        // thumbs stay as they are.
        var results = new ContentControl { Focusable = false };
        var count = Text("", "resultCount");
        void Results()
        {
            var shown = Shown();
            count.Text = $"{shown.Count} item{(shown.Count == 1 ? "" : "s")}";
            if (shown.Count == 0)
            {
                results.Content = new Border { Padding = new Thickness(20), Child = Text($"No products match \"{query.Trim()}\".", "noResults") };
                return;
            }
            var grid = new UniformGrid { Columns = 4, VerticalAlignment = VerticalAlignment.Top };
            foreach (var p in shown) grid.Children.Add(CardOf(p));
            results.Content = Scroll(new Border { Padding = new Thickness(14, 6, 14, 14), Child = grid }, "catalogList");
        }

        var search = new TextBox { Text = query, Padding = new Thickness(10, 6, 10, 6) }.Id("searchField").Named("Search");
        search.TextChanged += (_, _) => { query = search.Text; Results(); };

        var chips = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        chips.Children.Add(Pill("All", "category_all", category is null, () => { category = null; Render(); }));
        foreach (var (id, label) in Catalog.Categories)
            chips.Children.Add(Pill(label, $"category_{id}", category == id, () => { category = id; Render(); }));
        chips.Children.Add(Pill("Price", "priceFilter", priceOpen, () => { priceOpen = !priceOpen; Render(); }));

        FrameworkElement? range = null;
        if (priceOpen)
        {
            var label = Text("", "priceRangeLabel");
            Slider Thumb(string name, int at) => new Slider
                { Minimum = 0, Maximum = 60, Value = at, IsSnapToTickEnabled = true, TickFrequency = 1, Width = 260 }.Named(name);
            Slider from = Thumb("Range start", low), to = Thumb("Range end", high);
            void Moved()
            {
                low = (int)from.Value;
                high = (int)to.Value;
                label.Text = $"Price: ${low} – ${high}";
                Results();
            }
            from.ValueChanged += (_, _) => { if (from.Value > to.Value) from.Value = to.Value; Moved(); };
            to.ValueChanged += (_, _) => { if (to.Value < from.Value) to.Value = from.Value; Moved(); };
            label.Text = $"Price: ${low} – ${high}";
            range = new Part { Child = Row(16, label, from, to), Margin = new Thickness(0, 10, 0, 0) }.Id("priceRange");
        }

        var line = Ends(count, Choice("sortMenu", $"Sort: {Sorts.First(s => s.Id == sort).Label}",
            Sorts.Select(s => ($"sort_{s.Id}", s.Label)), id => { sort = id["sort_".Length..]; Render(); }));
        line.Margin = new Thickness(0, 8, 0, 0);
        var top = new Border { Padding = new Thickness(20, 0, 20, 4), Child = Column(0, search, chips, range, line) };
        DockPanel.SetDock(top, Dock.Top);

        if (shop.Bug("slow-catalog") && !shop.CatalogShown)
        {
            results.Content = new ProgressBar { IsIndeterminate = true, Width = 200 }.Id("catalogLoading");
            if (!waiting)
            {
                waiting = true;
                After(TimeSpan.FromSeconds(8), () => { waiting = false; shop.CatalogShown = true; Render(); });
            }
        }
        else
        {
            shop.CatalogShown = true;
            Results();
        }
        return new DockPanel { Children = { top, results } };
    }

    Button CardOf(Product p)
    {
        var name = Text(p.Name, size: 13);
        name.Height = 36;
        name.VerticalAlignment = VerticalAlignment.Top;
        var b = new Button
        {
            Padding = new Thickness(10), Margin = new Thickness(6), Background = Faint, BorderThickness = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top,
            Content = Column(4, Photo(p.Id, 0, 110), name, Text(PriceText(p), $"price_{p.Id}", 13, true),
                p.OutOfStock ? Text("Out of stock", $"stock_{p.Id}", 12, color: Red) : null),
        };
        b.Click += (_, _) => Push(new("product", p.Id));
        return b.Id($"product_{p.Id}").Named(p.Name);
    }

    // A product.

    string? variant, notice;
    int qty = 1, notices;
    string giftEmail = "";
    readonly Dictionary<string, string> errors = [];

    UIElement ProductScreen(Product p)
    {
        var outOfStock = p.OutOfStock || p.OutOfStockVariants.Contains(variant);
        var canAdd = (p.Variants.Length == 0 || variant is not null) && (!outOfStock || shop.Bug("out-of-stock-addable"));
        var price = p.Digital ? (variant is null ? PriceText(p) : Money(Catalog.GiftAmounts[variant]))
            : Money(UnitPrice(new Line(p.Id, variant, 1), shop.PricingBugs));

        var parts = new List<UIElement?>
        {
            Text(p.Name, "productTitle", 22), Text(price, "productPrice", 18, true), Text(p.Blurb),
            p.OutOfStock ? Text("Out of stock", "productStock", color: Red) : null,
        };
        if (p.Variants.Length > 0)
        {
            var row = new WrapPanel();
            foreach (var v in p.Variants)
                row.Children.Add(Pill(v.Label, $"{p.OptionPrefix}_{v.Id}", variant == v.Id, () => { variant = v.Id; Render(); }));
            parts.Add(Text(p.OptionName!, bold: true));
            parts.Add(row);
            if (p.OutOfStockVariants.Contains(variant))
                parts.Add(Text($"Out of stock in {p.Variants.First(v => v.Id == variant).Label}", "variantStock", color: Red));
        }
        if (p.Digital)
        {
            parts.Add(Text("Recipient email", size: 12));
            var email = new TextBox { Text = giftEmail, Padding = new Thickness(10, 6, 10, 6) }.Id("giftEmail").Named("Recipient email");
            email.TextChanged += (_, _) => giftEmail = email.Text;
            parts.Add(email);
            if (errors.TryGetValue("gift", out var e)) parts.Add(Text(e, "giftEmailError", color: Red));
        }
        parts.Add(Row(12, Text("Quantity"), Button("−", "qtyMinus", () => { qty--; Render(); }, enabled: qty > 1),
            Text($"{qty}", "qtyValue", bold: true), Button("+", "qtyPlus", () => { qty++; Render(); }, enabled: qty < shop.MaxQty)));
        parts.Add(Button("Add to cart", "addToCart", () =>
        {
            errors.Remove("gift");
            if (p.Digital && !Checkout.EmailPattern().IsMatch(giftEmail.Trim())) errors["gift"] = "Enter a valid email address.";
            else
            {
                shop.Add(p.Id, variant, qty, p.Digital ? giftEmail.Trim() : null);
                notice = "Added to cart";
                var mine = ++notices;
                After(TimeSpan.FromSeconds(4), () => { if (mine == notices && notice is not null) { notice = null; Render(); } });
            }
            Render();
        }, main: true, enabled: canAdd));

        var details = Column(12, [.. parts]);
        details.Margin = new Thickness(36, 0, 0, 0);
        var photo = Photo(p.Id, 320, 320);
        photo.VerticalAlignment = VerticalAlignment.Top;
        DockPanel.SetDock(photo, Dock.Left);
        var page = new Grid { Children = { Scrolls(new DockPanel { Children = { photo, details } }) } };
        if (notice is not null)
            page.Children.Add(new Border
            {
                VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(20), Padding = new Thickness(16, 10, 16, 10),
                CornerRadius = new CornerRadius(8), Background = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)),
                Child = Ends(Text(notice, "addedNotice", color: Brushes.White),
                    Button("View cart", "viewCart", () => { notice = null; Go(Tab.cart); }, main: true)),
            });
        return page;
    }

    // The cart.

    string codeText = "";

    UIElement CartScreen()
    {
        var rows = new List<UIElement?>();
        if (shop.Cart.Count == 0)
        {
            var empty = Column(10, Text("Your cart is empty", "emptyCart", 16, true), Button("Keep shopping", "keepShopping", () => Go(Tab.shop)));
            empty.HorizontalAlignment = HorizontalAlignment.Center;
            rows.Add(empty);
        }
        foreach (var l in shop.Cart.ToList())
        {
            var unit = UnitPrice(l.Line, shop.PricingBugs);
            var about = Row(12, Photo(l.Id, 52, 52), Column(2, Text(l.Label), Text($"{Money(unit)} each", size: 12),
                Text(Money(unit * l.Qty), $"lineTotal_{l.Key}", bold: true)));
            var steps = Row(10,
                Button("−", $"lineMinus_{l.Key}", () =>
                {
                    if (l.Qty > 1) shop.SetQty(l.Key, l.Qty - 1);
                    else if (Ask(this, $"Remove {l.Label}?", "Remove", "removeConfirm", "Cancel", "removeCancel")) shop.SetQty(l.Key, 0);
                    Render();
                }),
                Text($"{l.Qty}", $"lineQty_{l.Key}"),
                Button("+", $"linePlus_{l.Key}", () => { shop.SetQty(l.Key, l.Qty + 1); Render(); }, enabled: l.Qty < shop.MaxQty));
            rows.Add(new Part { Child = Ends(about, steps), Padding = new Thickness(10), CornerRadius = new CornerRadius(8), Background = Faint }
                .Id($"line_{l.Key}"));
        }
        if (shop.Cart.Count > 0)
        {
            var field = new TextBox { Text = codeText, Padding = new Thickness(10, 6, 10, 6) }.Id("codeField").Named("Discount code");
            field.TextChanged += (_, _) => codeText = field.Text;
            void Apply()
            {
                shop.ApplyCode(codeText);
                Render();
            }
            field.KeyDown += (_, e) => { if (e.Key == Key.Enter) Apply(); };
            var apply = Button("Apply", "applyCode", Apply);
            apply.Margin = new Thickness(8, 0, 0, 0);
            rows.Add(Text("Discount code", size: 12));
            rows.Add(Ends(field, apply));
            if (shop.CodeMessage is { } m) rows.Add(Text(m.Text, "codeMessage", color: m.Error ? Red : MorphoBrush));
            if (shop.Code is { } c)
            {
                var remove = Button($"Remove code {c}", "removeCode", () => { shop.RemoveCode(); codeText = ""; Render(); });
                remove.HorizontalAlignment = HorizontalAlignment.Left;
                rows.Add(remove);
            }
        }
        if (shop.Price() is { } o)
        {
            rows.Add(new Separator());
            rows.AddRange(
            [
                Sum("Merchandise", Money(o.Merch), "sumMerch"),
                o.Discount > 0 ? Sum($"Discount ({shop.Code})", Money(-o.Discount), "sumDiscount") : null,
                o.Gift > 0 ? Sum("Gift cards", Money(o.Gift), "sumGift") : null,
                o.Merch > 0 ? Sum("Shipping", "Calculated at checkout", "sumShipping") : null,
                o.Merch > 0 ? Sum("Tax", "Calculated at checkout", "sumTax") : null,
                Sum("Estimated total", Money(o.Merch - o.Discount + o.Gift), "sumTotal", true),
                Button("Checkout", "checkoutBtn", () => Push(new(shop.HasPhysical ? "delivery" : "address")), main: true,
                    enabled: shop.Cart.Count > 0),
            ]);
        }
        return Scrolls(Column(8, [.. rows]), "cartList");
    }

    static FrameworkElement Sum(string label, string value, string id, bool bold = false) =>
        Ends(Text(label, bold: bold), Text(value, id, bold: bold));

    static StackPanel Summary(PricedOrder o, string? code, bool taxKnown, string totalLabel) => Column(4,
        new Separator(),
        Sum("Merchandise", Money(o.Merch), "sumMerch"),
        o.Discount > 0 ? Sum($"Discount ({code})", Money(-o.Discount), "sumDiscount") : null,
        o.Gift > 0 ? Sum("Gift cards", Money(o.Gift), "sumGift") : null,
        o.Merch > 0 ? Sum("Shipping", o.Shipping == 0 ? "Free" : Money(o.Shipping), "sumShipping") : null,
        Sum("Tax", taxKnown ? Money(o.Tax) : "Calculated with your address", "sumTax"),
        Sum(totalLabel, Money(taxKnown ? o.Total : o.Total - o.Tax), "sumTotal", true));

    // Checkout.

    static string MethodLabel(Method? m) => m switch
    {
        Method.standard => "Standard, 3–5 days",
        Method.express => "Express, 1–2 days",
        Method.pickup => "Pickup: San Francisco store",
        _ => "Delivered by email",
    };

    UIElement DeliveryScreen()
    {
        var rows = new List<UIElement?> { Text("How should it reach you?", size: 16, bold: true) };
        foreach (var m in Enum.GetValues<Method>())
        {
            var cost = shop.Price(m)?.Shipping ?? 0;
            var r = new RadioButton
            {
                GroupName = "ship", IsChecked = checkout.Method == m, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(8, 8, 8, 8),
                Content = Row(16, Text(MethodLabel(m)), Text(cost == 0 ? "Free" : Money(cost), $"shipPrice_{m}", bold: true)),
            };
            r.Click += (_, _) => { checkout.Method = m; Render(); };
            rows.Add(r.Id($"ship_{m}").Named(MethodLabel(m)));
        }
        if (shop.Price(checkout.Method) is { } o) rows.Add(Summary(o, shop.Code, false, "Before tax"));
        rows.Add(Button("Continue", "continueDelivery", () => Push(new("address")), main: true));
        return Scrolls(Column(8, [.. rows]));
    }

    /// <summary>A labeled field, its error under it. shape rewrites what is typed, as a card number in fours.</summary>
    FrameworkElement Field(string id, string label, string value, Action<string> set, Func<string, string>? shape = null, bool secret = false)
    {
        Control box;
        if (secret)
        {
            var p = new PasswordBox { Password = value };
            p.PasswordChanged += (_, _) => set(p.Password);
            box = p;
        }
        else
        {
            var t = new TextBox { Text = value };
            t.TextChanged += (_, _) =>
            {
                if (shape?.Invoke(t.Text) is { } s && s != t.Text)
                {
                    t.Text = s;
                    t.CaretIndex = s.Length;
                    return;
                }
                set(t.Text);
            };
            box = t;
        }
        box.Padding = new Thickness(10, 6, 10, 6);
        return Column(3, Text(label, size: 12), box.Id($"field_{id}").Named(label),
            errors.TryGetValue(id, out var e) ? Text(e, $"error_{id}", 12, color: Red) : null);
    }

    /// <summary>Goes on when nothing is wrong, and says what is when something is.</summary>
    void Next(Dictionary<string, string> wrong, string screen)
    {
        errors.Clear();
        foreach (var (k, v) in wrong) errors[k] = v;
        if (wrong.Count == 0) Push(new(screen));
        else Render();
    }

    UIElement AddressScreen()
    {
        Method? method = shop.HasPhysical ? checkout.Method : null;
        var a = checkout.Address;
        var full = method is Method.standard or Method.express;
        var rows = new List<UIElement?>
        {
            Text(full ? "Where should we send it?" : "Who is it for?", size: 16, bold: true),
            Field("name", "Full name", a.Name, v => a.Name = v),
        };
        if (full)
        {
            rows.Add(Field("street", "Street address", a.Street, v => a.Street = v));
            rows.Add(Field("city", "City", a.City, v => a.City = v));
            var pick = Choice("statePicker", a.State == "" ? "Choose a state" : $"State: {a.State}",
                TaxStates.Select(s => ($"state_{s}", s)), id => { a.State = id["state_".Length..]; Render(); });
            pick.HorizontalAlignment = HorizontalAlignment.Left;
            rows.Add(pick);
            if (errors.TryGetValue("state", out var e)) rows.Add(Text(e, "error_state", 12, color: Red));
            rows.Add(Text("We ship to CA, NY, OR, TX and WA.", size: 12));
            rows.Add(Field("zip", "ZIP code", a.Zip, v => a.Zip = v, t => string.Concat(Checkout.Digits(t).Take(5))));
        }
        rows.Add(Field("email", "Email for the receipt", a.Email, v => a.Email = v));
        rows.Add(Button("Continue", "continueBtn", () => Next(Checkout.AddressErrors(a, method), "payment"), main: true));
        return Scrolls(Column(8, [.. rows]), "addressForm");
    }

    UIElement PaymentScreen()
    {
        var c = checkout.Card;
        return Scrolls(Column(8,
            Text("Test cards only: nothing is charged.", size: 12),
            Field("cardNumber", "Card number", c.Number, v => c.Number = v, Checkout.GroupCard),
            Field("cardExpiry", "Expiry (MM/YY)", c.Expiry, v => c.Expiry = v, Checkout.SlashExpiry),
            Field("cardCvc", "Security code", c.Cvc, v => c.Cvc = v, secret: true),
            Field("cardName", "Name on card", c.Name, v => c.Name = v),
            Button("Review order", "continuePayment", () => Next(Checkout.CardErrors(c, DateTime.Now), "review"), main: true)));
    }

    UIElement ReviewScreen()
    {
        Method? method = shop.HasPhysical ? checkout.Method : null;
        var a = checkout.Address;
        var rows = new List<UIElement?>();
        foreach (var l in shop.Cart)
            rows.Add(new Part { Child = Ends(Text($"{l.Label} × {l.Qty}"), Text(Money(UnitPrice(l.Line, shop.PricingBugs) * l.Qty))) }
                .Id($"reviewLine_{l.Key}"));
        var digits = Checkout.Digits(checkout.Card.Number);
        rows.Add(Text(MethodLabel(method), "reviewDelivery", bold: true));
        rows.Add(Text(method is Method.standard or Method.express ? $"{a.Name}, {a.Street}, {a.City}, {a.State} {a.Zip}" : a.Name, "reviewAddress"));
        rows.Add(Text($"Receipt to {a.Email}", size: 12));
        rows.Add(Text($"Card ending {digits[Math.Max(0, digits.Length - 4)..]}", "reviewCard"));
        if (shop.Price(checkout.Method, a.State == "" ? "CA" : a.State) is { } o) rows.Add(Summary(o, shop.Code, true, "Total"));
        rows.Add(Text("Tax rates here are demo rates.", "taxNote", 12));
        if (checkout.PaymentError is { } e) rows.Add(Text(e, "paymentError", color: Red));
        rows.Add(Button("Place order", "placeOrder", PlaceOrder, main: true, enabled: checkout.Placing == 0 || shop.Bug("double-order")));
        if (checkout.Placing > 0)
            rows.Add(Row(10, new ProgressBar { IsIndeterminate = true, Width = 120 }.Id("placingOrder"), Text("Placing your order…")));
        return Scrolls(Column(8, [.. rows]));
    }

    void PlaceOrder()
    {
        // What is placed is the cart as it is at the click.
        var (lines, code, times, method) = (shop.Cart.ToList(), shop.Code, shop.CodeTimes, checkout.Method);
        var (address, card) = (checkout.Address with { }, checkout.Card.Number);
        checkout.PaymentError = null;
        checkout.Placing++;
        Render();
        After(Checkout.PlacingTime(card), () =>
        {
            checkout.Placing = Math.Max(0, checkout.Placing - 1);
            if (Checkout.CardOutcome(card, shop) is { } declined) checkout.PaymentError = declined;
            else
            {
                var order = shop.Place(lines, code, times, method, address);
                checkout.Clear();
                paths[Tab.cart].Clear();
                tab = Tab.shop;
                Path.Clear();
                Path.Add(new("confirmation", order.Number));
            }
            Render();
        });
    }

    // Orders.

    UIElement ConfirmationScreen(string number)
    {
        if (shop.Orders.FirstOrDefault(x => x.Number == number) is not { } o) return new Grid();
        var page = Column(12, Mark(120), Text($"Order {o.Number} placed", "orderNumber", 22), Text(Money(o.Total), "confirmTotal", 18, true),
            Text($"A receipt is on its way to {o.Address.Email}."), Button("Keep shopping", "keepShopping", () => Go(Tab.shop), main: true));
        foreach (FrameworkElement k in page.Children) k.HorizontalAlignment = HorizontalAlignment.Center;
        return Scrolls(page);
    }

    UIElement OrdersScreen()
    {
        if (shop.Orders.Count == 0)
            return new Border { Padding = new Thickness(20), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
                Child = Text("No orders yet", "noOrders", 16, true) };
        var rows = new List<UIElement?> { Text($"{shop.Orders.Count} order{(shop.Orders.Count == 1 ? "" : "s")}", "orderCount") };
        foreach (var o in shop.Orders)
        {
            var b = new Button
            {
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(12),
                Content = Ends(Column(2, Text(o.Number, bold: true), Text($"{o.Lines.Sum(l => l.Qty)} items · {MethodLabel(o.Method)}", size: 12)),
                    Text(Money(o.Total), bold: true)),
            };
            b.Click += (_, _) => Push(new("receipt", o.Number));
            rows.Add(b.Id($"order_{o.Number}").Named(o.Number));
        }
        return Scrolls(Column(8, [.. rows]), "orderList");
    }

    UIElement ReceiptScreen(string number)
    {
        if (shop.Orders.FirstOrDefault(x => x.Number == number) is not { } o) return new Grid();
        var rows = new List<UIElement?> { Text(o.Number, "receiptNumber", 22) };
        rows.AddRange(o.Lines.Select(l => Text($"{l.Label} × {l.Qty}")));
        rows.Add(Text(MethodLabel(o.Method), "receiptDelivery"));
        rows.Add(Summary(new PricedOrder(o.Merch, o.Discount, o.Shipping, o.Tax, o.Gift, o.Total, 0), o.Code, true, "Total"));
        return Scrolls(Column(8, [.. rows]));
    }

    // The bug switch.

    UIElement BugsScreen()
    {
        var rows = new List<UIElement?>
        {
            Text("Deliberate bugs, for testing. Each stays on until turned off."),
            Text($"Process {Environment.ProcessId}", "processId", 12),
        };
        foreach (var (id, what) in Store.AllBugs)
        {
            var c = new CheckBox { IsChecked = shop.Bug(id), Content = Column(0, Text(id, bold: true), Text(what, size: 12)) };
            c.Click += (_, _) => { if (c.IsChecked == true) shop.SetBugs([id], []); else shop.SetBugs([], [id]); };
            rows.Add(c.Id($"bug_{id}").Named(id));
        }
        rows.Add(Button("Reset the store (bugs stay)", "resetAll", () => { shop.Reset(); Render(); }));
        return Scrolls(Column(8, [.. rows]), "bugList");
    }
}
