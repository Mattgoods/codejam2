using Spectre.Console;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace CrashGame
{
    public static class Graph
    {
        /// Resample multiplier history to fit available width.
        
        private static double[] BucketizeMax(List<double> data, int width)
        {
            var cols = new double[width];
            if (data.Count <= width)
            {
                for (int i = 0; i < data.Count; i++)
                    cols[i] = Math.Max(cols[i], data[i]);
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
        /// Draws stake-like line graph with history, crash indicator, and optional cashout marker.
        /// 
        // Commment: Awesome implemntation of the graph and visualization
        
        public static string BuildLineGraphGrid(List<double> data, double maxY, int width, int height, bool blinkOn, bool crashed, double? cashoutAt = null)
        {
            if (maxY <= 0) maxY = 1;
            if (width <= 0 || height <= 0 || data.Count == 0) return "";

            var cols = BucketizeMax(data, width);

            var yRows = new int[width];
            for (int x = 0; x < width; x++)
            {
                double norm = Math.Clamp(cols[x] / maxY, 0, 1);
                int row = (int)Math.Round((1.0 - norm) * (height - 1));
                yRows[x] = row;
            }

            var grid = new char[height, width];
            var color = new string[height, width];

            //Comment: Maybe group these colors into a struct or class for better organization
            // which allows more colors and diversity and easier to manage

            string lineColor = (crashed && blinkOn) ? "red" : "yellow1";
            string pointColor = (crashed && blinkOn) ? "red" : "aqua";
            string bridgeColor = (crashed && blinkOn) ? "red" : "yellow1";

            // Draw polyline
            grid[yRows[0], 0] = '•';
            color[yRows[0], 0] = lineColor;

            for (int x = 1; x < width; x++)
            {
                int yPrev = yRows[x - 1];
                int yCurr = yRows[x];

                // Vertical line for big jumps
                for (int y = Math.Min(yPrev, yCurr) + 1; y < Math.Max(yPrev, yCurr); y++)
                {
                    grid[y, x] = '│';
                    color[y, x] = bridgeColor;
                }

                // Connect with slope
                char ch = (yCurr == yPrev) ? '─' : (yCurr < yPrev ? '╱' : '╲');
                grid[yCurr, x] = ch;
                color[yCurr, x] = lineColor;
            }

            // Highlight last point
            int lastX = width - 1;
            int lastY = yRows[lastX];
            grid[lastY, lastX] = '●';
            color[lastY, lastX] = pointColor;

            // Optional cashout marker
            if (cashoutAt.HasValue)
            {
                int index = data.FindIndex(v => v >= cashoutAt.Value);
                if (index != -1)
                {
                    int cashoutX = (int)Math.Round(index * (width - 1) / (double)(data.Count - 1));
                    int cashoutY = yRows[cashoutX];
                    grid[cashoutY, cashoutX] = '★';
                    color[cashoutY, cashoutX] = "lime";
                }
            }

            // Render into string with axis
            var sb = new StringBuilder();
            for (int row = 0; row < height; row++)
            {
                sb.Append("[grey]│[/]");
                for (int x = 0; x < width; x++)
                {
                    char ch = grid[row, x];
                    if (ch == '\0') { sb.Append(' '); continue; }

                    string c = color[row, x] ?? lineColor;
                    sb.Append('[').Append(c).Append(']').Append(ch).Append("[/]");
                }
                sb.Append('\n');
            }
            sb.Append("[grey]└").Append(new string('─', width)).Append("[/]");
            return sb.ToString();
        }

        /// Blink the graph red on crash for effect.
        /// 
        // Commnet: Super cool effect.
        
        public static void BlinkCrash(List<double> points, double crashPoint, int width, int height, LiveDisplayContext ctx, decimal bet, decimal balance)
        {
            for (int i = 0; i < 8; i++)
            {
                bool on = (i % 2 == 0);
                string blinkGraph = BuildLineGraphGrid(points, crashPoint, width, height, on, true);
                var graphPanel = new Panel(new Markup(blinkGraph))
                    .Header($"Bal: [green]{balance:C}[/]  |  Bet: [yellow]{bet:C}[/]  |  x{crashPoint:F2}")
                    .Border(BoxBorder.Rounded).Expand();

                var statusPanel = new Panel(new Markup($"[bold red]💥 CRASHED at x{crashPoint:F2}[/]"))
                    .Border(BoxBorder.Double).Expand();

                ctx.UpdateTarget(new Rows(graphPanel, statusPanel));
                ctx.Refresh();
                Thread.Sleep(120);
            }
        }
    }
}
