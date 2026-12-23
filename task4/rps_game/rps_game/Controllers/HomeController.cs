using Microsoft.AspNetCore.Mvc;
using rps_game.Models;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace rps_game.Controllers
{
    public class HomeController : Controller
    {
        private static GameEngine currentGame = new();

        public IActionResult Index()
        {
            return View();
        }

        private static string ComputeHmac(byte[] key, string move)
        {
            return Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(move)));
        }

        [HttpPost]
        public IActionResult Play()
        {
            var game = currentGame;
            byte[] key = RandomNumberGenerator.GetBytes(32);
            int computerIndex = RandomNumberGenerator.GetInt32(game.MoveSet.Count);
            string hmac = ComputeHmac(key, game.MoveSet[computerIndex].Name);

            TempData.Remove("Result");
            TempData["GameId"] = game.Id;
            TempData["ComputerMove"] = computerIndex;
            TempData["Key"] = Convert.ToHexString(key);
            TempData["Hmac"] = hmac;
            ViewBag.Hmac = hmac;
            return View("Index", game.MoveSet);
        }

        [HttpPost]
        public IActionResult Choose(int move, string hmac)
        {
            var game = currentGame;
            if (TempData.Peek("GameId") is not Guid id || id != game.Id ||
                TempData["ComputerMove"] is not int computerIndex ||
                TempData.Peek("Key") is not string key ||
                move < 0 || move >= game.MoveSet.Count)
                return RedirectToAction("Index");

            Move player = game.MoveSet[move];
            Move computer = game.MoveSet[computerIndex];
            string result = game.PickWinner(player, computer) switch
            {
                1 => "Humanity prevails",
                -1 => "You succumbed to AI",
                _ => "Draw"
            };

            TempData["Result"] = $"Player:{player.Name} \nComputer:{computer.Name}]\nResult:{result}";
            return ShowResult(game, key, computerIndex);
        }

        [HttpPost]
        public IActionResult Check(string? key, int move, string hmac)
        {
            var game = currentGame;
            if (TempData.Peek("Result") == null ||
                TempData.Peek("GameId") is not Guid id || id != game.Id ||
                TempData.Peek("Hmac") is not string original || hmac != original ||
                move < 0 || move >= game.MoveSet.Count)
                return RedirectToAction("Index");

            if (key == null || key.Length != 64 || !key.All(Uri.IsHexDigit))
                ViewBag.Error = "Missing key";
            else
            {
                string computed = ComputeHmac(Convert.FromHexString(key), game.MoveSet[move].Name);
                ViewBag.Computed = computed;
                ViewBag.Matches = computed == original;
            }

            return ShowResult(game, key, move);
        }

        private IActionResult ShowResult(GameEngine game, string? key, int move)
        {
            ViewBag.Result = TempData.Peek("Result");
            ViewBag.Hmac = TempData.Peek("Hmac");
            ViewBag.Key = TempData.Peek("Key");
            ViewBag.InputKey = key;
            ViewBag.SelectedMove = move;
            return View("Index", game.MoveSet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("helper")]
        public async Task<IActionResult> Ask(string? question, [FromServices] CloudflareBot bot, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(question) || question.Length > 500)
                return BadRequest("500 chars limit");

            var game = currentGame;
            var answer = await bot.AskAsync(question, game, cancellationToken);
            return Content(answer ?? HelperBot.Answer(question, game), "text/plain");
        }

        public IActionResult Settings()
        {
            return View(currentGame.MoveSet.Select(move => move.Name).ToArray());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Settings(string[] names)
        {
            names = names.Select(name => name?.Trim() ?? "").ToArray();
            if (names.Length < 3 || names.Length % 2 == 0)
                ModelState.AddModelError("", "Use >=3 & odd number of moves");
            if (names.Contains("") || names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Length)
                ModelState.AddModelError("", "Names need to be unique and not empty");

            if (!ModelState.IsValid)
                return View(names);

            currentGame = new GameEngine
            {
                MoveSet = names.Select(name => new Move { Name = name }).ToList()
            };
            return RedirectToAction("Index");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
