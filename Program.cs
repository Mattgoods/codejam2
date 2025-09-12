using Spectre.Console;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Diagnostics; // ← for Stopwatch
using SColor = Spectre.Console.Color;

class Program
{
    // Persistent balance across rounds
    static decimal Balance = 1000m;

    static void Main()
    {

        Welcome();
        Console.ReadLine();
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        while (true)
        {
            // Drain any leftover keys from last round
            while (Console.KeyAvailable) Console.ReadKey(intercept: true);

            AnsiConsole.Clear();
            AnsiConsole.Write(new FigletText("CRASH").Color(SColor.Cyan1));
            AnsiConsole.MarkupLine($"[grey]Current Balance: [bold green]{Balance:C}[/][/]");

            // Allow empty input so Enter starts immediately
            var input = AnsiConsole.Prompt(
                new TextPrompt<string>("[grey]Press [bold]Enter[/] to start, or type 'q' to quit:[/]")
                    .AllowEmpty()
            ).Trim();

            if (string.Equals(input, "q", StringComparison.OrdinalIgnoreCase))
                break;

            // Bet (validated vs balance)
            decimal bet = AnsiConsole.Prompt(
                new TextPrompt<decimal>($"Enter bet amount (Balance: [green]{Balance:C}[/]):")
                    .Validate(b => b > 0 && b <= Balance
                        ? ValidationResult.Success()
                        : ValidationResult.Error("Bet must be > 0 and ≤ current balance."))
            );

            PlayRound(bet);

            // <<< AUTO-RESTART LOGIC >>>
            if (Balance <= 0m)
            {
                AnsiConsole.MarkupLine("\n[bold red]You’re out of funds.[/] [yellow]Restarting with $1,000...[/]");
                Balance = 1000m;
                Thread.Sleep(3000);
                // Skip the “Press Enter for menu…” pause and go straight to a fresh start
                continue;
            }

            AnsiConsole.MarkupLine("\n[grey]Press Enter for menu...[/]");
            // Drain again so stray Space/Enter from the round doesn’t auto-advance
            while (Console.KeyAvailable) Console.ReadKey(true);
            Console.ReadLine();
        }

        AnsiConsole.MarkupLine("[grey]Thanks for playing![/]");
    }

