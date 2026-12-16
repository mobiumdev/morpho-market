using System.Globalization;

namespace Dev.Mobium.Shop;

// The pricing rules, line for line with spec/pricing.py and the other apps:
// integer cents and grams, nothing a float. `MorphoMarket.exe --check
// spec/pricing-cases.json` runs the spec's cases against it.

record Line(string Id, string? Variant, int Qty);

enum Method { standard, express, pickup }

record PricedOrder(int Merch, int Discount, int Shipping, int Tax, int Gift, int Total, int Grams);

static class Pricing
{
    public static readonly string[] TaxStates = ["CA", "NY", "OR", "TX", "WA"];
    const string PickupState = "CA";
    const int FreeShippingAt = 7500;

    /// <summary>Demo rates in thousandths of a percent, and whether shipping is taxed.</summary>
    static readonly Dictionary<string, (int Rate, bool ShippingTaxed)> Tax = new()
    {
        ["CA"] = (7250, false), ["NY"] = (8875, true), ["OR"] = (0, false), ["TX"] = (6250, true), ["WA"] = (6500, true),
    };

    /// <summary>The bugs that live in the arithmetic; the others live in screens.</summary>
    public static readonly HashSet<string> Bugs =
    [
        "tax-before-discount", "free-shipping-before-discount", "free-shipping-over",
        "round-down", "expired-accepted", "express-free", "xxl-no-surcharge",
    ];

    public static string NormalizeCode(string raw) => raw.Trim().ToUpperInvariant();

    public static int UnitPrice(Line line, IReadOnlySet<string> bugs)
    {
        if (line.Id == "giftcard") return Catalog.GiftAmounts[line.Variant!];
        var cents = Catalog.Get(line.Id).Cents;
        return bugs.Contains("xxl-no-surcharge") ? cents : cents + Catalog.Surcharge(line.Id, line.Variant);
    }

    static int HalfUp(long n, long d) => (int)((n * 2 + d) / (d * 2));

    static int ShippingCost(Method method, int grams)
    {
        if (method == Method.pickup) return 0;
        var (b, per) = method == Method.standard ? (599, 150) : (1499, 250);
        return b + per * ((Math.Max(0, grams - 1000) + 499) / 500);
    }

    /// <summary>
    /// Prices an order, or refuses its code, saying why. times is how often the
    /// code was applied: 1, unless the coupon-twice bug let it be applied again.
    /// </summary>
    public static (PricedOrder? Order, string? Refused) Price(IReadOnlyList<Line> cart, string? code, Method method,
        string state, IReadOnlySet<string> bugs, int times = 1)
    {
        Func<long, long, int> round = bugs.Contains("round-down") ? (n, d) => (int)(n / d) : HalfUp;
        int Sum(bool digital) => cart.Where(l => Catalog.Get(l.Id).Digital == digital).Sum(l => UnitPrice(l, bugs) * l.Qty);
        int merch = Sum(false), gift = Sum(true), grams = cart.Sum(l => Catalog.Get(l.Id).Grams * l.Qty);
        var physical = merch > 0;

        var discount = 0;
        var freeStandard = false;
        if (code is not null)
        {
            var c = NormalizeCode(code);
            if (c is not ("WELCOME10" or "MOBIUM5" or "SHIPFREE" or "EXPIRED20")) return (null, "That code isn't valid.");
            if (c == "EXPIRED20" && !bugs.Contains("expired-accepted")) return (null, "That code has expired.");
            if (!physical) return (null, "Codes don't apply to gift cards.");
            if (c == "MOBIUM5" && merch < 3000) return (null, $"Add {Money(3000 - merch)} more to use this code.");
            switch (c)
            {
                case "WELCOME10": discount = round(merch * 10L, 100); break;
                case "EXPIRED20": discount = round(merch * 20L, 100); break;
                case "MOBIUM5": discount = Math.Min(500, merch); break;
                case "SHIPFREE": freeStandard = true; break;
            }
            discount = Math.Min(discount * times, merch);
        }

        var goods = merch - discount;
        var shipping = 0;
        if (physical)
        {
            shipping = ShippingCost(method, grams);
            var judged = bugs.Contains("free-shipping-before-discount") ? merch : goods;
            var over = bugs.Contains("free-shipping-over") ? judged > FreeShippingAt : judged >= FreeShippingAt;
            if (method == Method.standard && (over || freeStandard)) shipping = 0;
            if (method == Method.express && freeStandard && bugs.Contains("express-free")) shipping = 0;
        }
        var (rate, shippingTaxed) = Tax[physical && method == Method.pickup ? PickupState : state];
        var taxed = (bugs.Contains("tax-before-discount") ? merch : goods) + (shippingTaxed ? shipping : 0);
        var tax = round((long)taxed * rate, 100000);
        return (new PricedOrder(merch, discount, shipping, tax, gift, goods + shipping + tax + gift, grams), null);
    }

    /// <summary>"$1,234.56"; a negative amount is "-$6.40".</summary>
    public static string Money(int cents)
    {
        var c = Math.Abs(cents);
        return string.Create(CultureInfo.InvariantCulture, $"{(cents < 0 ? "-" : "")}${c / 100:N0}.{c % 100:00}");
    }
}
