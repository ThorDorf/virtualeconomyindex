using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Hosting;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>
/// The key that signs shared links. It is made on first use and kept beside the data protection keys, which stay across publishes, so
/// that old links keep working.
/// </summary>
public sealed partial class MySteamItemsLinkKey(IOptions<DataProtectionHostOptions> options, IHostEnvironment environment, ILogger<MySteamItemsLinkKey> logger)
{
    private const string FileName = "my-steam-items-links.key";
    private const int KeyBytes = 32;

    private readonly Lock gate = new();
    private byte[]? value;

    public byte[] Value
    {
        get
        {
            lock (gate)
            {
                return value ??= ReadOrCreate();
            }
        }
    }

    private byte[] ReadOrCreate()
    {
        var made = RandomNumberGenerator.GetBytes(KeyBytes);
        try
        {
            var path = Path.Combine(Path.GetFullPath(options.Value.KeysDirectory, environment.ContentRootPath), FileName);
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);

                // Written whole under another name first: a second process never reads half a key.
                var draft = path + "." + Guid.NewGuid().ToString("N");
                File.WriteAllBytes(draft, made);
                try
                {
                    File.Move(draft, path, overwrite: false);
                }
                catch (IOException) when (File.Exists(path))
                {
                    File.Delete(draft);
                }
            }

            return File.ReadAllBytes(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogNotKept(exception);
            return made;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The key of the shared Steam items links cannot be kept: links stop working at the next restart.")]
    private partial void LogNotKept(Exception exception);
}