    static void PlayRound(decimal bet)
    {
        // Lock the stake
        Balance -= bet;

        const double targetMult = 20.00;     // Visual max of the simple line graph
        const double secondsToReach20x = 12; // ← MAIN SPEED KNOB (bigger = slower climb)
        const int    tickDelayMs        = 25; // frame pacing (smoothness)

        // Random crash point in [1.00, 20.00]; round to 2 decimals.
        // Change MinCrash to 1.20 if you never want instant busts.
        const double MinCrash = 1.00;
        const double MaxCrash = 20.00;
        var rng = new Random();
        double crashPoint = Math.Round(MinCrash + rng.NextDouble() * (MaxCrash - MinCrash), 2);

        bool cashedOut = false;
        bool busted = false;
        bool won = false;
        double finalMult = 1.0;

        var graphPanel = new Panel("").Header("Multiplier").Border(BoxBorder.Rounded).Expand();
        var statusPanel = new Panel("").Border(BoxBorder.Rounded).Expand();

        AnsiConsole.Live(new Rows(graphPanel, statusPanel)).Start(ctx =>
        {
            int width  = Math.Clamp(AnsiConsole.Profile.Width - 12, 50, 160);
            int height = Math.Clamp((int)(AnsiConsole.Profile.Height * 0.35), 12, 22);

            var sw = Stopwatch.StartNew();

            while (true)
            {
                // Non-blocking cash-out (Space)
                while (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(intercept: true).Key;
                    if (key == ConsoleKey.Spacebar) cashedOut = true;
                }

                // progress grows linearly with time, not columns
                double progress = Math.Min(1.0, sw.Elapsed.TotalSeconds / secondsToReach20x);
                double mult = 1.0 + (targetMult - 1.0) * progress;

                // Crash when reaching the random crash point
                if (mult >= crashPoint)
                {
                    mult = crashPoint;
                    busted = true;
                }

                // Number of columns to draw, based on time progress
                int drawnCols = Math.Max(1, (int)Math.Round(progress * (width - 1)) + 1);
                string graphMarkup = DrawUpwardLine(width, height, drawnCols);

                graphPanel = new Panel(new Markup(graphMarkup))
                    .Header($"Bal: [green]{Balance:C}[/]  |  Bet: [yellow]{bet:C}[/]  |  x{mult:F2}")
                    .Border(BoxBorder.Rounded).Expand();

                bool pulse = (DateTime.UtcNow.Millisecond / 250) % 2 == 0;
                string button = pulse ? "[black on lime]   CASH OUT 💸   [/]" : "[white on green]   CASH OUT 💸   [/]";

                string state = busted
                    ? $"[bold red]💥 CRASHED at x{mult:F2}[/]"
                    : (cashedOut ? $"[bold lime]✅ CASHED OUT at x{mult:F2}[/]" : $"Press [yellow]Space[/] to {button}");

                statusPanel = new Panel(new Markup(state))
                    .Border(BoxBorder.Double).Expand();

                ctx.UpdateTarget(new Rows(graphPanel, statusPanel));
                ctx.Refresh();

                if (busted || cashedOut || progress >= 1.0)
                {
                    finalMult = mult;
                    won = cashedOut && !busted;

                    // Quick blink if busted
                    if (busted)
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            string g = DrawUpwardLine(width, height, drawnCols);
                            string tinted = i % 2 == 0 ? g.Replace("[yellow1]", "[red]") : g;

                            graphPanel = new Panel(new Markup(tinted))
                                .Header($"Bal: [green]{Balance:C}[/]  |  Bet: [yellow]{bet:C}[/]  |  x{finalMult:F2}")
                                .Border(BoxBorder.Rounded).Expand();

                            statusPanel = new Panel(new Markup($"[bold red]💥 CRASHED at x{finalMult:F2}[/]"))
                                .Border(BoxBorder.Double).Expand();

                            ctx.UpdateTarget(new Rows(graphPanel, statusPanel));
                            ctx.Refresh();
                            Thread.Sleep(100);
                        }
                    }

                    break;
                }

                Thread.Sleep(tickDelayMs);
            }
        });

        // Payouts + final balance
        if (won)
        {
            decimal win = Math.Round(bet * (decimal)finalMult, 2);
            decimal profit = win - bet;
            Balance += win;
            AnsiConsole.MarkupLine($"[bold lime]✅ You cashed out at x{finalMult:F2}[/] for [bold]{win:C}[/] (profit [green]{profit:C}[/]).");
        }
        else
        {
            AnsiConsole.MarkupLine($"[bold red]💥 Crashed at x{finalMult:F2}[/]. You lost your bet of [red]{bet:C}[/].");
        }

        AnsiConsole.MarkupLine($"[bold]Current Balance:[/] [green]{Balance:C}[/]");
    }

    // Draw a straight, rising line from bottom-left to top-right,
    // colored consistently; deterministic and tiny.
    static string DrawUpwardLine(int width, int height, int drawnCols)
    {
        drawnCols = Math.Clamp(drawnCols, 1, width);
        var grid = new char[height, width];

        for (int x = 0; x < drawnCols; x++)
        {
            double t = (double)x / (width - 1);                // 0..1
            int y = height - 1 - (int)Math.Round(t * (height - 1));
            // simple connection to previous point
            if (x > 0)
            {
                int yPrev = height - 1 - (int)Math.Round((double)(x - 1) / (width - 1) * (height - 1));
                grid[y, x] = (y == yPrev) ? '─' : (y < yPrev ? '╱' : '╲');
            }
            else
            {
                grid[y, x] = '•';
            }
        }

        var sb = new System.Text.StringBuilder();
        for (int row = 0; row < height; row++)
        {
            sb.Append("[grey]│[/]");
            for (int x = 0; x < width; x++)
            {
                char ch = grid[row, x];
                sb.Append(ch == '\0' ? ' ' : $"[yellow1]{ch}[/]");
            }
            sb.Append('\n');
        }
        sb.Append("[grey]└").Append(new string('─', width)).Append("[/]");
        return sb.ToString();
    }

    // Welcome art when program first loads
    // Purely for visuals using `Spectre.Console` Lib
    static void Welcome()
    {
        AnsiConsole.Clear();

        var title = new FigletText("MGoods Casino").Color(Color.Cyan1).Centered();

        AnsiConsole.Write(title);

        var rule = new Rule("[Cyan]--[/]") { Justification = Justify.Center, Style = new Style(Color.Grey54) };
        AnsiConsole.Write(rule);

        // Intro to MGoods Casino
        AnsiConsole.Write(Align.Center(new Markup("Welcome to our casino, the only game we offer is [bold]CRASH[/].")));
        AnsiConsole.Write(Align.Center(new Markup("Enter your wager, watch the graph go up, and win money (fake)")));
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();

        // Controls to play the game
        var controls = new Table
        {
            Expand = false,
            Border = TableBorder.Rounded,
            BorderStyle = new Style(Color.CadetBlue)
        };
        controls.Title = new TableTitle("[cyan]Controls[/]");
        controls.AddColumn(new TableColumn("[bold]Key[/]").Centered());
        controls.AddColumn(new TableColumn("[bold]Action[/]").Centered());
        controls.AddRow("[yellow]Enter[/]", "Start a round");
        controls.AddRow("[yellow]Space[/]", "Cash out during a round");
        controls.AddRow("[yellow]Q[/]", "Leave the casino (end program)");

        AnsiConsole.Write(Align.Center(controls));
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();

        // Start box telling the user to hit 'enter to begin'
        var panel = new Panel("[bold cyan]Press Enter to begin[/]\n[dim]You can quit later with 'q' at the prompt[/]")
        {
            Border = BoxBorder.Double,
            BorderStyle = new Style(Color.White),
            Padding = new Padding(2, 1),
            Expand = false
        };
        panel.Header = new PanelHeader("[cyan]Let’s play![/]", Justify.Center);

        AnsiConsole.Write(Align.Center(panel));
    }
}
