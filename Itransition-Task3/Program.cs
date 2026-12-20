using System.Numerics;

var builder = WebApplication.CreateBuilder(args);

// Render tells the app which port to use through the PORT variable
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var app = builder.Build();

// CHANGE THIS to your own email with symbols replaced by "_"
const string EmailPath = "/tamima_naznin_chy_gmail_com";

app.MapGet(EmailPath, (HttpRequest req) =>
{
    string? x = req.Query["x"].Count == 1 ? req.Query["x"][0] : null;
    string? y = req.Query["y"].Count == 1 ? req.Query["y"][0] : null;

    if (!TryNatural(x, out var a) || !TryNatural(y, out var b))
        return Results.Text("NaN", "text/plain");

    var lcm = a / BigInteger.GreatestCommonDivisor(a, b) * b;
    return Results.Text(lcm.ToString(), "text/plain");
});

app.Run();

// Natural number = only digits 0-9, and greater than 0
static bool TryNatural(string? s, out BigInteger value)
{
    value = BigInteger.Zero;
    if (string.IsNullOrEmpty(s) || !s.All(char.IsAsciiDigit)) return false;
    value = BigInteger.Parse(s);
    return value > 0;
}