using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Controllers;
using TheBlock.Api.Data;
using TheBlock.Api.DTOs;
using TheBlock.Api.Models;
using TheBlock.Api.Services;
using Xunit;

namespace TheBlock.Tests.Controllers;

public class VehiclesControllerTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly VehiclesController _sut;

    public VehiclesControllerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        _context = new AppDbContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();
        var repo = new VehicleRepository(_context);
        var service = new VehicleService(repo);
        _sut = new VehiclesController(service);
    }

    private Vehicle MakeVehicle(string id, string make = "Toyota", string bodyStyle = "Sedan",
        decimal currentBid = 10000, decimal grade = 3.5m, string title = "clean") => new()
    {
        Id = id, Vin = id, Year = 2020, Make = make, Model = "Camry",
        BodyStyle = bodyStyle, CurrentBidAmount = currentBid, ConditionGrade = grade,
        TitleStatus = title, AuctionEnd = DateTime.UtcNow.AddDays(3)
    };

    [Fact]
    public async Task GetVehicles_DefaultPage_Returns20Items()
    {
        _context.Vehicles.AddRange(
            Enumerable.Range(1, 25).Select(i => MakeVehicle($"id-{i}")));
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(new VehicleQueryParameters());

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        Assert.Equal(20, paged.Items.Count);
        Assert.Equal(25, paged.Total);
        Assert.Equal(1, paged.Page);
    }

    [Fact]
    public async Task GetVehicles_FilterByMake_ReturnsMatchingOnly()
    {
        _context.Vehicles.Add(MakeVehicle("t1", make: "Toyota"));
        _context.Vehicles.Add(MakeVehicle("h1", make: "Honda"));
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(new VehicleQueryParameters { Makes = ["Toyota"] });

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        Assert.Single(paged.Items);
        Assert.Equal("Toyota", paged.Items[0].Make);
    }

    [Fact]
    public async Task GetVehicles_SearchByModel_ReturnsMatchingOnly()
    {
        _context.Vehicles.Add(new Vehicle
        {
            Id = "c1", Vin = "c1", Year = 2020, Make = "Toyota", Model = "Camry",
            CurrentBidAmount = 10000, AuctionEnd = DateTime.UtcNow.AddDays(3)
        });
        _context.Vehicles.Add(new Vehicle
        {
            Id = "h1", Vin = "h1", Year = 2020, Make = "Honda", Model = "Civic",
            CurrentBidAmount = 8000, AuctionEnd = DateTime.UtcNow.AddDays(3)
        });
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(new VehicleQueryParameters { Search = "Camry" });

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        Assert.Single(paged.Items);
    }

    [Fact]
    public async Task GetVehicleById_ExistingId_ReturnsDetail()
    {
        _context.Vehicles.Add(MakeVehicle("v1"));
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicle("v1");

        var ok = Assert.IsType<OkObjectResult>(result);
        var detail = Assert.IsType<VehicleDetailDto>(ok.Value);
        Assert.Equal("v1", detail.Id);
    }

    [Fact]
    public async Task GetVehicleById_MissingId_Returns404()
    {
        var result = await _sut.GetVehicle("nonexistent");
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetVehicles_FilterByFuelType_ReturnsMatchingOnly()
    {
        _context.Vehicles.Add(new Vehicle
        {
            Id = "e1", Vin = "e1", Year = 2024, Make = "Tesla", Model = "Model 3",
            FuelType = "Electric", CurrentBidAmount = 40000m, ConditionGrade = 4m,
            TitleStatus = "clean", AuctionEnd = DateTime.UtcNow.AddDays(3)
        });
        _context.Vehicles.Add(new Vehicle
        {
            Id = "g1", Vin = "g1", Year = 2022, Make = "Toyota", Model = "Camry",
            FuelType = "Gasoline", CurrentBidAmount = 20000m, ConditionGrade = 3m,
            TitleStatus = "clean", AuctionEnd = DateTime.UtcNow.AddDays(3)
        });
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(new VehicleQueryParameters { FuelTypes = ["Electric"] });

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        Assert.Single(paged.Items);
        Assert.Equal("e1", paged.Items[0].Id);
    }

    [Fact]
    public async Task GetVehicles_FilterByProvince_ReturnsMatchingOnly()
    {
        _context.Vehicles.Add(new Vehicle
        {
            Id = "on1", Vin = "on1", Year = 2022, Make = "Honda", Model = "Civic",
            Province = "ON", CurrentBidAmount = 18000m, ConditionGrade = 3m,
            TitleStatus = "clean", AuctionEnd = DateTime.UtcNow.AddDays(3)
        });
        _context.Vehicles.Add(new Vehicle
        {
            Id = "bc1", Vin = "bc1", Year = 2021, Make = "Ford", Model = "F-150",
            Province = "BC", CurrentBidAmount = 35000m, ConditionGrade = 3.5m,
            TitleStatus = "clean", AuctionEnd = DateTime.UtcNow.AddDays(3)
        });
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(new VehicleQueryParameters { Provinces = ["ON"] });

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        Assert.Single(paged.Items);
        Assert.Equal("on1", paged.Items[0].Id);
    }

    [Fact]
    public async Task GetVehicles_DtoIncludesReservePriceAndImageCount()
    {
        _context.Vehicles.Add(new Vehicle
        {
            Id = "r1", Vin = "r1", Year = 2022, Make = "BMW", Model = "3 Series",
            CurrentBidAmount = 30000m, ReservePrice = 35000m, ConditionGrade = 4m,
            TitleStatus = "clean", AuctionEnd = DateTime.UtcNow.AddDays(3),
            ImageUrl = "https://example.com/img.jpg",
            PlaceholderImages = "[\"https://example.com/2.jpg\",\"https://example.com/3.jpg\"]"
        });
        await _context.SaveChangesAsync();

        var result = await _sut.GetVehicles(new VehicleQueryParameters());

        var ok = Assert.IsType<OkObjectResult>(result);
        var paged = Assert.IsType<PagedResult<VehicleListDto>>(ok.Value);
        var dto = paged.Items.Single();
        Assert.Equal(35000m, dto.ReservePrice);
        Assert.Equal(3, dto.ImageCount); // 1 primary + 2 placeholders
        Assert.Equal(2, dto.PlaceholderImages.Count);
    }

    public void Dispose()
    {
        _context.Database.CloseConnection();
        _context.Dispose();
    }
}
