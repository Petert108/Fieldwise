using FieldwiseApp.Repositories;
using FieldwiseApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient<CitySearchService>();
builder.Services.AddHttpClient<WeatherDataService>();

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
