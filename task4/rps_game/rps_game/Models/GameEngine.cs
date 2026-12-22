namespace rps_game.Models
{
    public class Move
    {
        public string Name { get; set; } = "";
    }

    public class GameEngine
    {
        public Guid Id { get; } = Guid.NewGuid();
        public List<Move> MoveSet { get; init; } =
        [
            new Move { Name = "Rock" },
            new Move { Name = "Paper" },
            new Move { Name = "Scissors" }
        ];

        public int PickWinner(Move x, Move y)
        {
            if (x == y) return 0;

            int total = MoveSet.Count;
            int n = (total - 1) / 2;
            int distance = (MoveSet.IndexOf(y) - MoveSet.IndexOf(x) + total) % total;
            return distance <= n ? -1 : 1;
        }
    }
}
