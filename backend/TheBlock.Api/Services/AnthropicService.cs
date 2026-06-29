// backend/TheBlock.Api/Services/AnthropicService.cs
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TheBlock.Api.Models;

namespace TheBlock.Api.Services;

public class AnthropicService(HttpClient http, IConfiguration config, ILogger<AnthropicService> logger)
    : IAnthropicService
{
    private readonly string? _apiKey =
        config["ANTHROPIC_API_KEY"] ?? Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
    private readonly string _model = config["Anthropic:Model"] ?? "claude-haiku-4-5";

    public async Task<BotBidDecision?> EvaluateBidAsync(Vehicle vehicle)
    {
        if (string.IsNullOrEmpty(_apiKey)) return null;

        var prompt = $$"""
            You are a vehicle auction bot deciding whether to bid on this vehicle.

            Vehicle: {{vehicle.Year}} {{vehicle.Make}} {{vehicle.Model}} {{vehicle.Trim}}
            Odometer: {{vehicle.OdometerKm}}km | Condition Grade: {{vehicle.ConditionGrade}}/5
            Condition notes: {{vehicle.ConditionReport}}
            Title status: {{vehicle.TitleStatus}}
            Location: {{vehicle.City}}, {{vehicle.Province}}

            Auction state:
            - Current bid: ${{vehicle.CurrentBidAmount}}
            - Starting bid: ${{vehicle.StartingBid}}
            - Reserve price: {{(vehicle.ReservePrice.HasValue ? "$" + vehicle.ReservePrice : "none")}}
            - Buy-now price: {{(vehicle.BuyNowPrice.HasValue ? "$" + vehicle.BuyNowPrice : "none")}}
            - Number of bids so far: {{vehicle.BidCount}}

            Should you bid? Bots bid when current price is below 80% of estimated market value.
            Increment by $100-$2000 depending on vehicle price tier.

            Respond ONLY with valid JSON:
            { "shouldBid": boolean, "amount": number, "reasoning": string }
            If shouldBid is false, amount should be 0.
            """;

        var body = new
        {
            model = _model,
            max_tokens = 256,
            messages = new[] { new { role = "user", content = prompt } }
        };

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages");
            request.Headers.Add("x-api-key", _apiKey);
            request.Headers.Add("anthropic-version", "2023-06-01");
            request.Content = JsonContent.Create(body);

            var response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Anthropic API returned {Status}", response.StatusCode);
                return null;
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var text = doc.RootElement
                .GetProperty("content")[0]
                .GetProperty("text")
                .GetString();

            return text is null ? null : ParseDecision(text);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Haiku call failed for vehicle {Id}", vehicle.Id);
            return null;
        }
    }

    private static BotBidDecision? ParseDecision(string text)
    {
        try
        {
            var start = text.IndexOf("{");
            var end = text.LastIndexOf("}");
            if (start == -1 || end == -1) return null;

            using var doc = JsonDocument.Parse(text[start..(end + 1)]);
            var root = doc.RootElement;
            return new BotBidDecision(
                root.GetProperty("shouldBid").GetBoolean(),
                root.GetProperty("amount").GetDecimal(),
                root.GetProperty("reasoning").GetString() ?? "");
        }
        catch { return null; }
    }
}

