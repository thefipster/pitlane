using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;
using MudBlazor.Services;
using Pitlane.Application;
using Pitlane.Application.Formatting;
using Pitlane.Web.Attachments;
using Pitlane.Web.Auth;
using Pitlane.Web.Components;
using Pitlane.Web.Export;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddMudServices();

// Money/number/date formatting: PITLANE_CURRENCY (ISO code, default EUR) and PITLANE_CULTURE (default de-DE).
builder.Services.AddPitlaneFormatting(builder.Configuration["PITLANE_CURRENCY"], builder.Configuration["PITLANE_CULTURE"]);

// Database file: /data/pitlane.db in the container; override with PITLANE_DB_PATH (relative paths resolve against the content root).
var databasePath = builder.Configuration["PITLANE_DB_PATH"] is { Length: > 0 } configured ? configured : "/data/pitlane.db";
var dataDirectory = Path.GetDirectoryName(Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, databasePath)))!;
// Attachment files live next to the database: /data/attachments in the container.
builder.Services.AddPitlaneApplication(
    Pitlane.Application.ServiceCollectionExtensions.SqliteConnectionStringForFile(Path.Combine(builder.Environment.ContentRootPath, databasePath)),
    Path.Combine(dataDirectory, "attachments"));

// Keep data-protection keys (antiforgery, auth cookies) next to the database so they survive container recreation.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataDirectory, "keys")));

// Optional single password (PITLANE_PASSWORD). When set, every endpoint requires a login unless it opts out.
builder.Services.AddPitlanePasswordAuthentication(builder.Configuration["PITLANE_PASSWORD"]);

var app = builder.Build();

await app.Services.MigratePitlaneDatabaseAsync();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// One app culture for every request and circuit: configured number/date formats, English month and day names.
var appCulture = app.Services.GetRequiredService<PitlaneFormatter>().Culture;
CultureInfo.DefaultThreadCurrentCulture = appCulture;
CultureInfo.DefaultThreadCurrentUICulture = appCulture;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(appCulture),
    SupportedCultures = [appCulture],
    SupportedUICultures = [appCulture],
    RequestCultureProviders = [],
});

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Stylesheets, fonts and scripts are public so the login page can render before anyone is logged in.
app.MapStaticAssets().AllowAnonymous();
// Attachment files: an authenticated endpoint (fallback policy), never static files.
app.MapPitlaneAttachments();
// CSV export download: same fallback policy.
app.MapPitlaneCsvExport();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await app.RunAsync();
