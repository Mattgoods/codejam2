using Spectre.Console;
using System;
using System.Collections.Generic;
using System.Threading;

namespace CrashGame
{
    public static class Game
    {
        /// Plays one round of Crash. Handles multiplier growth,
        /// cashout logic, and crash point detection.
        
        public static decimal PlayRound(decimal bet, decimal balance)
        {
            balance -= bet; // Lock bet into pot

            var rng = new Random();
            const double MinCrash = 1.20;
            const double MaxCrash = 20.00;
            // Random crash point between 1.2x and 20x
            double crashPoint = Math.Round(MinCrash + rng.NextDouble() * (MaxCrash - MinCrash), 2);

            double mult = 1.00;          // Current multiplier
            const double step = 0.01;    // Increase per frame
            bool cashedOut = false;
            double? cashoutAt = null;
            bool busted = false;

            // Alternatively, using randomized step increments such as:
            // double value = Random.Shared.NextDouble();
            // or using planned spike points could differentiate the game play every game or change difficulty but this 
            // logic is still fitting for the game.

            var points = new List<double>(); // Stores multiplier history for graph

            var graphPanel = new Panel("").Header("Multiplier").Border(BoxBorder.Rounded).Expand();
            var statusPanel = new Panel("").Border(BoxBorder.Rounded).Expand();

            double yMaxSeen = 1.0;

            // Using a struct here to group all of the variables could improve readability here, 
            // keeps the game loop clean, and easier to debug.

            AnsiConsole.Live(new Rows(graphPanel, statusPanel)).Start(ctx =>
            {
                while (true)
                {
                    // Non-blocking cash-out if user presses Space
                    if (Console.KeyAvailable)
                    {
                        var key = Console.ReadKey(intercept: true).Key;
                        if (key == ConsoleKey.Spacebar && !cashedOut)
                        {
                            cashedOut = true;
                            cashoutAt = mult;
                        }
                    }

                    // Add current multiplier to history
                    points.Add(mult);
                    if (mult > yMaxSeen) yMaxSeen = mult;

                    // Increase multiplier smoothly
                    mult = Math.Round(mult + step, 2);
                    Thread.Sleep(7);

                    busted = mult >= crashPoint;

                    // Graph dimensions scale with terminal size
                    int width = Math.Clamp(AnsiConsole.Profile.Width - 12, 50, 160);
                    int height = Math.Clamp((int)(AnsiConsole.Profile.Height * 0.35), 12, 22);

                    // Render updated graph + status
                    string graphMarkup = Graph.BuildLineGraphGrid(points, Math.Max(crashPoint, mult), width, height, false, false, cashoutAt);

                    // Flashing "CASH OUT" button
                    bool pulse = (DateTime.UtcNow.Millisecond / 250) % 2 == 0;
                    string button = pulse
                        ? "[black on lime]   CASH OUT 💸   [/]"
                        : "[white on green]   CASH OUT 💸   [/]";

                    graphPanel = new Panel(new Markup(graphMarkup))
                        .Header($"Bal: [green]{balance:C}[/]  |  Bet: [yellow]{bet:C}[/]  |  x{mult:F2}")
                        .Border(BoxBorder.Rounded).Expand();

                    string state = busted
                        ? $"[bold red]💥 CRASHED at x{mult:F2}[/]"
                        : cashedOut
                            ? $"[bold lime]✅ CASHED OUT at x{cashoutAt!.Value:F2}[/]"
                            : $"Press [yellow]Space[/] to {button}";

                    statusPanel = new Panel(new Markup(state + "\n[grey]Graph shows entire history.[/]"))
                        .Border(BoxBorder.Double).Expand();

                    ctx.UpdateTarget(new Rows(graphPanel, statusPanel));
                    ctx.Refresh();

                    // Stop loop if busted
                    if (busted)
                    {
                        Graph.BlinkCrash(points, crashPoint, width, height, ctx, bet, balance);
                        break;
                    }
                }
            });

            // Handle winnings
            if (cashedOut && cashoutAt.HasValue && cashoutAt.Value < crashPoint)
            {
                decimal win = Math.Round(bet * (decimal)cashoutAt.Value, 2);
                decimal profit = win - bet;
                balance += win;

                AnsiConsole.MarkupLine($"\n[bold lime]✅ You cashed out at x{cashoutAt!.Value:F2}[/] for [bold]{win:C}[/] (profit [green]{profit:C}[/]).");
            }
           // Instead of handling the winnings with an if statement, it may be clearer to use
           // a helper method to handle the logic and build upon this game in the future, such as adding additional rounds.


            AnsiConsole.MarkupLine($"[bold]Current Balance:[/] [green]{balance:C}[/]");
            return balance;
        }
    }
}
