using System.Security.Cryptography;
using System.Text;

namespace VirtualEconomyIndex.Worker.Distribution.TelegramBot;

/// <summary>
/// The word Telegram sends with every update, so that nobody else can pretend to be it. It is made from the token, so the
/// owner has no second key to enter.
/// </summary>
public static class TelegramSecret
{
    public const string HeaderName = "X-Telegram-Bot-Api-Secret-Token";

    public static string Of(string botToken) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(botToken), "webhook"u8));

    public static bool IsValid(string botToken, string received) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Of(botToken)), Encoding.UTF8.GetBytes(received));
}
