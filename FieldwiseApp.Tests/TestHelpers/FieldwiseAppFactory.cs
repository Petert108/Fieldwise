using System.Net;
using System.Text;
using FieldwiseApp.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace FieldwiseApp.Tests.TestHelpers;

/// <summary>
/// Starts the whole Fieldwise app in memory (Program.cs, routing, model binding, controllers, views, TempData)
/// so tests can send real HTTP requests to it. Only the outside world is replaced: no calls to Open-Meteo,
/// so the tests are fast and give the same answer every time.
/// </summary>
public class FieldwiseAppFactory : WebApplicationFactory<Program>
{
    /// <summary>The weather data the app gets. Each test decides what it returns.</summary>
    public FakeWeatherDataService FakeWeather { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Runs after Program.cs has registered its services. The last registration wins,
        // so the app now gets the fake weather service and a city search that never goes online.
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IWeatherDataService>(FakeWeather);
            services.AddHttpClient<CitySearchService>()
                .ConfigurePrimaryHttpMessageHandler(() => new FakeGeocodingHandler());
        });
    }

    /// <summary>Answers every city search with Aarhus, in the same JSON format as Open-Meteo's geocoding API.</summary>
    private sealed class FakeGeocodingHandler : HttpMessageHandler
    {
        private const string AarhusJson =
            """{"results":[{"name":"Aarhus","country":"Denmark","admin1":"Central Jutland","latitude":56.15674,"longitude":10.21076}]}""";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(AarhusJson, Encoding.UTF8, "application/json")
            });
    }
}
