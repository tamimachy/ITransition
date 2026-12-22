using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RpsGame.Game;

public sealed class HelpBot(HttpClient http, IConfiguration config, ILogger<HelpBot> logger)
{
    public async Task<(string Answer, string Source)> AnswerAsync(string question, string[] moves, CancellationToken ct)
    {
        string? apiKey = config["AI_API_KEY"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            try
            {
                string? ai = await AskLanguageModelAsync(apiKey, question, moves, ct);
                if (!string.IsNullOrWhiteSpace(ai)) return (ai.Trim(), "ai");
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "AI request failed, using rule-based answer");
            }
        }
        return (RuleBasedAnswer(question, moves), "rules");
    }

    // ===================== AI MODE (any OpenAI-compatible API, default: Groq)
    private async Task<string?> AskLanguageModelAsync(string apiKey, string question, string[] moves, CancellationToken ct)
    {
        string baseUrl = (config["AI_BASE_URL"] ?? "https://api.groq.com/openai/v1").TrimEnd('/');
        string model = config["AI_MODEL"] ?? "llama-3.3-70b-versatile";

        var body = new
        {
            model,
            temperature = 0.2,
            max_tokens = 400,
            messages = new object[]
            {
                new { role = "system", content = BuildSystemPrompt(moves) },
                new { role = "user", content = question }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/chat/completions")
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        using var response = await http.SendAsync(request, timeout.Token);
        response.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
        return json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
    }

    // Gives the AI the exact rules, so it never guesses
    private static string BuildSystemPrompt(string[] moves)
    {
        int n = moves.Length, half = n / 2;
        var sb = new StringBuilder();
        sb.AppendLine("You are the help bot of a one-player web game: a generalized, nontransitive Rock-Paper-Scissors.");
        sb.AppendLine($"The game has {n} moves, in this order: {string.Join(", ", moves)}.");
        sb.AppendLine($"Each move beats the {half} moves before it (wrapping around) and loses to the {half} moves after it. Same move = draw.");
        sb.AppendLine("Complete, authoritative list of who beats whom (use ONLY this):");
        for (int i = 0; i < n; i++)
        {
            sb.AppendLine($"- {moves[i]} beats: {string.Join(", ", Rules.Beats(n, i).Select(j => moves[j]))}; " +
                          $"loses to: {string.Join(", ", Rules.BeatenBy(n, i).Select(j => moves[j]))}.");
        }
        sb.AppendLine("The computer picks uniformly at random BEFORE the player and shows HMAC-SHA256(secret key, move) in advance; " +
                      "after the round it reveals the move and key so the player can verify it did not change its move.");
        sb.AppendLine($"Strategy: all moves are equally strong. Against a random opponent every move wins {half}/{n}, loses {half}/{n}, draws 1/{n}. " +
                      "Playing uniformly at random is optimal (Nash equilibrium); no strategy beats this computer long-term.");
        sb.AppendLine("Answer in at most 4 sentences, in the user's language. Only discuss this game. " +
                      "If a mentioned move is not in the list, say so and list the moves.");
        return sb.ToString();
    }

    // ===================== RULE ENGINE (works without any key)
    private static readonly Regex BeatWords = new(@"\b(beat|beats|beating|win|wins|winning|defeat|defeats|counter|counters|stronger|kill|kills|crush|crushes|against|over)\b", RegexOptions.IgnoreCase);
    private static readonly Regex LoseWords = new(@"\b(lose|loses|losing|lost|weak|weaker|weakness)\b", RegexOptions.IgnoreCase);
    private static readonly Regex FairWords = new(@"\b(fair|cheat|cheats|cheating|hmac|verify|honest|trust|rigged|key|proof|prove)\b", RegexOptions.IgnoreCase);
    private static readonly Regex StrategyWords = new(@"\b(strategy|strategies|best|optimal|should|recommend|advice|tip|tips|choose|pick)\b", RegexOptions.IgnoreCase);
    private static readonly Regex ListWords = new(@"\b(list|moves|options|available)\b", RegexOptions.IgnoreCase);
    private static readonly Regex RulesWords = new(@"\b(rule|rules|how|play|explain|work|works)\b", RegexOptions.IgnoreCase);
    private static readonly Regex GreetWords = new(@"^\s*(hi|hello|hey)\b", RegexOptions.IgnoreCase);

    public static string RuleBasedAnswer(string question, string[] moves)
    {
        int n = moves.Length;
        string q = question ?? "";

        // Which move names appear in the question, in order
        var mentioned = moves
            .Select((name, index) => (index, pos: FindMove(q, name)))
            .Where(m => m.pos >= 0)
            .OrderBy(m => m.pos)
            .ToList();

        // Two moves: "Does Paper beat Rock?"
        if (mentioned.Count >= 2)
        {
            int a = mentioned[0].index, b = mentioned[1].index;
            Outcome result = Rules.Play(n, a, b);
            string fact = result == Outcome.Win ? $"{moves[a]} beats {moves[b]}." : $"{moves[b]} beats {moves[a]}.";
            bool asksLose = LoseWords.IsMatch(q);
            bool yes = asksLose ? result == Outcome.Lose : result == Outcome.Win;
            return $"{(yes ? "Yes" : "No")} — {fact}";
        }

        // One move: "What beats Rock?" / "What does Rock beat?"
        if (mentioned.Count == 1)
        {
            var (m, pos) = mentioned[0];
            string name = moves[m];
            string beats = string.Join(", ", Rules.Beats(n, m).Select(i => moves[i]));
            string beatenBy = string.Join(", ", Rules.BeatenBy(n, m).Select(i => moves[i]));

            Match lose = LoseWords.Match(q);
            Match beat = BeatWords.Match(q);
            Match keyword = lose.Success && (!beat.Success || lose.Index < beat.Index) ? lose : beat;

            if (keyword.Success)
            {
                // keyword BEFORE the move ("what beats Rock")   -> who beats Rock
                // keyword AFTER the move  ("what does Rock beat") -> what Rock beats
                // "lose" flips the meaning
                bool keywordBeforeMove = keyword.Index < pos;
                bool isLose = keyword == lose;
                bool askWhatBeatsMove = keywordBeforeMove != isLose;
                return askWhatBeatsMove
                    ? $"{name} is beaten by: {beatenBy}. Pick one of these to win against {name}."
                    : $"{name} beats: {beats}.";
            }
            return $"{name} beats: {beats}. {name} loses to: {beatenBy}.";
        }

        if (FairWords.IsMatch(q))
            return "The computer picks its move before you and shows HMAC-SHA256(secret key, its move) in advance. " +
                   "After you play, it reveals the move and key. Press \"Verify\" (or use any online HMAC-SHA256 tool: " +
                   "key as hex, move name as message) — if the HMAC matches, the computer didn't change its move.";

        if (StrategyWords.IsMatch(q))
            return $"All {n} moves are equally strong: each beats {n / 2} and loses to {n / 2}. " +
                   $"The computer plays randomly, so any move wins {n / 2}/{n}, loses {n / 2}/{n} and draws 1/{n} of the time. " +
                   "The best strategy is to play randomly too — nothing beats a fair random opponent long-term.";

        if (ListWords.IsMatch(q))
            return $"The current moves are: {string.Join(", ", moves)}. You can change them in Settings.";

        if (RulesWords.IsMatch(q))
            return $"Imagine the {n} moves on a circle in the Settings order. Each move beats the {n / 2} moves before it " +
                   $"(wrapping around) and loses to the {n / 2} after it; same move = draw. Example: {moves[1]} beats {moves[0]}.";

        if (GreetWords.IsMatch(q))
            return $"Hi! Ask me \"What beats {moves[0]}?\", \"Does {moves[1]} beat {moves[0]}?\" or \"What is the best strategy?\"";

        return $"I didn't find a move name in your question. The moves are: {string.Join(", ", moves)}. " +
               $"Try \"What beats {moves[0]}?\" or \"What is the best strategy?\"";
    }

    // Finds a whole-word, case-insensitive match (also "rocks", "scissors")
    private static int FindMove(string text, string name)
    {
        var match = Regex.Match(text, $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(name)}(?:e?s)?(?![\p{{L}}\p{{N}}])", RegexOptions.IgnoreCase);
        return match.Success ? match.Index : -1;
    }
}