using System.Text.RegularExpressions;

namespace rps_game.Models
{
    public static class HelperBot
    {
        public static string Answer(string question, GameEngine game)
        {
            var moves = game.MoveSet.ToDictionary(m => m.Name, StringComparer.OrdinalIgnoreCase);
            var names = moves.Keys.OrderByDescending(name => name.Length).Select(Regex.Escape);
            var pattern = @"(?<!\w)(?:" + string.Join("|", names) + @")(?!\w)";
            const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
            var matches = Regex.Matches(question, pattern, options);

            if (matches.Count == 1)
            {
                Move x = moves[matches[0].Value];
                var wins = game.MoveSet.Where(m => game.PickWinner(x, m) == 1).Select(m => m.Name);
                var losses = game.MoveSet.Where(m => game.PickWinner(x, m) == -1).Select(m => m.Name);
                return $"{x.Name} beats {string.Join(", ", wins)} but is beaten by {string.Join(", ", losses)}.";
            }

            if (matches.Count == 2)
            {
                Move x = moves[matches[0].Value];
                Move y = moves[matches[1].Value];
                int start = matches[0].Index + matches[0].Length;
                string between = question[start..matches[1].Index];
                if (Regex.IsMatch(between, @"\bby\b", options))
                    (x, y) = (y, x);

                return game.PickWinner(x, y) == 1 ? "Yes" : "No";
            }

            if (matches.Count == 0 && Regex.IsMatch(question, @"\bstrategy\b", options))
                return "Pray to the GOD of random";

            return "Try better question";
        }
    }
}
