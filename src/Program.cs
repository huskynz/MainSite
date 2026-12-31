using HuskyNZ.V13.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.AddControllersWithViews()
    .AddRazorOptions(options => options.ViewLocationExpanders.Add(new SiteTheme()));
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddSingleton<BlogService>();
builder.Services.AddHttpClient<TurnstileService>(client => client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddContactDelivery(builder.Configuration);

var app = builder.Build();

app.UseSecurityHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error/500");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseRouting();

app.MapStaticAssets();
app.MapControllers().WithStaticAssets();

app.Run();
