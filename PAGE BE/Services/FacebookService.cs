using System.Net.Http;
using Newtonsoft.Json;
using Polly;
using FacebookApiBackend.Configuration;
using FacebookApiBackend.Models;

namespace FacebookApiBackend.Services;

public interface IFacebookService
{
    Task<Dictionary<string, object>> DebugConnectionAsync();
    Task<List<FacebookPost>> GetPostsAsync(int limit = 10);
    Task<FacebookPost?> GetPostByIdAsync(string postId);
    Task<CreatePostResponse> CreatePostAsync(string message, string? link = null);
    Task<List<FacebookComment>> GetCommentsAsync(string postId, int limit = 50);
    Task<bool> HideCommentAsync(string commentId);
    Task<bool> ReplyToCommentAsync(string commentId, string message);
}

public class FacebookService : IFacebookService
{
    private readonly HttpClient _httpClient;
    private readonly FacebookConfig _config;
    private readonly ILogger<FacebookService> _logger;
    private readonly IAsyncPolicy<HttpResponseMessage> _retryPolicy;

    public FacebookService(
        HttpClient httpClient,
        FacebookConfig config,
        ILogger<FacebookService> logger)
    {
        _httpClient = httpClient;
        _config = config;
        _logger = logger;
        _retryPolicy = CreateRetryPolicy();
    }

    private IAsyncPolicy<HttpResponseMessage> CreateRetryPolicy()
    {
        return Policy<HttpResponseMessage>
            .Handle<HttpRequestException>()
            .OrResult(r => (int)r.StatusCode >= 500)
            .WaitAndRetryAsync(3, retryAttempt =>
            {
                var delay = TimeSpan.FromSeconds(Math.Pow(2, retryAttempt));
                _logger.LogWarning("Facebook API retry attempt {RetryAttempt} after {Delay}s", retryAttempt, delay.TotalSeconds);
                return delay;
            });
    }

    private string GetFacebookUrl(string endpoint, Dictionary<string, string>? queryParams = null)
    {
        var baseParams = new Dictionary<string, string>
        {
            { "access_token", _config.PageAccessToken }
        };

        if (queryParams != null)
        {
            foreach (var param in queryParams)
            {
                baseParams[param.Key] = param.Value;
            }
        }

        var queryString = string.Join("&", baseParams.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
        return $"{_config.GraphApiBaseUrl}/{endpoint}?{queryString}";
    }

    public async Task<Dictionary<string, object>> DebugConnectionAsync()
    {
        var result = new Dictionary<string, object>
        {
            { "pageId", _config.PageId ?? "NULL" },
            { "appId", _config.AppId ?? "NULL" },
            { "hasToken", !string.IsNullOrEmpty(_config.PageAccessToken) },
            { "graphApiUrl", _config.GraphApiBaseUrl }
        };

        // Test 1: Try to get page info
        try
        {
            if (string.IsNullOrEmpty(_config.PageId))
            {
                result["pageError"] = "PageId is null or empty";
                return result;
            }
            
            var pageUrl = GetFacebookUrl(_config.PageId, new Dictionary<string, string>
            {
                { "fields", "id,name,username" }
            });
            
            _logger.LogInformation("Testing page info URL: {Url}", pageUrl);
            
            var pageResponse = await _httpClient.GetAsync(pageUrl);
            var pageContent = await pageResponse.Content.ReadAsStringAsync();
            result["pageResponseStatus"] = (int)pageResponse.StatusCode;
            result["pageResponse"] = pageContent;
        }
        catch (Exception ex)
        {
            result["pageError"] = ex.Message;
        }

        // Test 2: Try to get posts
        try
        {
            var postsUrl = GetFacebookUrl($"{_config.PageId}/posts", new Dictionary<string, string>
            {
                { "fields", "id" },
                { "limit", "1" }
            });
            
            _logger.LogInformation("Testing posts URL: {Url}", postsUrl);
            
            var postsResponse = await _httpClient.GetAsync(postsUrl);
            var postsContent = await postsResponse.Content.ReadAsStringAsync();
            result["postsResponseStatus"] = (int)postsResponse.StatusCode;
            result["postsResponse"] = postsContent;
        }
        catch (Exception ex)
        {
            result["postsError"] = ex.Message;
        }

        return result;
    }

    public async Task<List<FacebookPost>> GetPostsAsync(int limit = 10)
    {
        // Try full fields first, fallback to minimal fields
        var fullFields = "id,message,story,created_time,updated_time,shares,likes.summary(true),comments.summary(true),full_picture,permalink_url,status_type";
        
        var url = GetFacebookUrl($"{_config.PageId}/posts", new Dictionary<string, string>
        {
            { "fields", fullFields },
            { "limit", limit.ToString() }
        });

        _logger.LogInformation("Fetching posts from Facebook API: {Url}", url);

        try
        {
            var response = await _httpClient.GetAsync(url);
            var content = await response.Content.ReadAsStringAsync();

            _logger.LogDebug("Facebook API response: {Content}", content.Length > 500 ? content[..500] + "..." : content);

            if (!response.IsSuccessStatusCode)
            {
                // Try with minimal fields as fallback
                _logger.LogWarning("Full fields failed, trying minimal fields...");
                
                var minimalUrl = GetFacebookUrl($"{_config.PageId}/posts", new Dictionary<string, string>
                {
                    { "fields", "id,message,story,created_time,full_picture,permalink_url,shares,status_type" },
                    { "limit", limit.ToString() }
                });
                
                var minimalResponse = await _httpClient.GetAsync(minimalUrl);
                var minimalContent = await minimalResponse.Content.ReadAsStringAsync();
                
                if (minimalResponse.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Minimal fields query succeeded");
                    var minimalJson = JsonConvert.DeserializeObject<FacebookApiPostResponse>(minimalContent);
                    return minimalJson?.Data?.Select(MapToFacebookPost).ToList() ?? new List<FacebookPost>();
                }
                
                _logger.LogError("Facebook API error: {StatusCode} - {Content}", response.StatusCode, content);
                throw new HttpRequestException($"Facebook API returned {response.StatusCode}: {content}");
            }

            var json = JsonConvert.DeserializeObject<FacebookApiPostResponse>(content);
            return json?.Data?.Select(MapToFacebookPost).ToList() ?? new List<FacebookPost>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching posts from Facebook");
            throw;
        }
    }

    public async Task<FacebookPost?> GetPostByIdAsync(string postId)
    {
        var url = GetFacebookUrl(postId, new Dictionary<string, string>
        {
            { "fields", "id,message,story,created_time,updated_time,shares,likes.summary(true),comments.summary(true),full_picture,permalink_url,status_type" }
        });

        _logger.LogInformation("Fetching post {PostId} from Facebook API", postId);

        var response = await _retryPolicy.ExecuteAsync(() => _httpClient.GetAsync(url));
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Facebook API error for post {PostId}: {StatusCode}", postId, content);
            return null;
        }

        var json = JsonConvert.DeserializeObject<FacebookPostJson>(content);
        return json != null ? MapToFacebookPost(json) : null;
    }

