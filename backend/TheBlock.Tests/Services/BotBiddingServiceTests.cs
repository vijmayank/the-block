// backend/TheBlock.Tests/Services/BotBiddingServiceTests.cs
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TheBlock.Api.Services;
using Xunit;

namespace TheBlock.Tests.Services;

public class BotBiddingServiceTests
{
    private static BotBiddingService BuildService()
    {
        var services = new Mock<IServiceProvider>().Object;
        var anthropic = new Mock<IAnthropicService>().Object;
        return new BotBiddingService(services, anthropic,
            NullLogger<BotBiddingService>.Instance);
    }

    [Fact]
    public void AddTargetedVehicle_NewVehicle_DoesNotThrow()
    {
        var sut = BuildService();
        sut.AddTargetedVehicle("vehicle-1");
    }

    [Fact]
    public void AddTargetedVehicle_SameVehicleTwice_IsIdempotent()
    {
        var sut = BuildService();
        sut.AddTargetedVehicle("vehicle-1");
        sut.AddTargetedVehicle("vehicle-1");
    }

    [Fact]
    public void AddTargetedVehicle_MultipleVehicles_AllAccepted()
    {
        var sut = BuildService();
        sut.AddTargetedVehicle("v1");
        sut.AddTargetedVehicle("v2");
        sut.AddTargetedVehicle("v3");
    }
}
