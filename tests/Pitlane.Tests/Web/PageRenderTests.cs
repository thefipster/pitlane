using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;

namespace Pitlane.Tests.Web;

/// <summary>
/// Every page prerenders on the server, so a GET catches render-time failures such as a parameter a component
/// doesn't declare.
/// </summary>
public sealed class PageRenderTests : IAsyncLifetime
{
    private readonly PitlaneWebFactory _app = new(password: null);
    private int _carId;
    private int _entryId;

    public async Task InitializeAsync()
    {
        await using var scope = _app.Services.CreateAsyncScope();
        _carId = await scope.ServiceProvider.GetRequiredService<CarService>().CreateAsync(new CarInput { Name = "Golf" });
        _entryId = await scope.ServiceProvider.GetRequiredService<EntryService>().AddAsync(_carId, new EntryInput
        {
            Date = new DateOnly(2026, 12, 8),
            Category = EntryCategory.FuelCharging,
            Title = "Fill-up",
            Amount = 70m,
            Odometer = 12_000,
            Quantity = 40m,
            IsFullTank = true,
        });
    }

    public async Task DisposeAsync() => await _app.DisposeAsync();

    [Theory]
    [InlineData("/")]
    [InlineData("/cars/{car}")]
    [InlineData("/cars/{car}/statistics")]
    [InlineData("/cars/{car}/details")]
    [InlineData("/cars/{car}/edit")]
    [InlineData("/cars/new")]
    [InlineData("/cars/{car}/entries/new")]
    [InlineData("/cars/{car}/entries/new?duplicate={entry}")]
    [InlineData("/cars/{car}/entries/{entry}/edit")]
    [InlineData("/cars/{car}/entries/{entry}/thread")]
    public async Task Page_renders(string template)
    {
        var client = _app.CreateNonRedirectingClient();
        var url = template.Replace("{car}", _carId.ToString()).Replace("{entry}", _entryId.ToString());

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
