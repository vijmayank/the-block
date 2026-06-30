// backend/TheBlock.Tests/Controllers/BidsControllerTests.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Moq;
using TheBlock.Api.Controllers;
using TheBlock.Api.Data;
using TheBlock.Api.DTOs;
using TheBlock.Api.Hubs;
using TheBlock.Api.Models;
using TheBlock.Api.Services;
using TheBlock.Tests.Services;
using Xunit;

namespace TheBlock.Tests.Controllers;

public class BidsControllerTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly Mock<IHubContext<BidHub>> _mockHub;
    private readonly BidsController _sut;

    public BidsControllerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        _context = new AppDbContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();

        _mockHub = new Mock<IHubContext<BidHub>>();
        var mockClients = new Mock<IHubClients>();
        var mockProxy = new Mock<IClientProxy>();
        _mockHub.Setup(h => h.Clients).Returns(mockClients.Object);
        mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockProxy.Object);

        var repo = new BidRepository(_context);
        var service = new BidService(repo, _mockHub.Object, new NullBotBiddingService());
        _sut = new BidsController(service);
    }

    private async Task<Vehicle> AddVehicle(string id, decimal currentBid = 5000, int bidCount = 2)
    {
        var v = new Vehicle
        {
            Id = id, Vin = id, Year = 2020, Make = "Toyota", Model = "Camry",
            CurrentBidAmount = currentBid, BidCount = bidCount,
            AuctionEnd = DateTime.UtcNow.AddDays(3)
        };
        _context.Vehicles.Add(v);
        await _context.SaveChangesAsync();
        return v;
    }

    [Fact]
    public async Task PlaceBid_ValidAmount_Returns201WithBidDto()
    {
        await AddVehicle("v1", currentBid: 5000);
        var req = new PlaceBidRequest { Amount = 5200, BidderName = "Alice" };

        var result = await _sut.PlaceBid("v1", req);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        var dto = Assert.IsType<BidDto>(created.Value);
        Assert.Equal(5200, dto.Amount);
        Assert.Equal("Alice", dto.BidderName);
    }

    [Fact]
    public async Task PlaceBid_ValidAmount_UpdatesVehicleCurrentBidAndCount()
    {
        await AddVehicle("v1", currentBid: 5000, bidCount: 2);
        var req = new PlaceBidRequest { Amount = 5200, BidderName = "Alice" };

        await _sut.PlaceBid("v1", req);

        var vehicle = await _context.Vehicles.FindAsync("v1");
        Assert.Equal(5200, vehicle!.CurrentBidAmount);
        Assert.Equal(3, vehicle.BidCount);
    }

    [Fact]
    public async Task PlaceBid_AmountEqualToCurrent_Returns400()
    {
        await AddVehicle("v1", currentBid: 5000);
        var req = new PlaceBidRequest { Amount = 5000, BidderName = "Alice" };

        var result = await _sut.PlaceBid("v1", req);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task PlaceBid_AmountLessThanCurrent_Returns400()
    {
        await AddVehicle("v1", currentBid: 5000);
        var req = new PlaceBidRequest { Amount = 4999, BidderName = "Alice" };

        var result = await _sut.PlaceBid("v1", req);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task PlaceBid_VehicleNotFound_Returns404()
    {
        var req = new PlaceBidRequest { Amount = 5000, BidderName = "Alice" };

        var result = await _sut.PlaceBid("missing", req);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task PlaceBid_BroadcastsViaSignalR()
    {
        await AddVehicle("v1", currentBid: 5000);
        var mockClients = new Mock<IHubClients>();
        var mockProxy = new Mock<IClientProxy>();
        _mockHub.Setup(h => h.Clients).Returns(mockClients.Object);
        mockClients.Setup(c => c.Group("vehicle-v1")).Returns(mockProxy.Object);

        await _sut.PlaceBid("v1", new PlaceBidRequest { Amount = 5200, BidderName = "Alice" });

        mockProxy.Verify(p => p.SendCoreAsync(
            "BidPlaced",
            It.IsAny<object[]>(),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetBids_ReturnsLast20NewestFirst()
    {
        await AddVehicle("v1");
        for (int i = 1; i <= 25; i++)
        {
            _context.Bids.Add(new Bid
            {
                VehicleId = "v1", Amount = 5000 + i * 100,
                BidderName = $"User{i}", PlacedAt = DateTime.UtcNow.AddMinutes(i)
            });
        }
        await _context.SaveChangesAsync();

        var result = await _sut.GetBids("v1");

        var ok = Assert.IsType<OkObjectResult>(result);
        var bids = Assert.IsType<List<BidDto>>(ok.Value);
        Assert.Equal(20, bids.Count);
        Assert.True(bids[0].PlacedAt > bids[1].PlacedAt); // newest first
    }

    public void Dispose()
    {
        _context.Database.CloseConnection();
        _context.Dispose();
    }
}
