using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace FieldwiseApp.Tests.TestHelpers;

/// <summary>
/// TempData normally saves its values in a cookie between two requests. A unit test has no requests,
/// so this fake starts empty and saves nothing: the test just reads TempData straight after the call.
/// </summary>
public class FakeTempDataProvider : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}
