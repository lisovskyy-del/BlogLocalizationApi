using System.Globalization;
using BlogLocalizationApi.Features.Posts;
using Microsoft.AspNetCore.Localization;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddMemoryCache();
builder.Services.AddResponseCaching();
builder.Services.AddScoped<PostService>();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var app = builder.Build();

CultureInfo[] supportedCultures =
[
    new("en"),
    new("en-US"),
    new("uk"),
    new("uk-UA"),
    new("pl"),
    new("pl-PL")
];

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});

app.UseResponseCaching();

app.MapBlogEndpoints();

app.Run();