# Fieldwise

Fieldwise is an ASP.NET Core web app that helps gardeners estimate when to sow a crop based on historical frost data. Choose a city, crop, and acceptable frost risk to get a recommended sowing date.

The recommendation is a statistical estimate based on historical weather, not a guarantee that frost will not occur.

## Features

- Search for a city and choose from matching locations.
- Choose from four crops, each with its own frost-kill temperature and soil-temperature information.
- Set an acceptable risk from 1% to 20%.
- View a recommended sowing date and a chart of historical last killing nights.
- Change crop or risk on the results page and recalculate the recommendation.
- Cache weather data in memory so changing the crop or risk does not require fetching the same history again.

## How it works

1. The city search uses Open-Meteo's Geocoding API to find locations and their coordinates.
2. The app requests daily minimum temperatures from Open-Meteo's Historical Weather (Archive) API.
3. It examines completed spring seasons (January through June) and identifies the last night in each spring at or below the selected crop's kill temperature.
4. It uses a one-sided statistical test to estimate the earliest sowing date that meets the selected risk.
5. The results page displays the estimate, the historical data coverage, and a chart of the past killing nights.

At least three completed springs with a killing night are required to calculate a recommendation. Open-Meteo currently does not require an API key for the services used by this app.

## Technology

- C# and .NET 10
- ASP.NET Core MVC and Razor views
- HTML, CSS, JavaScript, and Bootstrap
- Open-Meteo Geocoding and Archive APIs
- MathNet.Numerics for statistical calculations
- xUnit for automated tests
- Coverlet for code coverage collection

## Requirements

- .NET 10 SDK
- Internet access for city search and live weather API requests

## Run the application

From the repository root:

```bash
dotnet run --project FieldwiseApp/FieldwiseApp.csproj
```

Open the local URL printed by the application in your browser.

## Run the tests

Run all tests:

```bash
dotnet test FieldwiseApp.Tests/FieldwiseApp.Tests.csproj
```

Run tests by level:

```bash
dotnet test FieldwiseApp.Tests/FieldwiseApp.Tests.csproj --filter "Level=Unit"
dotnet test FieldwiseApp.Tests/FieldwiseApp.Tests.csproj --filter "Level=Integration"
dotnet test FieldwiseApp.Tests/FieldwiseApp.Tests.csproj --filter "Level=Functional"
```

Unit and functional tests use test data and fakes in place of live weather services. Integration tests call Open-Meteo and therefore require internet access; they may be affected by service availability or rate limits. See [FieldwiseApp.Tests/TESTING.md](FieldwiseApp.Tests/TESTING.md) for the test strategy and an overview of all test levels.

## Project structure

```text
FieldwiseProject/
├── FieldwiseApp/
│   ├── Controllers/   MVC endpoints and request handling
│   ├── Data/          Crop data (crops.json)
│   ├── Models/        Application and view models
│   ├── Repositories/  Crop data access
│   ├── Services/      City search, weather, caching, parsing, and statistics
│   ├── Views/         Razor views and shared partials
│   ├── wwwroot/       CSS, JavaScript, and frontend libraries
│   └── Program.cs     Dependency registration and application setup
└── FieldwiseApp.Tests/
    ├── UnitTests/
    ├── ServiceTests/
    ├── IntegrationTests/
    ├── FunctionalTests/
    ├── TestHelpers/
    └── TestData/
```

## External APIs

- [Open-Meteo Geocoding API](https://open-meteo.com/en/docs/geocoding-api)
- [Open-Meteo Historical Weather API](https://open-meteo.com/en/docs/historical-weather-api)
