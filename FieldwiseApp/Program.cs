using FieldwiseApp.Repositories;
using FieldwiseApp.Services;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient<CitySearchService>();
builder.Services.AddHttpClient<WeatherDataService>();

// Controllers ask for IWeatherDataService.
// The factory gives them CachingWeatherDataService, with the real weather service and memory cache inside.
builder.Services.AddMemoryCache();

builder.Services.AddTransient<IWeatherDataService>(CreateCachingWeatherDataService);

static IWeatherDataService CreateCachingWeatherDataService(IServiceProvider services)
{
    var realWeatherService = services.GetRequiredService<WeatherDataService>();
    var memoryCache = services.GetRequiredService<IMemoryCache>();

    return new CachingWeatherDataService(realWeatherService, memoryCache);
}

// One shared CropRepository for the whole app. ContentRootPath is the FieldwiseApp project folder.
string cropsFile = Path.Combine(builder.Environment.ContentRootPath, "Data", "crops.json");
builder.Services.AddSingleton(new CropRepository(cropsFile));


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
