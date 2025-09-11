using System;
using System.Threading;
using System.Text;
using Spectre.Console;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8; // emoji/figlet rendering

        // SHOW WELCOME SCREEN (Spectre)
        Welcome();
        Console.ReadLine(); // wait for Enter to continue

        var rng = new Random();

        while (true)
        {
            Console.WriteLine("=== CRASH GAME ===");
            Console.WriteLine("Press Enter to start a round, or type 'q' to quit:");
            string input = Console.ReadLine();
            if (input?.ToLower() == "q")
                break;

            PlayRound(rng);
        }

        Console.WriteLine("Thanks for playing!");
    }

    static void PlayRound(Random rng)
    {
        int crashPoint = rng.Next(1, 101); // crash between 1–100
        int multiplier = 1;
        bool cashedOut = false;

        Console.WriteLine("Round starting... (press 'c' to cash out at any time)");

        while (true)
        {
            // Hotkey to cash out
            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.C)
                {
                    Console.WriteLine($"✅ You cashed out at {multiplier}x!");
                    cashedOut = true;
                    break;
                }
            }

            Console.WriteLine($"Multiplier: {multiplier}x");

            if (multiplier == crashPoint)
            {
                Console.WriteLine($"💥 Crashed at {crashPoint}x!");
                break;
            }

            multiplier++;
            Thread.Sleep(1000); // 1 second tick
        }

        if (!cashedOut && multiplier != crashPoint)
        {
            Console.WriteLine("Round ended.\n");
        }
    }

    static void Welcome()
    {
        AnsiConsole.Clear();

        // MattGoods Casino
        // Title: "MattGoods" (yellow) + "CRASH" (light blue)
        var left = new FigletText("MattGood").Color(Color.Yellow);
        var right = new FigletText(" CRASH").Color(Color.DeepSkyBlue1);

        var grid = new Grid();
        grid.AddColumn(new GridColumn());
        grid.AddColumn(new GridColumn());
        grid.AddRow(left, right);

        // Center the whole grid
        AnsiConsole.Write(Align.Center(grid));

        var rule = new Rule("[bold yellow]--[/]")
        {
            Justification = Justify.Center,
            Style = new Style(Color.Grey54)
        };
        AnsiConsole.Write(rule);

        // Intro copy (centered)
        // Intro copy (centered)
        AnsiConsole.Write(Align.Center(new Markup("Welcome to our casino, the only game we offer is [bold]CRASH[/].")));
        AnsiConsole.Write(Align.Center(new Markup("Enter your wager, watch the graph go up, and win money (fake)")));
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();

        // Controls table (centered)
        var controls = new Table
        {
            Expand = false,                      // allows Align.Center to work nicely
            Border = TableBorder.Rounded,
            BorderStyle = new Style(Color.CadetBlue)
        };
        controls.Title = new TableTitle("[cyan]Controls[/]");   // <-- FIX: TableTitle, not string
        controls.AddColumn(new TableColumn("[bold]Key[/]").Centered());
        controls.AddColumn(new TableColumn("[bold]Action[/]").Centered());
        controls.AddRow("[yellow]Enter[/]", "Start a round");
        controls.AddRow("[yellow]C[/]", "Cash out during a round");
        controls.AddRow("[yellow]Q[/]", "Quit from the main menu");

        AnsiConsole.Write(Align.Center(controls));
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine();


        // Start panel (centered)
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


    // TODO
    /*
        1. Add button for CASHING OUT
        2. Add nice image for game start (ASCII Art)
        3. Balance logic (start with $100)
        4. Algorithm for calculating when it will bust
        5. Spectre graph for watching multiplier
        6. Show where the game busts if cashout
        7. ASCII art for when we bust
    */
}
