using FieldwiseApp.Repositories;
using FieldwiseApp.Services;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient<CitySearchService>();
builder.Services.AddHttpClient<WeatherDataService>();

// IWeatherDataService is the caching proxy with the real WeatherDataService inside it.
// Built by hand, because the proxy itself needs an IWeatherDataService and would otherwise get another proxy.
builder.Services.AddMemoryCache();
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
