// backend/TheBlock.Api/Services/IAnthropicService.cs
using TheBlock.Api.Models;

namespace TheBlock.Api.Services;

public interface IAnthropicService
{
    Task<BotBidDecision?> EvaluateBidAsync(Vehicle vehicle);
}

public record BotBidDecision(bool ShouldBid, decimal Amount, string Reasoning);
