using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Dev.Mobium.Shop;

// The bug switch (SPEC.md, "The bug switch"), the store's state, and
// checkout's rules: the same as the other apps', written once more in C#.

record CartLine(string Id, string? Variant, int Qty, string? Email)
{
    public string Key => Variant is null ? Id : $"{Id}_{Variant}";

    public string Label
    {
        get
        {
            var p = Catalog.Get(Id);
            var v = p.Variants.FirstOrDefault(x => x.Id == Variant);
            return v is null ? p.Name : $"{p.Name} ({v.Label})";
        }
    }

    public Line Line => new(Id, Variant, Qty);
}

record Address
{
    public string Name { get; set; } = "";
    public string Street { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string Zip { get; set; } = "";
    public string Email { get; set; } = "";
}

record Order(string Number, List<CartLine> Lines, Method? Method, Address Address, string? Code,
    int Merch, int Discount, int Shipping, int Tax, int Gift, int Total);

/// <summary>What is persisted: everything a launch should find as the last one left it.</summary>
class Saved
{
    public List<CartLine> Cart { get; set; } = [];
    public string? Code { get; set; }
    public int CodeTimes { get; set; } = 1;
    public HashSet<string> Bugs { get; set; } = [];
    public HashSet<string> Spent { get; set; } = [];
    public int Badge { get; set; }
    public List<Order> Orders { get; set; } = [];
    public int OrderCounter { get; set; }
}

/// <summary>
/// The store's state. It persists across launches, so a test starts from
/// mobiumshop://reset rather than from whatever the last one left.
/// </summary>
class Store
{
    public static readonly (string Id, string What)[] AllBugs =
    [
        ("tax-before-discount", "Tax is charged on merchandise before the code."),
        ("free-shipping-before-discount", "The $75 free-shipping line is judged before the code."),
        ("free-shipping-over", "$75.00 exactly does not ship free."),
        ("round-down", "Percentages and tax are truncated, not rounded."),
        ("coupon-twice", "The same code can be applied twice."),
        ("expired-accepted", "EXPIRED20 gives 20% off."),
        ("express-free", "SHIPFREE frees express too."),
        ("xxl-no-surcharge", "The XXL tee costs the same as the others."),
        ("out-of-stock-addable", "Out-of-stock items can be added to the cart."),
        ("stale-badge", "The cart badge does not drop when items are removed."),
        ("qty-eleven", "The quantity stepper goes to 11."),
        ("declined-succeeds", "The declined card places an order."),
        ("double-order", "Place order can be tapped twice while placing."),
        ("sort-as-text", "Sorting by price compares prices as text."),
        ("slow-catalog", "The catalog appears after 8 seconds."),
        ("lost-delivery", "Going back from payment resets delivery to standard."),
        ("stale-code-message", "A code refused after another refused code keeps the first one's message."),
        ("config-reset", "Rotating or switching dark mode goes back to the catalog and forgets the checkout."),
    ];

    static readonly string File = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MorphoMarket", "shop.json");

    readonly Saved s;

