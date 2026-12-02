using FieldwiseApp.Repositories;
using FieldwiseApp.Services;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient<CitySearchService>();
builder.Services.AddHttpClient<WeatherDataService>();

// Weather data: whoever asks for IWeatherDataService gets the caching PROXY, with the real WeatherDataService inside it.
// Built by hand with a lambda, because the proxy itself needs an IWeatherDataService: letting DI pick automatically
// would hand it another proxy (going in circles) instead of the real service.
builder.Services.AddMemoryCache(); // one shared IMemoryCache for the whole app
builder.Services.AddTransient<IWeatherDataService>(services => new CachingWeatherDataService(
    services.GetRequiredService<WeatherDataService>(),
    services.GetRequiredService<IMemoryCache>()));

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
