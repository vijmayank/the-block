// backend/TheBlock.Tests/Services/AnthropicServiceTests.cs
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TheBlock.Api.Models;
using TheBlock.Api.Services;
using Xunit;

namespace TheBlock.Tests.Services;

public class AnthropicServiceTests
{
    private static AnthropicService BuildService(string responseBody, HttpStatusCode status = HttpStatusCode.OK)
    {
        var handler = new MockHttpMessageHandler(status, responseBody);
        var http = new HttpClient(handler);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ANTHROPIC_API_KEY"] = "test-key",
                ["Anthropic:Model"] = "claude-haiku-4-5"
            })
            .Build();
        return new AnthropicService(http, config, NullLogger<AnthropicService>.Instance);
    }

    private static string AnthropicResponse(string content) => JsonSerializer.Serialize(new
    {
        content = new[] { new { type = "text", text = content } }
    });

    private static Vehicle TestVehicle() => new()
    {
        Id = "v1", Year = 2020, Make = "Toyota", Model = "Camry",
        CurrentBidAmount = 10000, StartingBid = 8000, ReservePrice = 15000m,
        ConditionGrade = 3.5m, OdometerKm = 80000, TitleStatus = "clean",
        BidCount = 3, City = "Toronto", Province = "Ontario"
    };

    [Fact]
    public async Task EvaluateBidAsync_ShouldBidTrue_ReturnsBotBidDecision()
    {
        var json = AnthropicResponse("""{ "shouldBid": true, "amount": 10500, "reasoning": "Good deal" }""");
        var sut = BuildService(json);

        var result = await sut.EvaluateBidAsync(TestVehicle());

        Assert.NotNull(result);
        Assert.True(result!.ShouldBid);
        Assert.Equal(10500m, result.Amount);
    }

    [Fact]
    public async Task EvaluateBidAsync_ShouldBidFalse_ReturnsFalseDecision()
    {
        var json = AnthropicResponse("""{ "shouldBid": false, "amount": 0, "reasoning": "Too expensive" }""");
        var sut = BuildService(json);

        var result = await sut.EvaluateBidAsync(TestVehicle());

        Assert.NotNull(result);
        Assert.False(result!.ShouldBid);
    }

    [Fact]
    public async Task EvaluateBidAsync_JsonInMarkdown_ParsesCorrectly()
    {
        var json = AnthropicResponse("Sure! Here is my decision:\n```json\n{ \"shouldBid\": true, \"amount\": 11000, \"reasoning\": \"test\" }\n```");
        var sut = BuildService(json);

        var result = await sut.EvaluateBidAsync(TestVehicle());

        Assert.NotNull(result);
        Assert.True(result!.ShouldBid);
        Assert.Equal(11000m, result.Amount);
    }

    [Fact]
    public async Task EvaluateBidAsync_ApiReturnsError_ReturnsNull()
    {
        var sut = BuildService("Internal Server Error", HttpStatusCode.InternalServerError);

        var result = await sut.EvaluateBidAsync(TestVehicle());

        Assert.Null(result);
    }

    [Fact]
    public async Task EvaluateBidAsync_NoApiKey_ReturnsNull()
    {
        var handler = new MockHttpMessageHandler(HttpStatusCode.OK, "");
        var http = new HttpClient(handler);
        var config = new ConfigurationBuilder().Build(); // no key
        var sut = new AnthropicService(http, config, NullLogger<AnthropicService>.Instance);

        var result = await sut.EvaluateBidAsync(TestVehicle());

        Assert.Null(result);
    }
}

public class MockHttpMessageHandler(HttpStatusCode status, string body) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
}

