# Grula Pricing Intelligence Platform SDK for .NET

[![NuGet](https://img.shields.io/nuget/v/Grula.PricingIntelligencePlatform.Sdk.svg)](https://www.nuget.org/packages/Grula.PricingIntelligencePlatform.Sdk/)
[![Build Status](https://github.com/The-Grula/pricing-intelligence-platform-sdk-dotnet/workflows/Build%20&%20Publish/badge.svg)](https://github.com/The-Grula/pricing-intelligence-platform-sdk-dotnet/actions)

A .NET SDK for the [Grula Pricing Intelligence Platform](https://grula.net/en) API, providing easy access to pricing policies, drivers, and price calculations.

## Features

- **Price Calculations**: Get prices based on price drivers and currency
- **Price Tests**: Compare agreed prices with live prices, or with those of a price release
- **Sales Checks**: Send order and invoice lines, and find prices that differ from the agreed ones
- **Rebates**: See what customers get back after a period, such as an annual rebate, and settle it
- **Strongly Typed**: Generated from OpenAPI specification for type safety
- **Async/Await Support**: Full async support for all operations
- **Authentication**: Built-in support for Bearer token authentication

## Installation

Install the package via NuGet Package Manager:

```bash
dotnet add package Grula.PricingIntelligencePlatform.Sdk
```

Or via Package Manager Console:

```powershell
Install-Package Grula.PricingIntelligencePlatform.Sdk
```

## Quick Start

### Setup with Dependency Injection (Recommended)

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net.Http.Headers;
using Grula.PricingIntelligencePlatform.Sdk;

// In Program.cs or Startup.cs
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHttpClient("GrulaApi", client =>
{
    client.BaseAddress = new Uri("https://api.grula.net");
    client.DefaultRequestHeaders.Authorization = 
        new AuthenticationHeaderValue("Bearer", builder.Configuration["GrulaApi:ApiKey"]);
    client.DefaultRequestHeaders.Add("X-Organization-Id", builder.Configuration["GrulaApi:OrganizationId"]);
})
.AddTypedClient((httpClient, serviceProvider) =>
{
    return new GrulaApiClient(httpClient);
});

var host = builder.Build();
```

### Using the Client in a Service

```csharp
public class PricingService
{
    private readonly GrulaApiClient _grulaClient;

    public PricingService(GrulaApiClient grulaClient)
    {
        _grulaClient = grulaClient;
    }

    public async Task<decimal> GetProductPriceAsync(string product, string region, string currency = "USD")
    {
        var priceQuery = new GetPriceByPriceDriversQuery
        {
            EnvironmentId = Guid.Parse("your-environment-id"),
            CurrencyThreeLetterCode = currency,
            PricingDate = DateTime.UtcNow,
            PriceDrivers = new[]
            {
                new PriceDriver { Name = "Product", Value = product },
                new PriceDriver { Name = "Region", Value = region }
            }
        };

        var price = await _grulaClient.GetPriceByPriceDriversAsync(priceQuery);
        return (decimal)price.Amount.Amount;
    }

    public async Task<List<decimal>> GetMultiplePricesAsync(List<(string product, string region, string currency)> requests)
    {
        var pricesQuery = new GetPricesByPriceDriversQuery
        {
            EnvironmentId = Guid.Parse("your-environment-id"),
            PriceRequests = requests.Select(r => new PriceRequest
            {
                CurrencyThreeLetterCode = r.currency,
                PricingDate = DateTime.UtcNow,
                PriceDrivers = new[]
                {
                    new PriceDriver { Name = "Product", Value = r.product },
                    new PriceDriver { Name = "Region", Value = r.region }
                }
            }).ToArray()
        };

        var prices = await _grulaClient.GetPricesByPriceDriversAsync(pricesQuery);
        return prices.Select(p => (decimal)p.Amount.Amount).ToList();
    }
}
```

### Upgrading from 1.0.8

Version 1.0.9 adds rebates. It also fixes `GetMyMembershipAsync`, which fails in 1.0.8 for Editors, Managers and Administrators as soon as the API knows the permissions for rebates. Nothing was removed or renamed.

### Upgrading from 1.0.7

Version 1.0.8 adds sales checks. It also fixes `GetMyMembershipAsync`, which fails in older versions for Editors, Managers and Administrators, because those versions don't know the permissions `SendSalesLines` and `DecideDiscrepancyCases`. Nothing was removed or renamed.

### Upgrading from 1.0.5

Version 1.0.6 adds price tests. It also fixes `GetMyMembershipAsync`, which fails in 1.0.5 for Managers and Administrators, because that version doesn't know the permission `ChangePriceTests`. Nothing was removed or renamed.

### Upgrading from 1.0.3

The results of the list methods have new type names. For example, `GetDriversAsync` now returns `IPagedOfDriverReadModel` instead of `DriverReadModelIPaged`. Their properties are the same.

### Webhooks: knowing when cached prices changed

If you cache prices, register a webhook endpoint (`POST /api/v1/webhook-endpoints`) and Grula will tell you when the prices may have changed. The notification never contains prices; drop what you cached and look prices up again. Every price lookup response also carries `pricingVersion`, so you can compare it with the highest version you have seen.

```csharp
using Grula.PricingIntelligencePlatform.Sdk.Webhooks;

app.MapPost("/hooks/grula", async (HttpRequest request) =>
{
    var body = await new StreamReader(request.Body).ReadToEndAsync();

    PricingChangedNotification notification;
    try
    {
        notification = WebhookSignatureVerifier.Parse(
            secret: config["Grula:WebhookSecret"]!,                       // whsec_..., shown once when you register or rotate
            timestampHeader: request.Headers[WebhookSignatureVerifier.TimestampHeader],
            signatureHeader: request.Headers[WebhookSignatureVerifier.SignatureHeader],
            body: body);                                                  // the raw body, not re-serialized
    }
    catch (WebhookVerificationException)
    {
        return Results.Unauthorized();
    }

    // At least once and unordered: ignore ids you've handled and keep the highest version.
    if (!notification.IsTest && notification.PricingVersion > cache.Version)
    {
        cache.Clear(notification.EnvironmentId);
        cache.Version = notification.PricingVersion;
    }

    return Results.Ok();
});
```

Answer with a 2xx within 10 seconds. A cached price is only good for the Pricing Date it was looked up for.

### Get Price by Drivers

```csharp
var priceQuery = new GetPriceByPriceDriversQuery
{
    EnvironmentId = Guid.Parse("your-environment-id"),
    CurrencyThreeLetterCode = "USD",
    PricingDate = DateTime.UtcNow,
    PriceDrivers = new[]
    {
        new PriceDriver { Name = "Product", Value = "Premium" },
        new PriceDriver { Name = "Region", Value = "US-East" }
    }
};

var price = await client.GetPriceByPriceDriversAsync(priceQuery);
Console.WriteLine($"Price: {price.Amount.Amount} {price.Amount.CurrencyThreeLetterCode}");
```

### Get Multiple Prices (Batch Request)

```csharp
var pricesQuery = new GetPricesByPriceDriversQuery
{
    EnvironmentId = Guid.Parse("your-environment-id"),
    PriceRequests = new[]
    {
        new PriceRequest
        {
            CurrencyThreeLetterCode = "USD",
            PricingDate = DateTime.UtcNow,
            PriceDrivers = new[]
            {
                new PriceDriver { Name = "Product", Value = "Basic" },
                new PriceDriver { Name = "Region", Value = "US-West" }
            }
        },
        new PriceRequest
        {
            CurrencyThreeLetterCode = "EUR",
            PricingDate = DateTime.UtcNow,
            PriceDrivers = new[]
            {
                new PriceDriver { Name = "Product", Value = "Premium" },
                new PriceDriver { Name = "Region", Value = "EU-Central" }
            }
        }
    }
};

var prices = await client.GetPricesByPriceDriversAsync(pricesQuery);
foreach (var price in prices)
{
    Console.WriteLine($"Price: {price.Amount.Amount} {price.Amount.CurrencyThreeLetterCode}");
}
```

### Price Tests

A price test records a lookup and the net unit price it must return. A price release that changes such a price can't be approved until the difference is fixed or accepted. Price tests have to be switched on for your organization; until then the calls answer `404`.

```csharp
// Run all price tests against the live prices of this moment
var live = await client.GetPriceTestsAsync(environmentId);
foreach (var test in live.Items.Where(test => test.Status == PriceTestStatus.Failed))
{
    Console.WriteLine($"{test.Reason}: expected {test.ExpectedNetPrice}, got {test.CurrentNetPrice}");
}

// Run them against a price release before you submit it
var release = await client.GetPriceReleaseTestsAsync(releaseId, environmentId);
Console.WriteLine($"{release.OpenCount} price tests need a decision");

// Add one. The key makes the request safe to repeat.
await client.CreatePriceTestAsync(Guid.NewGuid().ToString(), new CreatePriceTestRequest
{
    EnvironmentId = environmentId,
    PriceDrivers = [new PriceDriver { Name = "Product", Value = "Premium" }],
    CurrencyThreeLetterCode = "EUR",
    Reason = "Contract 2027",
    ExpectedPrices = [new ExpectedPriceTerms { ValidFrom = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), NetPrice = 95.50 }]
});
```

### Sales Checks

Sales checks compare the price of each order and invoice line with the price agreed for that customer on that day. Differences become discrepancy cases, which people decide in Grula. Sales checks have to be switched on for your organization; until then the calls answer `404`. Sending lines needs the token of an Editor, Manager or Administrator.

```csharp
// Send the lines of a confirmed shop order. Sending the same line again replaces it.
await client.SendSalesLinesAsync(new SendSalesLinesCommand
{
    EnvironmentId = environmentId,
    Step = SalesStep.ShopOrder,
    Lines =
    [
        new SalesLineInput
        {
            Document = "WEB-1001",
            Line = "1",
            Customer = "C-4711",                 // a number, not the name of a person
            Product = "Premium",
            DocumentDate = new DateTimeOffset(2027, 1, 15, 0, 0, 0, TimeSpan.Zero),
            Quantity = 10,
            CurrencyThreeLetterCode = "EUR",
            NetPrice = 92.50,                    // for one unit, after discounts and without tax
            Drivers =
            [
                new DriverValue { Name = "Product", Value = "Premium" },
                new DriverValue { Name = "Region", Value = "" }   // empty: it has none. Left out: unknown
            ]
        }
    ],
    CompleteDocuments = ["WEB-1001"]             // no other lines than these; withdraws removed ones
});

// A few minutes later: the largest differences first
var cases = await client.GetDiscrepancyCasesAsync(environmentId, CaseStatus.Undecided, null, null, null, null, 1, 50);
foreach (var item in cases.Items)
{
    Console.WriteLine($"{item.Customer}, {item.Product}: {item.BelowAmount} {item.CurrencyThreeLetterCode} charged too little");
}
```

### Rebates

A rebate is money that a customer gets back after a period, such as 3% of a year's turnover. It is never part of a looked-up price. Grula works it out from the invoice lines that you send for sales checks. Rebates have to be switched on for your organization, together with sales checks; until then the calls answer `404`.

```csharp
// 2% from a yearly turnover of 50,000 EUR, 3% from 100,000 EUR. Needs the token of a Manager or Administrator.
var agreementId = await client.CreateRebateAgreementAsync(Guid.NewGuid().ToString(), new CreateRebateAgreementRequest
{
    EnvironmentId = environmentId,
    Name = "Annual rebate 2027",
    CustomerName = "ACME GmbH",
    CustomerNumbers = ["C-4711"],                // the Customer of your invoice lines
    CurrencyThreeLetterCode = "EUR",
    StartDate = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
    PeriodLength = RebatePeriodLength.Year,      // always set it: C# would send Month
    Kind = RebateKind.Percentage,
    Calculation = TierCalculation.Whole,         // 3% of everything, not only of the part above 100,000
    Tiers = [new RebateTier { From = 50_000, Value = 2 }, new RebateTier { From = 100_000, Value = 3 }]
});

// What has the customer earned so far? A running period is not a forecast.
var agreement = await client.GetRebateAgreementAsync(agreementId, environmentId);
foreach (var period in agreement.Periods.Where(period => period.Result is not null))
{
    Console.WriteLine($"{period.From:d}: {period.Result.Amount} for a turnover of {period.Result.Turnover}, {period.Status}");
}
```

People approve a period in Grula once it is over. Grula pays nothing out: your accounting issues the credit note in the ERP. `RecordRebateCreditNoteAsync` then records its number.

### Basic Setup (Alternative)

```csharp
using System.Net.Http.Headers;
using Grula.PricingIntelligencePlatform.Sdk;

var httpClient = new HttpClient
{
    BaseAddress = new Uri("https://api.grula.net")
};

httpClient.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("Bearer", "your-api-key-here");
httpClient.DefaultRequestHeaders.Add("X-Organization-Id", "your-organization-id");

var client = new GrulaApiClient(httpClient);
```

## Configuration

### Organization Header

Send your organization's ID in the `X-Organization-Id` header. Set it once on the `HttpClient`, as in the examples above, and every call carries it.

The header is optional, and clients that don't send it keep working:

- A call that carries an `environmentId` (for example a price lookup) is routed by that environment, whatever the header says.
- Other calls, such as getting a pricing policy by its ID, use the header. Without it, the API uses the organization you belong to.
- If you belong to several organizations, send the header. Without it, the API may answer `400` and ask for it.

A call for an organization you are not a member of is answered with `403`.

### Base Address

The client calls the `BaseAddress` of the `HttpClient` you pass in. Without one, it calls `https://api.grula.net/`. Set `BaseAddress` before you create the client. `new GrulaApiClient(baseUrl, httpClient)` still works, and its `baseUrl` is used instead of `BaseAddress`.

### HttpClient Configuration

You can configure the HttpClient with additional settings:

```csharp
var httpClient = new HttpClient
{
    BaseAddress = new Uri("https://api.grula.net"),
    Timeout = TimeSpan.FromSeconds(30)
};

httpClient.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("Bearer", "your-api-key-here");

var client = new GrulaApiClient(httpClient);
```

### Dependency Injection

Register the client in your DI container:

```csharp
services.AddHttpClient("GrulaApi", client =>
{
    client.BaseAddress = new Uri("https://api.grula.net");
    client.DefaultRequestHeaders.Authorization = 
        new AuthenticationHeaderValue("Bearer", configuration["GrulaApi:ApiKey"]);
})
.AddTypedClient((httpClient, serviceProvider) =>
{
    return new GrulaApiClient(httpClient);
});
```

### Logging

The SDK supports logging through the HttpClient:

```csharp
services.AddHttpClient("GrulaApi", client =>
{
    client.BaseAddress = new Uri("https://api.grula.net");
    client.DefaultRequestHeaders.Authorization = 
        new AuthenticationHeaderValue("Bearer", configuration["GrulaApi:ApiKey"]);
})
.AddTypedClient((httpClient, serviceProvider) =>
{
    return new GrulaApiClient(httpClient);
})
.AddLogger(); // Add logging to the HttpClient
```

## Error Handling

The SDK throws exceptions for HTTP errors. Handle them appropriately:

```csharp
try
{
    var price = await client.GetPriceByPriceDriversAsync(priceQuery);
}
catch (ApiException ex)
{
    Console.WriteLine($"API Error: {ex.StatusCode} - {ex.Message}");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Network Error: {ex.Message}");
}
```

## Troubleshooting

### Common Issues

**InvalidOperationException: Multiple constructors accepting all given argument types have been found**

This error occurs when using the generic `AddHttpClient<GrulaApiClient>()` method. `GrulaApiClient` can be created with an `HttpClient`, or with a base URL and an `HttpClient`, and dependency injection can't choose between the two.

**Solution:** Use the factory-based registration pattern shown in the examples above:

```csharp
services.AddHttpClient("GrulaApi", client =>
{
    client.BaseAddress = new Uri("https://api.grula.net");
    client.DefaultRequestHeaders.Authorization = 
        new AuthenticationHeaderValue("Bearer", configuration["GrulaApi:ApiKey"]);
})
.AddTypedClient((httpClient, serviceProvider) =>
{
    return new GrulaApiClient(httpClient);
});
```

## API Reference

### Price Calculations
- `GetPriceByPriceDriversAsync()` - Get a single price
- `GetPricesByPriceDriversAsync()` - Get multiple prices (max 100 requests)

### Price Tests
- `GetPriceTestAvailabilityAsync()` - Check whether price tests are switched on
- `GetPriceTestsAsync()`, `GetPriceTestAsync()` - Run all price tests against live prices, or get one
- `CreatePriceTestAsync()`, `UpdatePriceTestAsync()`, `DeletePriceTestAsync()` - Set them up
- `ExportPriceTestsAsync()`, `PreviewPriceTestFileAsync()`, `ImportPriceTestsAsync()` - Work with a CSV file
- `GetPriceReleaseTestsAsync()` - Run them against a price release
- `AcceptPriceDifferencesAsync()`, `WithdrawAcceptanceAsync()` - Accept a difference in a price release, or take that back

### Sales Checks
- `GetSalesCheckAvailabilityAsync()` - Check whether sales checks are switched on
- `SendSalesLinesAsync()`, `UploadSalesLinesAsync()` - Send order and invoice lines, or a CSV file with them
- `GetSalesCheckOverviewAsync()`, `GetUncheckedSalesLinesAsync()` - See what was checked, and what couldn't be
- `GetDiscrepancyCasesAsync()`, `GetDiscrepancyCaseAsync()` - List the cases, or get one with its lines
- `GetPossibleCaseOwnersAsync()`, `ChangeDiscrepancyCaseOwnerAsync()` - Say who is to decide a case
- `DecideDiscrepancyCaseAsync()`, `DoNotPursueDiscrepancyCaseAsync()`, `MarkDiscrepancyCaseAsCorrectedAsync()`, `ReopenDiscrepancyCaseAsync()`, `CheckDiscrepancyCaseAgainAsync()` - Decide a case, or take that back
- `GetSalesCheckSettingsAsync()`, `ChangeSalesCheckSettingsAsync()` - The smallest amount that the daily summary announces

### Rebates
- `GetRebateAvailabilityAsync()` - Check whether rebates are switched on
- `GetRebateOverviewAsync()` - The amounts that are running, ready to settle, and approved but not credited yet
- `GetRebateAgreementsAsync()`, `GetRebateAgreementAsync()` - List the agreements, or get one with its periods
- `CreateRebateAgreementAsync()`, `ChangeRebateAgreementAsync()`, `DeleteRebateAgreementAsync()` - Set them up
- `ExportRebatePurchasesAsync()` - The invoice lines that count in a period, as a CSV file
- `ApproveRebateSettlementAsync()`, `WithdrawRebateSettlementAsync()` - Approve what a period has earned, or take that back
- `RecordRebateCreditNoteAsync()` - Record the number of the credit note from the ERP

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests if applicable
5. Submit a pull request

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Support

For support and questions:

- Create an issue on [GitHub](https://github.com/The-Grula/pricing-intelligence-platform-sdk-dotnet/issues)
- Read the [API documentation](https://grula.net/en/docs) or the [API reference](https://api.grula.net)
