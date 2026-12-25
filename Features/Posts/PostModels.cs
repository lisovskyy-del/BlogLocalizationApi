namespace BlogLocalizationApi.Features.Posts;

public enum PostCategory
{
    Engineering,
    Notes
}

public sealed class BlogPost
{
    public int Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public PostCategory Category { get; set; }
    public int ReadingMinutes { get; set; }
    public DateTime PublishedAtUtc { get; set; }
    public List<BlogComment> Comments { get; set; } = [];
}

public sealed class BlogComment
{
    public int Id { get; set; }
    public string Author { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public sealed record CreatePostRequest(
    string Title,
    string Body,
    PostCategory Category = PostCategory.Notes,
    int ReadingMinutes = 3);

public sealed record CreateCommentRequest(string Author, string Text);

public sealed record LocalizedPostDto(
    int Id,
    string Slug,
    string Title,
    string Body,
    string CategoryKey,
    string CategoryLabel,
    string ReadingTime,
    string PublishedDateShort,
    string PublishedDateLong,
    IReadOnlyList<BlogComment> Comments);