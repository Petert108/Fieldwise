using FieldwiseApp.Services;

namespace FieldwiseApp.Tests.ServiceTests;

public class CitySearchServiceTests
{
    private readonly CitySearchService citySearchService;

    public CitySearchServiceTests()
    {
        citySearchService = new CitySearchService(new HttpClient());
    }

    // TODO: Implement tests for CitySearchService methods.
    /*

    [Fact(Skip = "TODO: Implement this test.")]
    public void GetCitySuggestionsAsync_ReturnsExpectedSuggestions()
    {
        // Arrange

        // Act

        // Assert
    }
    */
}