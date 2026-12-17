using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using Microsoft.Win32;

namespace Dev.Mobium.Shop;

/// <summary>The program: one window however often it is started, and the links that open it.</summary>
static class Program
{
    static readonly string PipeName = $"MorphoMarket-{Process.GetCurrentProcess().SessionId}";

    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["--check", var cases]) return Check(cases);

        using var only = new Mutex(true, $"Local\\{PipeName}", out var first);
        var link = args.FirstOrDefault(a => a.StartsWith("mobiumshop:", StringComparison.OrdinalIgnoreCase));
        if (!first)
        {
            // The link goes to the window that is open, which may come to the front.
            AllowSetForegroundWindow(-1);
            using var to = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            to.Connect(5000);
            using var w = new StreamWriter(to);
            w.WriteLine(link ?? "");
            return 0;
        }
        RegisterLinks();

        var app = new Application();
#pragma warning disable WPF0001 // the system's light or dark theme
        app.ThemeMode = ThemeMode.System;
#pragma warning restore WPF0001
        var window = new MainWindow();
        // Once the window is up: before it, what waits for a link would go on
        // outside the window's thread. Awaited, so that a failure is not lost.
        window.Loaded += async (_, _) =>
        {
            var listening = Listen(window);
            if (link is not null) window.Follow(link);
            await listening;
        };
        return app.Run(window);
    }

    static async Task Listen(MainWindow window)
    {
        while (true)
        {
            using var from = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await from.WaitForConnectionAsync();
            using var r = new StreamReader(from);
            var link = await r.ReadLineAsync();
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
            if (!string.IsNullOrEmpty(link)) window.Follow(link);
        }
    }

    /// <summary>mobiumshop:// opens this program, for this user.</summary>
    static void RegisterLinks()
    {
        using var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\mobiumshop");
        k.SetValue("", "URL:Morpho Market");
        k.SetValue("URL Protocol", "");
        using var c = k.CreateSubKey(@"shell\open\command");
        c.SetValue("", $"\"{Environment.ProcessPath}\" \"%1\"");
        // So that its name alone starts it.
        using var p = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\MorphoMarket.exe");
        p.SetValue("", Environment.ProcessPath!);
    }

    /// <summary>Runs the spec's pricing cases against this app's arithmetic.</summary>
    static int Check(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        int ran = 0, failed = 0;
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            string? Str(JsonElement e, string n) =>
                e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            var cart = c.GetProperty("cart").EnumerateArray()
                .Select(l => new Line(Str(l, "id")!, Str(l, "variant"), l.GetProperty("qty").GetInt32())).ToList();
            // A case that switches a deliberate bug on says what the bug makes of it.
            var bugs = c.TryGetProperty("bugs", out var on) ? on.EnumerateArray().Select(b => b.GetString()!).ToHashSet() : [];
            var (o, refused) = Pricing.Price(cart, Str(c, "coupon"), Enum.Parse<Method>(Str(c, "method") ?? "standard"),
                Str(c, "state") ?? "CA", bugs,
                c.TryGetProperty("times", out var times) ? times.GetInt32() : 1);
            var wrong = new List<string>();
            foreach (var e in c.GetProperty("expect").EnumerateObject())
            {
                object? got = e.Name switch
                {
                    "merch" => o?.Merch, "discount" => o?.Discount, "shipping" => o?.Shipping, "tax" => o?.Tax,
                    "gift" => o?.Gift, "total" => o?.Total, "grams" => o?.Grams, _ => refused,
                };
                if (e.Value.ToString() != (got?.ToString() ?? "")) wrong.Add($"{e.Name} is {got ?? "nothing"}, want {e.Value}");
            }
            ran++;
            if (wrong.Count == 0) continue;
            failed++;
            Console.WriteLine($"FAIL {Str(c, "name")}: {string.Join("; ", wrong)}");
        }
        Console.WriteLine($"{ran - failed} of {ran} pricing cases pass");
        return failed == 0 && ran > 0 ? 0 : 1;
    }

    [DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int pid);
}
