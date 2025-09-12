using Spectre.Console;
using System;
using System.Collections.Generic;
using System.Threading;
using SColor = Spectre.Console.Color;

class Program
{
    // Persistent balance across rounds
    static decimal Balance = 1000m;

    static void Main()
    {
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

        var rng = new Random();
        const double MinCrash = 1.20;
        const double MaxCrash = 20.00;
        double crashPoint = Math.Round(MinCrash + rng.NextDouble() * (MaxCrash - MinCrash), 2);

        double mult = 1.00;
        const double step = 0.01; // hundredths
        bool cashedOut = false;
        bool busted = false;

        var points = new List<double>();
        var graphPanel = new Panel("").Header("Multiplier").Border(BoxBorder.Rounded).Expand();
        var statusPanel = new Panel("").Border(BoxBorder.Rounded).Expand();

        double finalMult = mult;
        double yMaxSeen = 1.0; // monotonic Y-scale (doesn't reveal future bust)

        AnsiConsole.Live(new Rows(graphPanel, statusPanel)).Start(ctx =>
        {
            while (true)
            {
                // Non-blocking cash-out (Space)
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(intercept: true).Key;
                    if (key == ConsoleKey.Spacebar) cashedOut = true;
                }

                points.Add(mult);
                if (mult > yMaxSeen) yMaxSeen = mult;
                busted = mult >= crashPoint;

                // Graph size
                int width = Math.Clamp(AnsiConsole.Profile.Width - 12, 50, 160);
                int height = Math.Clamp((int)(AnsiConsole.Profile.Height * 0.35), 12, 22);

                // Y auto-scales to the highest multiplier seen so far (plus a bit of headroom)
                double yMax = Math.Max(1.0, yMaxSeen) * 1.08;

                // Stake-like line graph
                string graphMarkup = BuildLineGraphGrid(points, yMax, width, height, blinkOn: false, crashed: false);

                // Pulsing CASH OUT "button"
                bool pulse = (DateTime.UtcNow.Millisecond / 250) % 2 == 0;
                string button = pulse
                    ? "[black on lime]   CASH OUT 💸   [/]"
                    : "[white on green]   CASH OUT 💸   [/]";

                // ⬇️ Notice: no bust value shown anywhere
                graphPanel = new Panel(new Markup(graphMarkup))
                    .Header($"Bal: [green]{Balance:C}[/]  |  Bet: [yellow]{bet:C}[/]  |  x{mult:F2}")
                    .Border(BoxBorder.Rounded).Expand();

                string state = busted
                    ? $"[bold red]💥 CRASHED at x{mult:F2}[/]"
                    : cashedOut
                        ? $"[bold lime]✅ CASHED OUT at x{mult:F2}[/]"
                        : $"Press [yellow]Space[/] to {button}";

                statusPanel = new Panel(new Markup(state + "\n[grey]Graph shows entire history (Y auto-scales).[/]"))
                    .Border(BoxBorder.Double).Expand();

                ctx.UpdateTarget(new Rows(graphPanel, statusPanel));
                ctx.Refresh();

                if (busted || cashedOut)
                {
                    finalMult = mult;

                    // Blink the line red a few times on crash
                    if (busted)
                    {
                        for (int i = 0; i < 8; i++) // ~1s blink
                        {
                            bool on = (i % 2 == 0);
                            string blinkGraph = BuildLineGraphGrid(points, yMax, width, height, blinkOn: on, crashed: true);
                            graphPanel = new Panel(new Markup(blinkGraph))
                                .Header($"Bal: [green]{Balance:C}[/]  |  Bet: [yellow]{bet:C}[/]  |  x{mult:F2}")
                                .Border(BoxBorder.Rounded).Expand();

                            statusPanel = new Panel(new Markup($"[bold red]💥 CRASHED at x{mult:F2}[/]"))
                                .Border(BoxBorder.Double).Expand();

                            ctx.UpdateTarget(new Rows(graphPanel, statusPanel));
                            ctx.Refresh();
                            Thread.Sleep(120);
                        }
                    }
                    break;
                }

                mult = Math.Round(mult + step, 2);
                Thread.Sleep(10); // ~100 updates/sec for smooth hundredths
            }
        });

        // Payouts + final balance
        if (cashedOut && !busted)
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


    // Render entire history within available width by resampling data to columns.
    // Uses Unicode block levels U+2581..U+2588 to approximate height.
    static string BuildBarsFull(List<double> data, double max, int width)
    {
        if (data.Count == 0 || width <= 0) return "";
        var cols = new char[width];

        if (data.Count <= width)
        {
            for (int i = 0; i < data.Count; i++)
                cols[i] = LevelChar(data[i], max);
            // fill remainder with thin baseline so length matches width (optional)
            for (int i = data.Count; i < width; i++)
                cols[i] = ' ';
        }
        else
        {
            // Resample by picking representative points across the whole series
            for (int x = 0; x < width; x++)
            {
                int idx = (int)Math.Round(x * (data.Count - 1) / (double)(width - 1));
                cols[x] = LevelChar(data[idx], max);
            }
        }

        return new string(cols);
    }

