using System.Globalization;
using BlogLocalizationApi;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Net.Http.Headers;

namespace BlogLocalizationApi.Features.Posts;

public static class PostEndpoints
{
    private static readonly string[] AllowedCultures = ["en", "en-US", "uk", "uk-UA", "pl", "pl-PL"];

    public static WebApplication MapBlogEndpoints(this WebApplication app)
    {
        var blog = app.MapGroup("/blog").WithTags("Blog");

        blog.MapGet("/meta", (HttpContext httpContext, IStringLocalizer<BlogMessages> localizer) =>
        {
            httpContext.Response.Headers[HeaderNames.CacheControl] = "public, max-age=300";
            httpContext.Response.Headers[HeaderNames.Vary] = HeaderNames.AcceptLanguage;

            return Results.Ok(new
            {
                welcome = localizer["BlogWelcome"].Value,
                culture = CultureInfo.CurrentCulture.Name,
                uiCulture = CultureInfo.CurrentUICulture.Name,
                categories = new[]
                {
                    new { key = "Engineering", label = localizer["CategoryEngineering"].Value },
                    new { key = "Notes", label = localizer["CategoryNotes"].Value }
                }
            });
        });

        blog.MapPost("/culture/{culture}", (
            string culture,
            HttpContext httpContext,
            IStringLocalizer<BlogMessages> localizer) =>
        {
            httpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";

            if (!AllowedCultures.Contains(culture, StringComparer.OrdinalIgnoreCase))
            {
                return Results.BadRequest(new
                {
                    error = localizer["UnsupportedCulture", culture].Value
                });
            }

            httpContext.Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddDays(30),
                    IsEssential = true,
                    SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax
                });

            return Results.Ok(new
            {
                message = localizer["CultureUpdated", culture].Value
            });
        });

        var posts = blog.MapGroup("/posts");

        posts.MapGet("/", (string? category, HttpContext httpContext, PostService service) =>
        {
            httpContext.Response.Headers[HeaderNames.CacheControl] = "public, max-age=60";
            httpContext.Response.Headers[HeaderNames.Vary] = HeaderNames.AcceptLanguage;

            return Results.Ok(service.GetAll(category));
        });

        posts.MapGet("/{id:int}", (int id, HttpContext httpContext, PostService service) =>
        {
            var (post, error) = service.GetById(id);
            if (post is null)
                return Results.NotFound(new { error });

            httpContext.Response.Headers[HeaderNames.CacheControl] = "public, max-age=120";
            httpContext.Response.Headers[HeaderNames.Vary] = HeaderNames.AcceptLanguage;

            return Results.Ok(post);
        });

        posts.MapPost("/", (
            CreatePostRequest request,
            HttpContext httpContext,
            PostService service,
            IStringLocalizer<BlogMessages> localizer) =>
        {
            httpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";

            var (post, errors) = service.Create(request);
            if (post is null)
                return Results.UnprocessableEntity(new { errors });

            return Results.Created($"/blog/posts/{post.Id}", new
            {
                message = localizer["PostCreated", post.Title].Value,
                post
            });
        });

        posts.MapPost("/{id:int}/comments", (
            int id,
            CreateCommentRequest request,
            HttpContext httpContext,
            PostService service,
            IStringLocalizer<BlogMessages> localizer) =>
        {
            httpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";

            var (comment, errors, notFound) = service.AddComment(id, request);
            if (notFound)
                return Results.NotFound(new { error = errors[0] });
            if (comment is null)
                return Results.UnprocessableEntity(new { errors });

            return Results.Created($"/blog/posts/{id}", new
            {
                message = localizer["CommentAdded", comment.Author].Value,
                comment
            });
        });

        posts.MapDelete("/{id:int}", (int id, HttpContext httpContext, PostService service) =>
        {
            httpContext.Response.Headers[HeaderNames.CacheControl] = "no-store";

            var (deleted, message) = service.Delete(id);
            return deleted
                ? Results.Ok(new { message })
                : Results.NotFound(new { error = message });
        });

        return app;
    }
}