    public Store()
    {
        try { s = JsonSerializer.Deserialize<Saved>(System.IO.File.ReadAllText(File)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { s = new(); }
    }

    public IReadOnlyList<CartLine> Cart => s.Cart;
    public string? Code => s.Code;
    public int CodeTimes => s.CodeTimes;
    public (string Text, bool Error)? CodeMessage { get; set; }
    public IReadOnlySet<string> Bugs => s.Bugs;
    public int Badge => s.Badge;
    public IReadOnlyList<Order> Orders => s.Orders;
    /// <summary>The slow-catalog bug delays the catalog's first showing after a launch or a reset.</summary>
    public bool CatalogShown { get; set; }

    public bool Bug(string id) => s.Bugs.Contains(id);
    public IReadOnlySet<string> PricingBugs => s.Bugs.Intersect(Pricing.Bugs).ToHashSet();
    public int MaxQty => Bug("qty-eleven") ? 11 : 10;
    public Line[] Lines => [.. s.Cart.Select(l => l.Line)];
    public bool HasPhysical => s.Cart.Any(l => !Catalog.Get(l.Id).Digital);

    public PricedOrder? Price(Method method = Method.standard, string state = "CA") =>
        Pricing.Price(Lines, Code, method, state, PricingBugs, CodeTimes).Order;

    public void Add(string id, string? variant, int qty, string? email)
    {
        var i = s.Cart.FindIndex(l => l.Id == id && l.Variant == variant);
        if (i >= 0) s.Cart[i] = s.Cart[i] with { Qty = Math.Min(s.Cart[i].Qty + qty, MaxQty), Email = email ?? s.Cart[i].Email };
        else s.Cart.Add(new CartLine(id, variant, Math.Min(qty, MaxQty), email));
        Changed();
    }

    public void SetQty(string key, int qty)
    {
        var i = s.Cart.FindIndex(l => l.Key == key);
        if (i < 0) return;
        if (qty <= 0) s.Cart.RemoveAt(i);
        else s.Cart[i] = s.Cart[i] with { Qty = Math.Min(qty, MaxQty) };
        Changed();
    }

    public void ApplyCode(string raw)
    {
        var c = Pricing.NormalizeCode(raw);
        if (c == "") CodeMessage = ("Enter a code.", true);
        else if (Code == c && Bug("coupon-twice") && CodeTimes < 2)
        {
            s.CodeTimes = 2;
            CodeMessage = (Applied(c), false);
        }
        else if (Code == c) CodeMessage = ($"{c} is already applied.", true);
        else if (Code is not null) CodeMessage = ($"Remove {Code} to use another code.", true);
        else if (s.Spent.Contains(c)) CodeMessage = ("That code has already been used.", true);
        else if (Pricing.Price(Lines, c, Method.standard, "CA", PricingBugs).Refused is { } why)
        {
            // stale-code-message: a refusal over a refusal leaves the first one up.
            if (!(Bug("stale-code-message") && CodeMessage is { Error: true })) CodeMessage = (why, true);
        }
        else
        {
            s.Code = c;
            s.CodeTimes = 1;
            CodeMessage = (Applied(c), false);
        }
        Save();
    }

    static string Applied(string c) => c switch
    {
        "WELCOME10" => "WELCOME10 applied: 10% off merchandise.",
        "MOBIUM5" => "MOBIUM5 applied: $5.00 off.",
        "SHIPFREE" => "SHIPFREE applied: free standard shipping.",
        "EXPIRED20" => "EXPIRED20 applied: 20% off merchandise.",
        _ => $"{c} applied.",
    };

    public void RemoveCode()
    {
        DropCode(null);
        Save();
    }

    void DropCode((string, bool)? message)
    {
        s.Code = null;
        s.CodeTimes = 1;
        CodeMessage = message;
    }

    /// <summary>The cart moved: a code that no longer qualifies comes off, saying why; the badge follows.</summary>
    void Changed()
    {
        if (Code is not null && Pricing.Price(Lines, Code, Method.standard, "CA", PricingBugs).Refused is { } why)
            DropCode((why, true));
        var n = s.Cart.Sum(l => l.Qty);
        if (!(Bug("stale-badge") && n < s.Badge)) s.Badge = n;
        Save();
    }

    /// <summary>
    /// Places an order for lines as they were when Place order was pressed,
    /// which is what lets the double-order bug place the same cart twice.
    /// </summary>
    public Order Place(List<CartLine> lines, string? code, int times, Method method, Address address)
    {
        var physical = lines.Any(l => !Catalog.Get(l.Id).Digital);
        var (o, refused) = Pricing.Price([.. lines.Select(l => l.Line)], code, method,
            address.State == "" ? "CA" : address.State, PricingBugs, times);
        if (o is null) throw new InvalidOperationException($"an order whose code was refused cannot be placed: {refused}");
        var order = new Order($"MS-{++s.OrderCounter:000000}", lines, physical ? method : null, address, code,
            o.Merch, o.Discount, o.Shipping, o.Tax, o.Gift, o.Total);
        s.Orders.Insert(0, order);
        if (code == "WELCOME10") s.Spent.Add(code);
        s.Cart.Clear();
        DropCode(null);
        Changed();
        return order;
    }

    public void SetBugs(IEnumerable<string> on, IEnumerable<string> off)
    {
        s.Bugs.ExceptWith(off);
        s.Bugs.UnionWith(on);
        Save();
    }

    /// <summary>Cart, code, orders and spent codes; the bugs stay as they are.</summary>
    public void Reset()
    {
        s.Cart.Clear();
        s.Spent.Clear();
        s.Orders.Clear();
        s.Badge = s.OrderCounter = 0;
        CatalogShown = false;
        DropCode(null);
        Save();
    }

    void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, JsonSerializer.Serialize(s));
    }
}

class Card
{
    public string Number = "", Expiry = "", Cvc = "", Name = "";
}

/// <summary>The checkout in progress: kept while the person moves back and forth, dropped once placed.</summary>
partial class Checkout
{
    public Method Method = Method.standard;
    public Address Address = new();
    public Card Card = new();
    public int Placing;
    public string? PaymentError;