    static string BuildGraphGrid(List<double> data, double maxY, int width, int height, bool blinkOn, bool crashed)
    {
        if (maxY <= 0) maxY = 1;
        if (width <= 0 || height <= 0 || data.Count == 0) return "";

        // Bucketize entire history into 'width' columns, preserving spikes via max.
        var cols = BucketizeMax(data, width);

        // Convert each column's value to a vertical height (0..height)
        var h = new int[width];
        for (int x = 0; x < width; x++)
            h[x] = (int)Math.Clamp(Math.Round(cols[x] / maxY * height), 0, height);

        // Rightmost (current) column index to highlight
        int lastIdx = (data.Count <= width) ? Math.Max(0, data.Count - 1) : width - 1;

        var sb = new System.Text.StringBuilder();

        // Draw from TOP row to BOTTOM row so the bars "fill upward"
        for (int row = height - 1; row >= 0; row--)
        {
            sb.Append("[grey]│[/]"); // Y-axis

            for (int x = 0; x < width; x++)
            {
                bool fill = h[x] > row; // bottom-up fill
                if (!fill)
                {
                    sb.Append(' ');
                    continue;
                }

                // Color rules:
                //  - When crashed & blinking: everything red
                //  - Otherwise: highlight the rightmost/active column, others blue
                string color =
                    (crashed && blinkOn) ? "red" :
                    (x == lastIdx) ? "aqua" :
                                            "deepskyblue1";

                sb.Append($"[{color}]█[/]");
            }

            sb.Append('\n');
        }

        // Bottom X-axis
        sb.Append("[grey]└");
        sb.Append(new string('─', width));
        sb.Append("[/]");
        return sb.ToString();
    }


    static double[] BucketizeMax(List<double> data, int width)
    {
        var cols = new double[width];
        if (data.Count <= width)
        {
            for (int i = 0; i < data.Count; i++)
            {
                cols[i] = Math.Max(cols[i], data[i]);
            }
            // remaining columns stay 0 (empty space)
            return cols;
        }

        double bucket = (double)data.Count / width;
        for (int x = 0; x < width; x++)
        {
            int start = (int)Math.Floor(x * bucket);
            int end = (int)Math.Floor((x + 1) * bucket);
            if (end <= start) end = start + 1;
            double m = 0;
            for (int i = start; i < end && i < data.Count; i++)
                if (data[i] > m) m = data[i];
            cols[x] = m;
        }
        return cols;
    }

    static char LevelChar(double v, double max)
    {
        if (max <= 0) return ' ';
        double level = Math.Clamp(Math.Round(v * 8.0 / max), 1, 8);
        return (char)(0x2580 + (int)level); // U+2581..U+2588
    }

    // LINE GRAPH (Stake-like): empty grid + rising polyline.
    // - Whole history bucketized to width
    // - Y auto-scales to max (crash or current)
    // - Current (rightmost) point highlighted
    // - When crashed && blinkOn: line turns red
    static string BuildLineGraphGrid(List<double> data, double maxY, int width, int height, bool blinkOn, bool crashed)
    {
        if (maxY <= 0) maxY = 1;
        if (width <= 0 || height <= 0 || data.Count == 0) return "";

        // 1) Bucketize history to 'width' columns using max to preserve spikes
        var cols = BucketizeMax(data, width);

        // 2) Map column values to grid rows (0 = top, height-1 = bottom)
        var yRows = new int[width];
        for (int x = 0; x < width; x++)
        {
            double norm = Math.Clamp(cols[x] / maxY, 0, 1);
            int row = (int)Math.Round((1.0 - norm) * (height - 1)); // higher value -> higher on screen
            yRows[x] = row;
        }

        // 3) Prepare grid
        var grid = new char[height, width];
        var color = new string[height, width];

        string lineColor = (crashed && blinkOn) ? "red" : "yellow1";
        string pointColor = (crashed && blinkOn) ? "red" : "aqua";
        string bridgeColor = (crashed && blinkOn) ? "red" : "yellow1";

        // 4) Draw polyline across columns
        //    We connect prev -> curr with a slope glyph (╱╲─) and vertical bridges for big jumps.
        if (width > 0)
        {
            // Put an initial dot
            int y0 = yRows[0];
            grid[y0, 0] = '•';
            color[y0, 0] = lineColor;

            for (int x = 1; x < width; x++)
            {
                int yPrev = yRows[x - 1];
                int yCurr = yRows[x];

                // vertical bridge (if jump > 1 row)
                int yMin = Math.Min(yPrev, yCurr);
                int yMax = Math.Max(yPrev, yCurr);
                for (int y = yMin + 1; y < yMax; y++)
                {
                    grid[y, x] = '│';
                    color[y, x] = bridgeColor;
                }

                // slope char for the step into this column
                char ch = (yCurr == yPrev) ? '─' : (yCurr < yPrev ? '╱' : '╲');
                grid[yCurr, x] = ch;
                color[yCurr, x] = lineColor;
            }

            // 5) Highlight current point (rightmost column)
            int lastX = width - 1;
            int lastY = yRows[lastX];
            grid[lastY, lastX] = '●';
            color[lastY, lastX] = pointColor;
        }

        // 6) Render with axes
        var sb = new System.Text.StringBuilder();
        for (int row = 0; row < height; row++)
        {
            sb.Append("[grey]│[/]");                        // Y-axis
            for (int x = 0; x < width; x++)
            {
                char ch = grid[row, x];
                if (ch == '\0') { sb.Append(' '); continue; }

                string c = color[row, x] ?? lineColor;
                sb.Append('[').Append(c).Append(']').Append(ch).Append("[/]");
            }
            sb.Append('\n');
        }
        sb.Append("[grey]└").Append(new string('─', width)).Append("[/]"); // X-axis
        return sb.ToString();
    }

}