    public async Task<CreatePostResponse> CreatePostAsync(string message, string? link = null)
    {
        var endpoint = $"{_config.PageId}/feed";
        var url = GetFacebookUrl(endpoint);

        var body = new Dictionary<string, string>
        {
            { "message", message }
        };

        if (!string.IsNullOrEmpty(link))
        {
            body["link"] = link;
        }

        _logger.LogInformation("Creating post on Facebook Page: {Message}", message.Length > 50 ? message[..50] + "..." : message);

        var formContent = new FormUrlEncodedContent(body);

        var response = await _retryPolicy.ExecuteAsync(() =>
            _httpClient.PostAsync(url, formContent));

        var content = await response.Content.ReadAsStringAsync();

        _logger.LogDebug("Facebook API create post response: {Content}", content);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to create post: {StatusCode} - {Content}", response.StatusCode, content);
            throw new HttpRequestException($"Failed to create post: {content}");
        }

        var json = JsonConvert.DeserializeObject<FacebookCreatePostResponse>(content);

        return new CreatePostResponse
        {
            PostId = json?.Id ?? string.Empty,
            PostUrl = $"https://www.facebook.com/{_config.PageId}/posts/{json?.Id}"
        };
    }

    public async Task<List<FacebookComment>> GetCommentsAsync(string postId, int limit = 50)
    {
        var url = GetFacebookUrl($"{postId}/comments", new Dictionary<string, string>
        {
            { "fields", "id,message,created_time,from{id,name},like_count,parent_id,can_hide,is_hidden" },
            { "limit", limit.ToString() },
            { "filter", "stream" }
        });

        _logger.LogInformation("Fetching comments for post {PostId}", postId);

        var response = await _retryPolicy.ExecuteAsync(() => _httpClient.GetAsync(url));
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Facebook API error for comments: {StatusCode} - {Content}", response.StatusCode, content);
            return new List<FacebookComment>();
        }

        var json = JsonConvert.DeserializeObject<FacebookApiCommentResponse>(content);
        return json?.Data?.Select(MapToFacebookComment).ToList() ?? new List<FacebookComment>();
    }

    public async Task<bool> HideCommentAsync(string commentId)
    {
        var url = GetFacebookUrl($"{commentId}");

        var body = new Dictionary<string, string>
        {
            { "is_hidden", "true" }
        };

        _logger.LogInformation("Hiding comment {CommentId}", commentId);

        var formContent = new FormUrlEncodedContent(body);
        var response = await _retryPolicy.ExecuteAsync(() =>
            _httpClient.PostAsync(url, formContent));

        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to hide comment: {StatusCode} - {Content}", response.StatusCode, content);
            return false;
        }

        return true;
    }

    public async Task<bool> ReplyToCommentAsync(string commentId, string message)
    {
        var url = GetFacebookUrl($"{commentId}/comments");

        var body = new Dictionary<string, string>
        {
            { "message", message }
        };

        _logger.LogInformation("Replying to comment {CommentId}", commentId);

        var formContent = new FormUrlEncodedContent(body);
        var response = await _retryPolicy.ExecuteAsync(() =>
            _httpClient.PostAsync(url, formContent));

        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to reply to comment: {StatusCode} - {Content}", response.StatusCode, content);
            return false;
        }

        return true;
    }

    private FacebookPost MapToFacebookPost(FacebookPostJson post)
    {
        return new FacebookPost
        {
            Id = post.Id,
            Message = post.Message,
            Story = post.Story,
            CreatedTime = post.CreatedTime,
            UpdatedTime = post.UpdatedTime,
            Shares = post.Shares?.Count ?? 0,
            Likes = post.Likes?.Summary?.TotalCount ?? 0,
            Comments = post.Comments?.Summary?.TotalCount ?? 0,
            FullPicture = post.FullPicture,
            PermalinkUrl = post.PermalinkUrl,
            StatusType = post.StatusType ?? string.Empty
        };
    }

    private FacebookComment MapToFacebookComment(FacebookCommentJson comment)
    {
        return new FacebookComment
        {
            Id = comment.Id,
            Message = comment.Message,
            CreatedTime = comment.CreatedTime,
            FromId = comment.From?.Id ?? string.Empty,
            FromName = comment.From?.Name ?? "Unknown",
            LikeCount = comment.LikeCount,
            ParentId = comment.ParentId,
            CanHide = comment.CanHide,
            IsHidden = comment.IsHidden
        };
    }
}