    public void Clear()
    {
        Method = Method.standard;
        Address = new();
        Card = new();
        Placing = 0;
        PaymentError = null;
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+\z")]
    public static partial Regex EmailPattern();

    public static string Digits(string t) => string.Concat(t.Where(char.IsAsciiDigit));

    /// <summary>Each field that fails, with what to do about it; empty when the address will do.</summary>
    public static Dictionary<string, string> AddressErrors(Address a, Method? method)
    {
        var e = new Dictionary<string, string>();
        if (a.Name.Trim() == "") e["name"] = "Enter your name.";
        if (method is Method.standard or Method.express)
        {
            if (a.Street.Trim() == "") e["street"] = "Enter a street address.";
            if (a.City.Trim() == "") e["city"] = "Enter a city.";
            if (!Pricing.TaxStates.Contains(a.State)) e["state"] = "Choose a state.";
            if (a.Zip.Trim() is not { Length: 5 } z || Digits(z) != z) e["zip"] = "Enter a 5-digit ZIP code.";
        }
        if (!EmailPattern().IsMatch(a.Email.Trim())) e["email"] = "Enter a valid email address.";
        return e;
    }

    static bool Luhn(string digits)
    {
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            var d = digits[^(i + 1)] - '0';
            if (i % 2 == 1 && (d *= 2) > 9) d -= 9;
            sum += d;
        }
        return digits != "" && sum % 10 == 0;
    }

    public static Dictionary<string, string> CardErrors(Card c, DateTime now)
    {
        var e = new Dictionary<string, string>();
        var n = Digits(c.Number);
        if (n.Length != 16 || !Luhn(n)) e["cardNumber"] = "Enter a valid card number.";
        var x = Digits(c.Expiry);
        var ok = c.Expiry.Trim() is { Length: 5 } t && t[2] == '/' && x.Length == 4
            && int.Parse(x[..2]) is >= 1 and <= 12 and var month
            && (2000 + int.Parse(x[2..])) * 12 + month >= now.Year * 12 + now.Month;
        if (!ok) e["cardExpiry"] = "Enter an expiry date that hasn't passed.";
        if (c.Cvc.Length != 3 || Digits(c.Cvc) != c.Cvc) e["cardCvc"] = "Enter the 3-digit security code.";
        if (c.Name.Trim() == "") e["cardName"] = "Enter the name on the card.";
        return e;
    }

    /// <summary>What a test card does: null approves, else the message it declines with.</summary>
    public static string? CardOutcome(string number, Store shop) => Digits(number) switch
    {
        "4000000000000002" => shop.Bug("declined-succeeds") ? null : "Your card was declined.",
        "4000000000009995" => "Insufficient funds.",
        _ => null,
    };

    /// <summary>How long placing takes: the slow test card takes six seconds.</summary>
    public static TimeSpan PlacingTime(string number) =>
        TimeSpan.FromSeconds(Digits(number) == "4000000000000119" ? 6 : 1.5);

    public static string GroupCard(string t) =>
        string.Join(" ", Digits(t).Take(16).Chunk(4).Select(c => new string(c)));

    public static string SlashExpiry(string t)
    {
        var d = string.Concat(Digits(t).Take(4));
        return d.Length <= 2 ? d : $"{d[..2]}/{d[2..]}";
    }
}
