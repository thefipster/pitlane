using Microsoft.AspNetCore.DataProtection;
using Pitlane.Application;
using Pitlane.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Database file: /data/pitlane.db in the container; override with PITLANE_DB_PATH (relative paths resolve against the content root).
var databasePath = builder.Configuration["PITLANE_DB_PATH"] is { Length: > 0 } configured ? configured : "/data/pitlane.db";
builder.Services.AddPitlaneApplication(ServiceCollectionExtensions.SqliteConnectionStringForFile(Path.Combine(builder.Environment.ContentRootPath, databasePath)));

// Keep data-protection keys (antiforgery, auth cookies) next to the database so they survive container recreation.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(Path.GetDirectoryName(Path.Combine(builder.Environment.ContentRootPath, databasePath))!, "keys")));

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

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await app.RunAsync();
