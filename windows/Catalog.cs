namespace Dev.Mobium.Shop;

// The catalog. spec/pricing.py holds the same table.

record Variant(string Id, string Label);

record Product(string Id, string Name, int Cents, int Grams, string Category, string Blurb)
{
    public bool Digital { get; init; }
    public string? OptionName { get; init; }
    public Variant[] Variants { get; init; } = [];
    public bool OutOfStock { get; init; }
    public string[] OutOfStockVariants { get; init; } = [];

    /// <summary>What an option's id starts with: size_M.</summary>
    public string OptionPrefix => OptionName?.ToLowerInvariant() ?? "option";
}

static class Catalog
{
    public static readonly (string Id, string Label)[] Categories =
        [("apparel", "Apparel"), ("drinkware", "Drinkware"), ("accessories", "Accessories"), ("giftcards", "Gift Cards")];

    public static readonly Dictionary<string, int> GiftAmounts = new() { ["25"] = 2500, ["50"] = 5000 };

    public static int Surcharge(string id, string? variant) => id == "tee" && variant == "XXL" ? 200 : 0;

    static Variant[] Sizes(params string[] s) => [.. s.Select(x => new Variant(x, x))];

    public static readonly Product[] All =
    [
        new("tee", "Logo Tee", 2400, 200, "apparel", "The morpho on soft cotton. XXL is $2.00 more.")
            { OptionName = "Size", Variants = Sizes("XS", "S", "M", "L", "XL", "XXL") },
        new("hoodie", "Map Before You Tap Hoodie", 5800, 700, "apparel", "Heavyweight fleece for long test runs.")
            { OptionName = "Size", Variants = Sizes("S", "M", "L", "XL"), OutOfStockVariants = ["XL"] },
        new("hat", "Morpho Dad Hat", 2600, 150, "apparel", "An embroidered butterfly, an adjustable strap."),
        new("beanie", "Headless Beanie", 2200, 120, "apparel", "Runs without a window.") { OutOfStock = true },
        new("socks", "Zero Runtime Dependencies Socks", 1399, 80, "apparel", "Nothing to install on your feet."),
        new("mug", "Wait For It Mug", 1600, 400, "drinkware", "Auto-wait, in ceramic."),
        new("tumbler", "No sleep() Tumbler", 3200, 450, "drinkware", "Keeps coffee hot through a full sweep."),
        new("case", "Real Device Verified Phone Case", 2900, 60, "accessories", "Measured on hardware, never merely compiled.")
            { OptionName = "Model", Variants = [new("iphone15", "iPhone 15"), new("iphone17pro", "iPhone 17 Pro"),
                new("pixel7", "Pixel 7"), new("pixel8pro", "Pixel 8 Pro")] },
        new("tote", "Leave Nothing On The Device Tote", 1900, 250, "accessories", "Carry everything off; leave nothing behind."),
        new("pins", "@e1 Enamel Pin Set", 1200, 50, "accessories", "Three refs, each resolving to exactly one pin."),
        new("magnet", "Works On My Emulator Magnet", 599, 20, "accessories", "For the fridge, not the phone."),
        new("stickers", "CHALLENGES Sticker Pack", 749, 10, "accessories", "Eight defects, die-cut."),
        new("giftcard", "Gift Card", 0, 0, "giftcards", "Sent by email. No shipping, no tax, and codes don't apply.")
            { Digital = true, OptionName = "Amount", Variants = [new("25", "$25"), new("50", "$50")] },
    ];

    public static Product Get(string id) => All.First(p => p.Id == id);
}
