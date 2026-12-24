namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>
/// The programs on the documentation and key pages, each complete and without anything to install. They print a refusal
/// as it came: the usual first mistake is the key, and while a version is published the answer is a page and not JSON.
/// </summary>
public static class FreeDataExamples
{
    public const string KeyPlaceholder = "YOUR_KEY";

    /// <summary>The same small program in each language: every price of Counter-Strike 2, and one of them printed.</summary>
    public static IReadOnlyList<CodeExample> Programs(string baseAddress, string key) =>
    [
        new("python", "Python", "PythonNote", Python(baseAddress, key)),
        new("javascript", "JavaScript", "JavaScriptNote", JavaScript(baseAddress, key)),
        new("c-sharp", "C#", "CSharpNote", CSharp(baseAddress, key)),
        new("google-sheets", "Google Sheets", "GoogleSheetsNote", GoogleSheets(baseAddress, key)),
    ];

    /// <summary>A page of one's own with a few prices, which links to ours. It needs no key: each visitor asks from an address of their own.</summary>
    public static CodeExample PriceBoard(string baseAddress, string publicOrigin) => new("price-board", "board.html", "BoardNote", $$"""
        <!doctype html>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width">
        <title>My price board</title>
        <style>
          body { max-width: 34rem; margin: 10vh auto; padding: 0 1rem; font: 1.25rem system-ui; }
          main a { display: flex; justify-content: space-between; gap: 1rem; padding: 1.25rem 0; border-bottom: 1px solid #ddd; color: inherit; text-decoration: none; }
          footer { margin-top: 2rem; font-size: 0.875rem; }
        </style>
        <h1>My price board</h1>
        <main></main>
        <footer>Data: <a href="{{publicOrigin}}/">{{new Uri(publicOrigin).Host}}</a></footer>
        <script type="module">
          const board = [
            ["ak-47-redline", "field-tested"],
            ["awp-asiimov", "battle-scarred"],
            ["kilowatt-case", "standard"],
          ];
          for (const [item, variant] of board) {
            const row = document.querySelector("main").appendChild(document.createElement("a"));
            const response = await fetch(`{{baseAddress}}/games/cs2/items/${item}`);
            if (!response.ok) { row.textContent = await response.text(); continue; }

            const { data } = await response.json();
            const price = data.variants.find(version => version.slug === variant)?.referencePrice;
            row.href = data.pageAddress;
            row.innerHTML = `<span>${data.name}</span><b>${price ? "$" + price.amount.toFixed(2) : "No price"}</b>`;
          }
        </script>
        """, FreeDataExampleFiles.BoardPath, OpensInBrowser: true);

    /// <summary>
    /// A Discord message with a few prices and how far each moved since the last run. Without a webhook it prints the message,
    /// so it can be tried at once. It names itself because Discord refuses the name Python sends by default.
    /// </summary>
    public static CodeExample DiscordMessage(string baseAddress, string publicOrigin) => new("discord-message", "discord.py", "DiscordNote", $$"""
        import json
        from pathlib import Path
        from urllib.error import HTTPError
        from urllib.request import Request, urlopen

        WEBHOOK = ""  # Discord: channel settings, Integrations, Webhooks, Copy Webhook URL
        ITEMS = [
            ("ak-47-redline", "field-tested"),
            ("awp-asiimov", "battle-scarred"),
            ("kilowatt-case", "standard"),
        ]


        def call(address, message=None):
            headers = {"Content-Type": "application/json", "User-Agent": "price-message/1.0"}
            body = json.dumps(message).encode() if message else None
            try:
                return urlopen(Request(address, body, headers)).read()
            except HTTPError as problem:
                raise SystemExit(problem.read().decode())


        memory = Path(__file__).with_name("last-prices.json")
        last = json.loads(memory.read_text()) if memory.exists() else {}
        lines = []
        for item, variant in ITEMS:
            data = json.loads(call(f"{{baseAddress}}/games/cs2/items/{item}"))["data"]
            version = next((each for each in data["variants"] if each["slug"] == variant), None)
            if not version or not version["referencePrice"]:
                lines.append(f"{data['name']}: no price for {variant}")
                continue

            price = version["referencePrice"]["amount"]
            name = data["name"] if variant == "standard" else f"{data['name']} ({version['name']})"
            line = f"[{name}]({data['pageAddress']}) **${price:,.2f}**"
            change = round(price - last.get(f"{item}/{variant}", price), 2)
            lines.append(f"{line} ({change:+,.2f})" if change else line)
            last[f"{item}/{variant}"] = price

        text = "\n".join(lines)
        if WEBHOOK:
            footer = {"text": "Prices: {{new Uri(publicOrigin).Host}}"}
            call(WEBHOOK, {"embeds": [{"title": "CS2 prices", "description": text, "footer": footer}]})
        else:
            print(text)
        memory.write_text(json.dumps(last))
        """, FreeDataExampleFiles.DiscordPath);

    private static string Python(string baseAddress, string key) => $$"""
        import json
        from urllib.error import HTTPError
        from urllib.request import Request, urlopen

        request = Request("{{baseAddress}}/games/cs2/prices")
        request.add_header("Authorization", "Bearer {{key}}")
        try:
            prices = json.load(urlopen(request))["data"]
        except HTTPError as problem:
            raise SystemExit(problem.read().decode())

        print(prices["AK-47 | Redline (Field-Tested)"]["amount"])
        """;

    private static string JavaScript(string baseAddress, string key) => $$"""
        const response = await fetch("{{baseAddress}}/games/cs2/prices", {
          headers: { Authorization: "Bearer {{key}}" }
        });
        if (!response.ok) throw new Error(await response.text());

        const { data: prices } = await response.json();
        console.log(prices["AK-47 | Redline (Field-Tested)"].amount);
        """;

    private static string CSharp(string baseAddress, string key) => $$"""
        using System.Text.Json;

        using var client = new HttpClient();
        client.DefaultRequestHeaders.Add("Authorization", "Bearer {{key}}");
        using var response = await client.GetAsync("{{baseAddress}}/games/cs2/prices");
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine(text);
            return;
        }

        using var answer = JsonDocument.Parse(text);
        var prices = answer.RootElement.GetProperty("data");
        Console.WriteLine(prices.GetProperty("AK-47 | Redline (Field-Tested)").GetProperty("amount"));
        """;

    private static string GoogleSheets(string baseAddress, string key) => $$"""
        function ITEMPRICES(names) {
          const response = UrlFetchApp.fetch("{{baseAddress}}/games/cs2/prices", {
            headers: { Authorization: "Bearer {{key}}" }
          });
          const prices = JSON.parse(response.getContentText()).data;
          return [names].flat(2).map(name => [prices[name]?.amount ?? ""]);
        }
        """;
}
