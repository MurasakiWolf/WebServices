using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebService.Api.Controllers;
using WebService.Application.Core;
using WebService.Application.Core.Mapping;
using WebService.Application.Events.Queries;
using WebService.Domain;
using WebService.Persistence;

namespace WebService.UnitTests.Controllers;

[TestFixture]
public class EventsControllerTests
{
    private ServiceProvider _serviceProvider = null!;
    private EventsController _eventsController = null!;
    private readonly List<string> _ownedEventIds = [];
    private static AppDbContext Db => GlobalTestSetup.AppDbContext;

    [SetUp]
    public void Setup()
    {
        var services = new ServiceCollection();
        services.AddMediatR(opt => opt.RegisterServicesFromAssemblyContaining<GetEventList.Handler>());
        services.AddSingleton(GlobalTestSetup.AppDbContext);
        services.AddSingleton<IMapper>(new Mapper(new MappingProfiles()));
        services.AddLogging();
        _serviceProvider = services.BuildServiceProvider();

        _eventsController = new EventsController
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { RequestServices = _serviceProvider }
            }
        };
    }

    //Create a Db copy for each test, instead of one Db set for all test.
    [TearDown]
    public async Task TearDownAsync()
    {
        foreach (var id in _ownedEventIds)
        {
            var leftover = await Db.Events.FindAsync(id);
            if (leftover is not null)
            {
                Db.Events.Remove(leftover);
                await Db.SaveChangesAsync();
            }
        }
        _ownedEventIds.Clear();
        await _serviceProvider.DisposeAsync();
    }

    [Test]
    public async Task GetEventsAsync_WhenEventsExists_ReturnsAllEvents_Async()
    {
        // Arrange
        var expectedCount = await Db.Events.CountAsync();
        // Act
        var result = await _eventsController.GetEventsAsync(CancellationToken.None);
        // Assert
        Assert.That(result.Value, Is.Not.Null);
        Assert.That(result.Value, Has.Count.EqualTo(expectedCount));
    }

    [Test]
    public async Task GetEventDetailAsync_WhenEventExists_ReturnsMatchingEvent_Async()
    {
        // Arrange
        var existing = await Db.Events.FirstAsync();
        // Act
        var result = await _eventsController.GetEventDetailAsync(existing.Id);
        // Assert
        Assert.That(result.Value, Is.Not.Null);
        var detail = result.Value!;
        Assert.Multiple(() =>
        {
            Assert.That(detail.Id, Is.EqualTo(existing.Id));
            Assert.That(detail.Title, Is.EqualTo(existing.Title));
        });
    }

    [Test]
    public void GetEventDetailAsync_WhenEventDoesntExist_ThrowsActivityNotFound_Async()
    {
        //Arrange
        var nonExistentId = Guid.NewGuid().ToString();

        //Act & Assert
        var ex = Assert.ThrowsAsync<Exception>(() => _eventsController.GetEventDetailAsync(nonExistentId));
        Assert.That(ex!.Message, Is.EqualTo("Activity not found"));
    }

    [Test]
    public async Task CreateEventAsync_WhenEventIsValid_ReturnsIdAndPersistEvent_Async()
    {
        //Arrange
        var newEvent = NewEvent("Controller create test");
        _ownedEventIds.Add(newEvent.Id);
        //Act
        var result = await _eventsController.CreateEventAsync(newEvent);

        //Assert
        Assert.That(result.Value, Is.EqualTo(newEvent.Id));
        var stored = await Db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == newEvent.Id);
        Assert.That(stored, Is.Not.Null);

    }
    private static Event NewEvent(string? id = null, string title = "Test event") => new()
    {
        Id = id ?? Guid.NewGuid().ToString(),
        Title = title,
        Description = "Test description",
        Category = "music",
        City = "Merida",
        Venue = "Test venue",
        Date = DateTime.UtcNow.AddDays(7)
    };
}
