namespace FacebookApiBackend.Models;

public class FacebookPost
{
    public string Id { get; set; } = string.Empty;
    public string? Message { get; set; }
    public string? Story { get; set; }
    public DateTime CreatedTime { get; set; }
    public DateTime UpdatedTime { get; set; }
    public int Shares { get; set; }
    public int Likes { get; set; }
    public int Comments { get; set; }
    public string? FullPicture { get; set; }
    public string? PermalinkUrl { get; set; }
    public string StatusType { get; set; } = string.Empty;
}

public class FacebookComment
{
    public string Id { get; set; } = string.Empty;
    public string? Message { get; set; }
    public DateTime CreatedTime { get; set; }
    public string FromId { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public int LikeCount { get; set; }
    public string? ParentId { get; set; }
    public bool CanHide { get; set; }
    public bool IsHidden { get; set; }
}

public class CreatePostRequest
{
    public string Message { get; set; } = string.Empty;
    public string? Link { get; set; }
}

public class CreatePostResponse
{
    public string PostId { get; set; } = string.Empty;
    public string PostUrl { get; set; } = string.Empty;
}