internal class FacebookApiPostResponse
{
    [JsonProperty("data")]
    public List<FacebookPostJson> Data { get; set; } = new();
}

internal class FacebookApiCommentResponse
{
    [JsonProperty("data")]
    public List<FacebookCommentJson> Data { get; set; } = new();
}

internal class FacebookPostJson
{
    [JsonProperty("id")]
    public string Id { get; set; } = string.Empty;

    [JsonProperty("message")]
    public string? Message { get; set; }

    [JsonProperty("story")]
    public string? Story { get; set; }

    [JsonProperty("created_time")]
    public DateTime CreatedTime { get; set; }

    [JsonProperty("updated_time")]
    public DateTime UpdatedTime { get; set; }

    [JsonProperty("shares")]
    public SharesJson? Shares { get; set; }

    [JsonProperty("likes")]
    public LikesJson? Likes { get; set; }

    [JsonProperty("comments")]
    public CommentsJson? Comments { get; set; }

    [JsonProperty("full_picture")]
    public string? FullPicture { get; set; }

    [JsonProperty("permalink_url")]
    public string? PermalinkUrl { get; set; }

    [JsonProperty("status_type")]
    public string? StatusType { get; set; }
}

internal class SharesJson
{
    [JsonProperty("count")]
    public int Count { get; set; }
}

internal class LikesJson
{
    [JsonProperty("summary")]
    public SummaryJson? Summary { get; set; }
}

internal class CommentsJson
{
    [JsonProperty("summary")]
    public SummaryJson? Summary { get; set; }
}

internal class SummaryJson
{
    [JsonProperty("total_count")]
    public int TotalCount { get; set; }
}

internal class FacebookCommentJson
{
    [JsonProperty("id")]
    public string Id { get; set; } = string.Empty;

    [JsonProperty("message")]
    public string? Message { get; set; }

    [JsonProperty("created_time")]
    public DateTime CreatedTime { get; set; }

    [JsonProperty("from")]
    public FromJson? From { get; set; }

    [JsonProperty("like_count")]
    public int LikeCount { get; set; }

    [JsonProperty("parent_id")]
    public string? ParentId { get; set; }

    [JsonProperty("can_hide")]
    public bool CanHide { get; set; }

    [JsonProperty("is_hidden")]
    public bool IsHidden { get; set; }
}

internal class FromJson
{
    [JsonProperty("id")]
    public string Id { get; set; } = string.Empty;

    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;
}

internal class FacebookCreatePostResponse
{
    [JsonProperty("id")]
    public string Id { get; set; } = string.Empty;
}
