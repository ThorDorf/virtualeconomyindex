namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>The example answers on the page. A test reads each one as the real answer type, so an answer cannot change without its example.</summary>
public static class FreeDataExamples
{
    public const string Item = """
        {
          "data": {
            "slug": "ak-47-redline",
            "name": "AK-47 | Redline",
            "pageAddress": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/",
            "variants": [
              {
                "slug": "field-tested",
                "name": "Field-Tested",
                "referencePrice": {
                  "amount": 31.65,
                  "calculatedAtUtc": "2026-12-22T19:00:00Z",
                  "isCurrent": true,
                  "marketplaceCount": 4
                }
              }
            ]
          },
          "meta": {
            "generatedAtUtc": "2026-12-22T19:12:40Z",
            "currencyCode": "USD",
            "attribution": "Data: virtualeconomyindex.com"
          }
        }
        """;

    public const string Prices = """
        {
          "data": {
            "AK-47 | Redline (Field-Tested)": {
              "amount": 31.65,
              "calculatedAtUtc": "2026-12-22T19:00:00Z",
              "marketplaceCount": 4
            },
            "Kilowatt Case": {
              "amount": 0.31,
              "calculatedAtUtc": "2026-12-22T19:00:00Z",
              "marketplaceCount": 5
            }
          },
          "meta": {
            "generatedAtUtc": "2026-12-22T19:12:40Z",
            "attribution": "Data: virtualeconomyindex.com",
            "currencyCode": "USD",
            "totalCount": 2
          }
        }
        """;

    public const string ItemHistory = """
        {
          "data": {
            "itemSlug": "ak-47-redline",
            "variantSlug": "field-tested",
            "pageAddress": "https://virtualeconomyindex.com/cs2/items/ak-47-redline/",
            "from": "2026-12-20",
            "to": "2026-12-21",
            "closes": [
              { "date": "2026-12-20", "close": 31.34 },
              { "date": "2026-12-21", "close": 31.69 }
            ]
          },
          "meta": {
            "generatedAtUtc": "2026-12-22T19:12:40Z",
            "currencyCode": "USD",
            "attribution": "Data: virtualeconomyindex.com"
          }
        }
        """;

    public const string IndexValues = """
        {
          "data": {
            "indexSlug": "cs2-100",
            "pageAddress": "https://virtualeconomyindex.com/indexes/cs2-100/",
            "from": "2026-12-20",
            "to": "2026-12-21",
            "closes": [
              { "date": "2026-12-20", "close": 1037.82, "open": 1037.24, "high": 1037.82, "low": 1037.24 },
              { "date": "2026-12-21", "close": 1038.11, "open": 1037.82, "high": 1038.11, "low": 1037.82 }
            ]
          },
          "meta": {
            "generatedAtUtc": "2026-12-22T19:12:40Z",
            "attribution": "Data: virtualeconomyindex.com"
          }
        }
        """;
}
