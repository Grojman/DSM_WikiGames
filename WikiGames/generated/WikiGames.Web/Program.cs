var builder = WebApplication.CreateBuilder(args);
// HARIA-WEB: CONFIGURATION BASE
builder.Configuration.Sources.Insert(0, new Microsoft.Extensions.Configuration.Json.JsonConfigurationSource { Path = "appsettings.Haria.json", Optional = false, ReloadOnChange = true, FileProvider = builder.Environment.ContentRootFileProvider });

// Add services to the container.
builder.Services.AddControllersWithViews();
// HARIA-WEB: FILE STORAGE
builder.Services.Configure<WikiGames.Web.Utils.Files.HariaWebFileOptions>(builder.Configuration.GetSection("HariaWeb:Files"));
builder.Services.AddScoped<WikiGames.Web.Utils.Files.IWebFileStorage, WikiGames.Web.Utils.Files.HariaWebFileStorage>();
// HARIA-WEB: LOCALIZATION SERVICES
WikiGames.Web.Utils.Localization.HariaWebLocalization.AddHariaWebLocalization(builder.Services, builder.Configuration);
// HARIA-WEB: USER SESSION SERVICES
WikiGames.Web.Utils.Security.HariaWebClassSession.AddHariaWebClassSession(builder.Services);
// HARIA-WEB: SECURITY BEGIN
WikiGames.Web.Configuration.HariaApplicationRegistration.AddHariaApplication(builder.Services, builder.Configuration, builder.Environment);
// WikiGames (manual): servicios externos de los casos de uso (IUnitOfWorkUtils + IEmailService/SMTP).
// Sin este registro las notificaciones se guardan pero nunca se envían por correo.
WikiGames.Infrastructure.Utils.Generated.ExternalUtilsServiceCollectionExtensions.AddHariaExternalUtils(builder.Services, builder.Configuration);
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(cookie =>
    {
        cookie.LoginPath = "/Account/Login";
        cookie.AccessDeniedPath = "/Account/AccessDenied";
        cookie.Cookie.HttpOnly = true;
        cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        cookie.Cookie.SameSite = SameSiteMode.Lax;
        cookie.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
// HARIA-WEB: SECURITY END

var app = builder.Build();
// HARIA-WEB: LOCALIZATION MIDDLEWARE
app.UseRequestLocalization();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
// HARIA-WEB: USER SESSION MIDDLEWARE
app.UseSession();
// Uploaded files under wwwroot are PUBLIC. Use separate authorized storage for private documents.
WikiGames.Web.Utils.Files.HariaWebUploadApplicationExtensions.UseHariaWebUploads(app);
app.UseRouting();

// HARIA-WEB: SECURITY MIDDLEWARE BEGIN
app.UseAuthentication();
// HARIA-WEB: SECURITY MIDDLEWARE END
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
