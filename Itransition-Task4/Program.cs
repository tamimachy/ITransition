using RpsGame.Game;

var builder = WebApplication.CreateBuilder(args);

// Render gives the port in the PORT variable
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port)) builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<RoundStore>();
builder.Services.AddHttpClient<HelpBot>();

var app = builder.Build();

app.UseDefaultFiles();   // "/" shows wwwroot/index.html
app.UseStaticFiles();    // serves files from wwwroot

// Random names for new moves
app.MapGet("/api/names", (int? count, string[]? exclude) =>
    Results.Ok(NameGenerator.Generate(count ?? 1, exclude)));

// 1) Computer picks its move and returns ONLY the HMAC
app.MapPost("/api/rounds", (StartRequest req, RoundStore store) =>
{
    if (!MoveSet.TryValidate(req.Moves, out var moves, out var error))
        return Results.BadRequest(new { error });

    var (id, round) = store.Start(moves);
    return Results.Ok(new { roundId = id, hmac = round.Hmac });
});

// 2) Player picks: reveal computer move + key + result
app.MapPost("/api/rounds/{id:guid}/play", (Guid id, PlayRequest req, RoundStore store) =>
{
    var round = store.Take(id);
    if (round is null) return Results.NotFound(new { error = "Round not found or already played." });
    if (req.Move < 0 || req.Move >= round.Moves.Length) return Results.BadRequest(new { error = "Unknown move." });

    var outcome = Rules.Play(round.Moves.Length, req.Move, round.ComputerMove);
    return Results.Ok(new
    {
        playerMove = round.Moves[req.Move],
        computerMove = round.Moves[round.ComputerMove],
        computerMoveIndex = round.ComputerMove,
        result = outcome.ToString().ToLowerInvariant(),   // "win", "lose" or "draw"
        key = FairPlay.ToHex(round.Key),
        hmac = round.Hmac
    });
});

// Help bot
app.MapPost("/api/help", async (HelpRequest req, HelpBot bot, CancellationToken ct) =>
{
    if (!MoveSet.TryValidate(req.Moves, out var moves, out var error))
        return Results.BadRequest(new { error });
    var question = (req.Question ?? "").Trim();
    if (question.Length == 0) return Results.BadRequest(new { error = "Ask me something!" });
    if (question.Length > 500) question = question[..500];

    var (answer, source) = await bot.AnswerAsync(question, moves, ct);
    return Results.Ok(new { answer, source });
});

app.Run();

record StartRequest(string[]? Moves);
record PlayRequest(int Move);
record HelpRequest(string? Question, string[]? Moves);