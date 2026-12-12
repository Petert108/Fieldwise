# Test overview

Every test class (or method) has a `[Trait("Level", "...")]` label, so each level can be run on its own:

```bash
dotnet test --filter "Level=Unit"
dotnet test --filter "Level=Integration"
dotnet test --filter "Level=Functional"
```

| Level | Test classes | Tests | What is tested | Run time |
|---|---|---|---|---|
| Unit | SowingControllerTests, SowingResultTests, StatisticsServiceTests, CachingWeatherDataServiceTests, ApiResponseParserTests, ApiResponseParserServiceTests, CitySearchServiceTests*, WeatherDataServiceTests* | 85 | The statistics (one-sided t-test, kill nights, leap years, risk limits), the controller's input checks and error messages, the caching proxy, JSON parsing, and the error handling of both API services, all with fakes and no internet | ≈ 0.3 s |
| Integration | CropRepositoryTests, CitySearchServiceTests*, WeatherDataServiceTests*, RealWeatherPipelineTests | 8 | Real Open-Meteo (weather archive and geocoding), the real crops.json file, and the full calculation on 80 years of real Aarhus weather | ≈ 3 s |
| Functional | WebAppTests | 31 | The whole app over HTTP (WebApplicationFactory): front page, city search, correct sowing date on the results page, crop picker and slider, invalid URLs (risk, crop, missing or impossible coordinates) sending the user back to the front page with a message, and error messages surviving the redirect (TempData) | ≈ 4 s |
| Acceptance | Manual | 5 scenarios | We went through our user stories (US1–US5) ourselves in the browser: is the date sensible and is the app understandable? No significant errors were found | ≈ 30 min |

\* These classes contain both unit and integration tests, so the label is put on each method instead of the class.

Total: 124 automated tests. Run times measured with `dotnet test --filter` on a MacBook, startup included. The integration tests vary the most, because they depend on Open-Meteo.

## Why we tested this way

**The test pyramid.** Most tests are unit tests because they are fast (a fraction of a second for all 85), stable and point straight at the broken method. Fewer tests go higher up, because each level is slower and depends on more things working (network, files, the whole web stack). Acceptance is at the top, done by people.

**Unit: isolated with fakes.** `IWeatherDataService` is an interface, so the controller and the caching proxy can be given a `FakeWeatherDataService` that returns made-up data (`SyntheticWeather`) or throws a 429. Because we build the weather data ourselves, we know the correct answer in advance. Test cases are chosen with:
- **Equivalence partitioning and boundary value analysis:** risk 0, 1, 2, 19, 20, 21; exactly 2, 3 and 4 cold springs (the minimum is 3); latitude ±90/±91 and longitude ±180/±181; a kill night on the sowing day and the day before.
- **Pressman's rule for sets:** every valid crop id (1–4) plus two invalid ones (0 and 999).
- **ZOMBIES:** zero, one and many springs for counting kill nights.
- **One thing per test, with descriptive names** (`Method_Scenario_Result`), so a failing test explains itself.

**Integration: the real outside world.** These tests check that our code works with things we don't control: Open-Meteo's real JSON format, the network and the crops.json file. They are slow and can fail if Open-Meteo is down or rate-limits us (HTTP 429), which is exactly why they are kept few and separate from the unit tests.

**Functional: black box over HTTP.** `WebApplicationFactory` starts the real app in memory and the tests act like a browser. This tests what unit tests can't: routing, real model binding (`?risk=3,5` really is rejected), Razor views, and TempData carrying a message across a redirect with cookies. Only Open-Meteo is replaced with fakes, so the tests are fast and repeatable.

**Acceptance: by people.** Whether a sowing date is *sensible* and the page is *understandable* can't be asserted in code, so we checked it ourselves by going through our user stories in the browser.
