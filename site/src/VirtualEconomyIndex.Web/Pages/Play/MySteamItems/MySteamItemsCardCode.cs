using System.Security.Cryptography;
using System.Text;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>
/// Writes a <see cref="MySteamItemsCard"/> into the address of the page that shows it, and reads it back. A signature keeps anybody
/// from putting a sum of their own under our name.
/// </summary>
public sealed class MySteamItemsCardCode(MySteamItemsLinkKey key)
{
    /// <summary>Longer than any code; an address beyond it is not looked at.</summary>
    private const int MaximumLength = 400;
    private const byte Version = 1;
    private const int SignatureBytes = 8;
    private const int BitsPerCharacter = 5;

    /// <summary>Small letters only: the site writes every path in small letters.</summary>
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyz234567";

    public string Write(MySteamItemsCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(Version);
            writer.Write7BitEncodedInt(card.Day.DayNumber);
            writer.Write7BitEncodedInt64((long)(card.Cash * 100m));
            WriteOptional(writer, card.ChangePercent);
            writer.Write7BitEncodedInt(card.BestKeep?.VariantIdentifier ?? 0);
            WriteOptional(writer, card.BestKeep?.ChangePercent);
            foreach (var item in card.Items)
            {
                writer.Write7BitEncodedInt(item.VariantIdentifier);
                writer.Write7BitEncodedInt(item.Quantity);
            }
        }

        var content = stream.ToArray();
        return Encode([.. content, .. Sign(content)]);
    }

    public MySteamItemsCard? Read(string? code)
    {
        if (code is not { Length: > 0 and <= MaximumLength } || Decode(code) is not { Length: > SignatureBytes } bytes
            || !CryptographicOperations.FixedTimeEquals(Sign(bytes[..^SignatureBytes]), bytes.AsSpan(bytes.Length - SignatureBytes))
            || bytes[0] != Version)
        {
            return null;
        }

        // The signature is ours, so the content is well formed.
        using var stream = new MemoryStream(bytes[1..^SignatureBytes]);
        using var reader = new BinaryReader(stream);
        var day = DateOnly.FromDayNumber(reader.Read7BitEncodedInt());
        var cash = reader.Read7BitEncodedInt64() / 100m;
        var change = ReadOptional(reader);
        var best = reader.Read7BitEncodedInt();
        var bestChange = ReadOptional(reader);
        var items = new List<MySteamItemsCardItem>();
        while (stream.Position < stream.Length)
        {
            items.Add(new MySteamItemsCardItem(reader.Read7BitEncodedInt(), reader.Read7BitEncodedInt()));
        }

        return new MySteamItemsCard(day, cash, change, items, bestChange is { } percent ? new MySteamItemsCardBest(best, percent) : null);
    }

    /// <summary>0 stands for null; a percentage is never below -100.</summary>
    private static void WriteOptional(BinaryWriter writer, int? percent) => writer.Write7BitEncodedInt(percent is { } known ? known + 101 : 0);

    private static int? ReadOptional(BinaryReader reader) => reader.Read7BitEncodedInt() is > 0 and var written ? written - 101 : null;

    private static string Encode(byte[] bytes)
    {
        var text = new StringBuilder((bytes.Length * 8 / BitsPerCharacter) + 1);
        var (buffer, bits) = (0, 0);
        foreach (var value in bytes)
        {
            buffer = ((buffer & 0xff) << 8) | value;
            for (bits += 8; bits >= BitsPerCharacter; bits -= BitsPerCharacter)
            {
                text.Append(Alphabet[(buffer >> (bits - BitsPerCharacter)) & 31]);
            }
        }

        return bits == 0 ? text.ToString() : text.Append(Alphabet[(buffer << (BitsPerCharacter - bits)) & 31]).ToString();
    }

    private static byte[]? Decode(string text)
    {
        var bytes = new List<byte>(text.Length * BitsPerCharacter / 8);
        var (buffer, bits) = (0, 0);
        foreach (var character in text)
        {
            var value = Alphabet.IndexOf(character, StringComparison.Ordinal);
            if (value < 0)
            {
                return null;
            }

            buffer = ((buffer & 0xff) << BitsPerCharacter) | value;
            bits += BitsPerCharacter;
            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)(buffer >> bits));
            }
        }

        return [.. bytes];
    }

    private byte[] Sign(byte[] content) => HMACSHA256.HashData(key.Value, content)[..SignatureBytes];
}
