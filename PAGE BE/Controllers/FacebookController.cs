using FacebookApiBackend.Models;
using FacebookApiBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FacebookApiBackend.Controllers;

[ApiController]
[Route("api/facebook")]
[Authorize]
public class FacebookController : ControllerBase
{
    private readonly IFacebookService _facebookService;
    private readonly ILogger<FacebookController> _logger;

    public FacebookController(
        IFacebookService facebookService,
        ILogger<FacebookController> logger)
    {
        _facebookService = facebookService;
        _logger = logger;
    }

    [HttpGet("debug")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<object>>> Debug()
    {
        try
        {
            var result = await _facebookService.DebugConnectionAsync();
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Debug endpoint error");
            return StatusCode(500, ApiResponse<object>.ErrorResponse(
                ex.Message,
                "DEBUG_ERROR",
                500));
        }
    }

    [HttpGet("posts")]
    [ProducesResponseType(typeof(ApiResponse<List<FacebookPost>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<List<FacebookPost>>>> GetPosts([FromQuery] int limit = 10)
    {
        if (limit < 1 || limit > 100)
        {
            return BadRequest(ApiResponse<List<FacebookPost>>.ErrorResponse(
                "Limit must be between 1 and 100.",
                "VALIDATION_ERROR",
                400));
        }

        _logger.LogInformation("Getting Facebook posts with limit: {Limit}", limit);

        try
        {
            var posts = await _facebookService.GetPostsAsync(limit);
            return Ok(ApiResponse<List<FacebookPost>>.SuccessResponse(posts, $"Retrieved {posts.Count} posts"));
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error fetching Facebook posts");
            return StatusCode(503, ApiResponse<List<FacebookPost>>.ErrorResponse(
                "Failed to fetch posts from Facebook. Please try again later.",
                "FACEBOOK_API_ERROR",
                503));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error fetching Facebook posts");
            return StatusCode(500, ApiResponse<List<FacebookPost>>.ErrorResponse(
                "An unexpected error occurred.",
                "INTERNAL_ERROR",
                500));
        }
    }

    [HttpGet("posts/{postId}")]
    [ProducesResponseType(typeof(ApiResponse<FacebookPost>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FacebookPost>>> GetPostById(string postId)
    {
        _logger.LogInformation("Getting Facebook post: {PostId}", postId);

        var post = await _facebookService.GetPostByIdAsync(postId);

        if (post == null)
        {
            return NotFound(ApiResponse<FacebookPost>.ErrorResponse(
                $"Post with ID '{postId}' not found.",
                "POST_NOT_FOUND",
                404));
        }

        return Ok(ApiResponse<FacebookPost>.SuccessResponse(post, "Post retrieved successfully"));
    }

    [HttpPost("posts")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<CreatePostResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<CreatePostResponse>>> CreatePost([FromBody] CreatePostRequest request)
    {
        if (string.IsNullOrEmpty(request.Message))
        {
            return BadRequest(ApiResponse<CreatePostResponse>.ErrorResponse(
                "Message is required.",
                "VALIDATION_ERROR",
                400));
        }

        _logger.LogInformation("Creating new Facebook post by user: {User}", User.Identity?.Name);

        try
        {
            var response = await _facebookService.CreatePostAsync(request.Message, request.Link);
            
            _logger.LogInformation("Post created successfully with ID: {PostId}", response.PostId);

            return CreatedAtAction(
                nameof(GetPostById),
                new { postId = response.PostId },
                ApiResponse<CreatePostResponse>.SuccessResponse(response, "Post created successfully"));
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error creating Facebook post");
            return StatusCode(503, ApiResponse<CreatePostResponse>.ErrorResponse(
                "Failed to create post on Facebook. Please try again later.",
                "FACEBOOK_API_ERROR",
                503));
        }
    }

    [HttpGet("posts/{postId}/comments")]
    [ProducesResponseType(typeof(ApiResponse<List<FacebookComment>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<List<FacebookComment>>>> GetComments(string postId, [FromQuery] int limit = 50)
    {
        if (limit < 1 || limit > 100)
        {
            return BadRequest(ApiResponse<List<FacebookComment>>.ErrorResponse(
                "Limit must be between 1 and 100.",
                "VALIDATION_ERROR",
                400));
        }

        _logger.LogInformation("Getting comments for post: {PostId}", postId);

        var comments = await _facebookService.GetCommentsAsync(postId, limit);

        return Ok(ApiResponse<List<FacebookComment>>.SuccessResponse(comments, $"Retrieved {comments.Count} comments"));
    }

    [HttpPost("comments/{commentId}/hide")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse>> HideComment(string commentId)
    {
        _logger.LogInformation("Hiding comment {CommentId} by admin: {User}", commentId, User.Identity?.Name);

        var success = await _facebookService.HideCommentAsync(commentId);

        if (!success)
        {
            return BadRequest(ApiResponse.ErrorResponse(
                "Failed to hide comment. It may not exist or you may not have permission.",
                "HIDE_FAILED",
                400));
        }

        return Ok(ApiResponse.SuccessResponse("Comment hidden successfully"));
    }

    [HttpPost("comments/{commentId}/reply")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse>> ReplyToComment(string commentId, [FromBody] ReplyRequest request)
    {
        if (string.IsNullOrEmpty(request.Message))
        {
            return BadRequest(ApiResponse.ErrorResponse(
                "Message is required.",
                "VALIDATION_ERROR",
                400));
        }

        _logger.LogInformation("Replying to comment {CommentId} by admin: {User}", commentId, User.Identity?.Name);

        var success = await _facebookService.ReplyToCommentAsync(commentId, request.Message);

        if (!success)
        {
            return BadRequest(ApiResponse.ErrorResponse(
                "Failed to reply to comment.",
                "REPLY_FAILED",
                400));
        }

        return Ok(ApiResponse.SuccessResponse("Reply sent successfully"));
    }
}

public class ReplyRequest
{
    public string Message { get; set; } = string.Empty;
}
