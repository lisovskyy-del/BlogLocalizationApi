using System.Globalization;
using BlogLocalizationApi;
using Microsoft.Extensions.Localization;

namespace BlogLocalizationApi.Features.Posts;

public sealed class PostService(IStringLocalizer<BlogMessages> localizer)
{
    private static readonly Lock SyncRoot = new();
    private static int _nextPostId = 3;
    private static int _nextCommentId = 2;

    private static readonly List<BlogPost> Posts =
    [
        new()
        {
            Id = 1,
            Slug = "minimal-api-mapgroup",
            Title = "Minimal APIs and MapGroup",
            Body = "Grouping endpoints keeps route registration readable and modular.",
            Category = PostCategory.Engineering,
            ReadingMinutes = 5,
            PublishedAtUtc = new DateTime(2026, 3, 5, 10, 0, 0, DateTimeKind.Utc),
            Comments =
            [
                new()
                {
                    Id = 1,
                    Author = "Olena",
                    Text = "Clean layout for small services.",
                    CreatedAtUtc = new DateTime(2026, 3, 6, 12, 30, 0, DateTimeKind.Utc)
                }
            ]
        },
        new()
        {
            Id = 2,
            Slug = "resx-fallback-chains",
            Title = "Resx Fallback Chains",
            Body = "Neutral cultures like uk cover regional variants unless overridden.",
            Category = PostCategory.Notes,
            ReadingMinutes = 3,
            PublishedAtUtc = new DateTime(2026, 4, 12, 8, 15, 0, DateTimeKind.Utc)
        }
    ];

    public IReadOnlyList<LocalizedPostDto> GetAll(string? category)
    {
        IEnumerable<BlogPost> query = Posts;

        if (!string.IsNullOrWhiteSpace(category) &&
            Enum.TryParse<PostCategory>(category, ignoreCase: true, out var parsedCategory))
        {
            query = query.Where(p => p.Category == parsedCategory);
        }

        return query.Select(ToDto).ToList();
    }

    public (LocalizedPostDto? Post, string? Error) GetById(int id)
    {
        var post = Posts.FirstOrDefault(p => p.Id == id);
        return post is null
            ? (null, localizer["PostNotFound", id].Value)
            : (ToDto(post), null);
    }

    public (LocalizedPostDto? Post, IReadOnlyList<string> Errors) Create(CreatePostRequest request)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.Title))
            errors.Add(localizer["PostTitleRequired"].Value);
        if (string.IsNullOrWhiteSpace(request.Body))
            errors.Add(localizer["PostBodyRequired"].Value);

        if (errors.Count > 0)
            return (null, errors);

        lock (SyncRoot)
        {
            var post = new BlogPost
            {
                Id = ++_nextPostId,
                Slug = Slugify(request.Title),
                Title = request.Title.Trim(),
                Body = request.Body.Trim(),
                Category = request.Category,
                ReadingMinutes = Math.Max(1, request.ReadingMinutes),
                PublishedAtUtc = DateTime.UtcNow
            };
            Posts.Add(post);
            return (ToDto(post), []);
        }
    }

    public (BlogComment? Comment, IReadOnlyList<string> Errors, bool NotFound) AddComment(
        int postId,
        CreateCommentRequest request)
    {
        lock (SyncRoot)
        {
            var post = Posts.FirstOrDefault(p => p.Id == postId);
            if (post is null)
                return (null, [localizer["PostNotFound", postId].Value], true);

            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(request.Author))
                errors.Add(localizer["CommentAuthorRequired"].Value);
            if (string.IsNullOrWhiteSpace(request.Text))
                errors.Add(localizer["CommentTextRequired"].Value);

            if (errors.Count > 0)
                return (null, errors, false);

            var comment = new BlogComment
            {
                Id = ++_nextCommentId,
                Author = request.Author.Trim(),
                Text = request.Text.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            };
            post.Comments.Add(comment);
            return (comment, [], false);
        }
    }

    public (bool Deleted, string Message) Delete(int id)
    {
        lock (SyncRoot)
        {
            var post = Posts.FirstOrDefault(p => p.Id == id);
            if (post is null)
                return (false, localizer["PostNotFound", id].Value);

            Posts.Remove(post);
            return (true, localizer["PostDeleted", id].Value);
        }
    }

    private LocalizedPostDto ToDto(BlogPost post)
    {
        var categoryKey = post.Category.ToString();
        var categoryLabel = post.Category switch
        {
            PostCategory.Engineering => localizer["CategoryEngineering"].Value,
            _ => localizer["CategoryNotes"].Value
        };

        var localDate = post.PublishedAtUtc.ToLocalTime();

        return new LocalizedPostDto(
            post.Id,
            post.Slug,
            post.Title,
            post.Body,
            categoryKey,
            categoryLabel,
            localizer["ReadingTimeMinutes", Math.Max(1, post.ReadingMinutes)].Value,
            localDate.ToString("d", CultureInfo.CurrentCulture),
            localDate.ToString("D", CultureInfo.CurrentCulture),
            post.Comments);
    }

    private static string Slugify(string value)
    {
        var chars = value.ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
            .ToArray();
        return string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
    }
}