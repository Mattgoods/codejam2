using Spectre.Console;
using System;
using System.Threading;

namespace CrashGame
{
    class Program
    {

        // Player balance is persistent across rounds
        static decimal Balance = 1000m;

        static void Main()
        {
            UI.Welcome();
            Console.ReadLine();
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            while (true)
            {
                // Drain leftover keypresses (avoids accidental skips)
                while (Console.KeyAvailable) Console.ReadKey(intercept: true);

                AnsiConsole.Clear();
                AnsiConsole.Write(new FigletText("CRASH").Color(Color.Cyan1));
                AnsiConsole.MarkupLine($"[grey]Current Balance: [bold green]{Balance:C}[/][/]");

                // Comment: You might want to make a function that creates new TextPrompts in order
                // to reduce redundancy of different prompts like a CreatePrompt() method

                // User chooses to start or quit
                var input = AnsiConsole.Prompt(
                    new TextPrompt<string>("[grey]Press [bold]Enter[/] to start, or type 'q' to quit:[/]")
                        .AllowEmpty()
                ).Trim();

                if (string.Equals(input, "q", StringComparison.OrdinalIgnoreCase))
                    break;

                // Ask user for bet amount (validated)
                decimal bet = AnsiConsole.Prompt(
                    new TextPrompt<decimal>($"Enter bet amount (Balance: [green]{Balance:C}[/]):")
                        .Validate(b => b > 0 && b <= Balance
                            ? ValidationResult.Success()
                            : ValidationResult.Error("Bet must be > 0 and ≤ current balance."))
                );

                Balance = Game.PlayRound(bet, Balance);

                // Restart automatically if funds are gone
                if (Balance <= 0m)
                {
                    AnsiConsole.MarkupLine("\n[bold red]You’re out of funds.[/] [yellow]Restarting with $1,000...[/]");
                    Balance = 1000m;
                    Thread.Sleep(3000);
                    continue;
                }

                AnsiConsole.MarkupLine("\n[grey]Press Enter for menu...[/]");
                while (Console.KeyAvailable) Console.ReadKey(true);
                Console.ReadLine();
            }

            AnsiConsole.MarkupLine("[grey]Thanks for playing![/]");
        }
    }
}
