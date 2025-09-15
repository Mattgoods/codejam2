using Spectre.Console;

namespace CrashGame
{
    /*
     * Really cool welcome screen, I loved how interactive and clean it looked!
     */
    public static class UI
    {
        /// Displays welcome screen with controls.
        
        public static void Welcome()
        {
            AnsiConsole.Clear();
            var title = new FigletText("MGoods Casino").Color(Color.Cyan1).Centered();
            AnsiConsole.Write(title);

            var rule = new Rule("[Cyan]--[/]") { Justification = Justify.Center, Style = new Style(Color.Grey54) };
            AnsiConsole.Write(rule);

            AnsiConsole.Write(Align.Center(new Markup("Welcome to our casino, the only game we offer is [bold]CRASH[/].")));
            AnsiConsole.Write(Align.Center(new Markup("Enter your wager, watch the graph go up, and win money (fake).")));
            AnsiConsole.WriteLine();
            AnsiConsole.WriteLine();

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
}
