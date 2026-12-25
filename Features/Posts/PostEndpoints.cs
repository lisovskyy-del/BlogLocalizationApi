using System.Globalization;
using BlogLocalizationApi;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Localization;

namespace BlogLocalizationApi.Features.Posts;

public static class PostEndpoints
{
    private static readonly string[] AllowedCultures = ["en", "en-US", "uk", "uk-UA", "pl", "pl-PL"];

    public static WebApplication MapBlogEndpoints(this WebApplication app)
    {
        var blog = app.MapGroup("/blog").WithTags("Blog");

        blog.MapGet("/meta", (IStringLocalizer<BlogMessages> localizer) => Results.Ok(new
        {
            welcome = localizer["BlogWelcome"].Value,
            culture = CultureInfo.CurrentCulture.Name,
            uiCulture = CultureInfo.CurrentUICulture.Name,
            categories = new[]
            {
                new { key = "Engineering", label = localizer["CategoryEngineering"].Value },
                new { key = "Notes", label = localizer["CategoryNotes"].Value }
            }
        }));

        blog.MapPost("/culture/{culture}", (
            string culture,
            HttpContext httpContext,
            IStringLocalizer<BlogMessages> localizer) =>
        {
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
                    SameSite = SameSiteMode.Lax
                });

            return Results.Ok(new
            {
                message = localizer["CultureUpdated", culture].Value
            });
        });

        var posts = blog.MapGroup("/posts");

        posts.MapGet("/", (string? category, PostService service) =>
            Results.Ok(service.GetAll(category)));

        posts.MapGet("/{id:int}", (int id, PostService service) =>
        {
            var (post, error) = service.GetById(id);
            return post is null ? Results.NotFound(new { error }) : Results.Ok(post);
        });

        posts.MapPost("/", (
            CreatePostRequest request,
            PostService service,
            IStringLocalizer<BlogMessages> localizer) =>
        {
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
            PostService service,
            IStringLocalizer<BlogMessages> localizer) =>
        {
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

        posts.MapDelete("/{id:int}", (int id, PostService service) =>
        {
            var (deleted, message) = service.Delete(id);
            return deleted
                ? Results.Ok(new { message })
                : Results.NotFound(new { error = message });
        });

        return app;
    }
}