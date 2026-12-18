
using System.Globalization;
using System.Numerics;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.MapGet("/app/tamima_naznin_chy_gmail_com", (string? x, string? y) =>
{
    // Validate x and y
    if (!BigInteger.TryParse(x, NumberStyles.None,
            CultureInfo.InvariantCulture, out BigInteger numX) ||
        !BigInteger.TryParse(y, NumberStyles.None,
            CultureInfo.InvariantCulture, out BigInteger numY) ||
        numX <= 0 || numY <= 0)
    {
        return Results.Text("NaN", "text/plain");
    }

    // Calculate GCD
    BigInteger a = numX;
    BigInteger b = numY;

    while (b != 0)
    {
        BigInteger remainder = a % b;
        a = b;
        b = remainder;
    }

    BigInteger gcd = a;

    // Calculate LCM
    BigInteger lcm = (numX / gcd) * numY;

    // Return plain text
    return Results.Text(
        lcm.ToString(CultureInfo.InvariantCulture),
        "text/plain");
});

app.Run();
