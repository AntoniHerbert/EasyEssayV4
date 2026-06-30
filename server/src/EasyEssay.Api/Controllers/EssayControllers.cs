using EasyEssay.Application.DTOs;
using EasyEssay.Application.Interfaces;
using EasyEssay.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EasyEssay.Api.Controllers;

[ApiController, Route("api/essays"), Authorize]
public class EssayController : ControllerBase
{
    private readonly EssayService _essayService;
    private readonly EssayLikeService _likeService;
    private readonly ReviewService _reviewService;
    private readonly AiService _aiService;
    private readonly IReviewRepository _reviewRepo;
    private readonly ProfileService _profileService;
    private string UserId => User.FindFirst("userId")!.Value;

    public EssayController(EssayService essayService, EssayLikeService likeService, ReviewService reviewService, AiService aiService, IReviewRepository reviewRepo, ProfileService profileService)
    { _essayService = essayService; _likeService = likeService; _reviewService = reviewService; _aiService = aiService; _reviewRepo = reviewRepo; _profileService = profileService; }

    [HttpGet]
    public async Task<IActionResult> GetEssays([FromQuery] bool? isPublic, [FromQuery] string? authorId, [FromQuery] string? excludeAuthorId,
        [FromQuery] string? q, [FromQuery] string? status, [FromQuery] string? communityId, [FromQuery] string? topicId, [FromQuery] string? cursor)
    {
        var filter = new EssayFilter { IsPublic = isPublic, AuthorId = authorId, ExcludeAuthorId = excludeAuthorId, SearchQuery = q, StatusFilter = status, CommunityId = communityId, TopicId = topicId };
        var (essays, nextCursor) = await _essayService.GetEssaysAsync(filter, cursor, UserId);
        var flat = essays.Select(e => new {
            e.Essay.Id, e.Essay.Title, e.Essay.Content, e.Essay.AuthorId, e.Essay.AuthorName,
            e.Essay.WordCount, e.Essay.IsPublic, e.Essay.EssayType, e.Essay.IsAnalyzed,
            e.Essay.Rubric, e.Essay.RubricName, e.Essay.CreatedAt, e.Essay.UpdatedAt,
            e.Essay.ReviewCount, e.Essay.AverageScore,
            e.CommunityId, e.CommunityName, e.TopicTitle, e.Source
        });
        return Ok(new { data = flat, nextCursor });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        try
        {
            var e = await _essayService.GetEssayAsync(id, UserId);
            var stats = await _reviewRepo.GetEssayStatsAsync(id);
            return Ok(new { e!.Essay.Id, e.Essay.Title, e.Essay.Content, e.Essay.AuthorId, e.Essay.AuthorName, e.Essay.WordCount, e.Essay.IsPublic, e.Essay.EssayType, e.Essay.IsAnalyzed, e.Essay.Rubric, e.Essay.RubricName, e.Essay.CreatedAt, e.Essay.UpdatedAt, e.CommunityId, e.CommunityName, e.TopicTitle, e.Source, reviewCount = stats.Count, averageScore = (double)stats.Average });
        }
        catch (KeyNotFoundException) { return NotFound(new { message = "Essay not found" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEssayRequest req) => StatusCode(201, await _essayService.CreateAsync(UserId, req));

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateEssayRequest req)
    {
        try { var r = await _essayService.UpdateAsync(id, UserId, req); return r != null ? Ok(r) : NotFound(new { message = "Essay not found" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        try { await _essayService.DeleteAsync(id, UserId); return NoContent(); }
        catch (KeyNotFoundException) { return NotFound(new { message = "Essay not found" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpGet("{id}/likes")]
    public async Task<IActionResult> GetLikes(string id) => Ok(await _likeService.GetLikesAsync(id, UserId));

    [HttpPost("{id}/like")]
    public async Task<IActionResult> ToggleLike(string id)
    {
        try { return Ok(await _likeService.ToggleLikeAsync(id, UserId)); }
        catch (KeyNotFoundException) { return NotFound(new { message = "Essay not found" }); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpPost("{id}/analyze")]
    public async Task<IActionResult> Analyze(string id, [FromBody] AnalyzeRequest req)
    {
        try
        {
            await _aiService.AnalyzeEssayAsync(id, req.Language);
            var review = await _reviewRepo.GetByEssayAndReviewerAsync(id, "AI");
            return Ok(review);
        }
        catch (KeyNotFoundException) { return NotFound(new { message = "Essay not found" }); }
    }

    [HttpPost("batch-analyze")]
    public async Task<IActionResult> BatchAnalyze()
    {
        var stats = await _aiService.BatchAnalyzeAsync();
        return Ok(new { message = "Batch analysis complete", stats.Total, stats.Success, stats.Failed, stats.Skipped });
    }

    [HttpGet("{id}/peer-reviews")]
    public async Task<IActionResult> GetPeerReviews(string id, [FromQuery] string? cursor)
    {
        var (reviews, next) = await _reviewService.GetByEssayIdAsync(id, cursor);
        var reviewerIds = reviews.Select(r => r.ReviewerId).Where(rid => rid != "AI").Distinct().ToList();
        var profileLookup = new Dictionary<string, string>();
        foreach (var rid in reviewerIds)
        {
            var profile = await _profileService.GetByUserIdAsync(rid);
            if (profile != null) profileLookup[rid] = profile.DisplayName;
        }
        var enriched = reviews.Select(r => new {
            r.Id, r.EssayId, r.ReviewerId,
            r.GrammarScore, r.StyleScore, r.ClarityScore,
            r.StructureScore, r.ContentScore, r.ResearchScore,
            r.OverallScore, r.RubricScores, r.Corrections,
            r.ReviewComment, r.IsSubmitted, r.CreatedAt, r.UpdatedAt,
            reviewerName = r.ReviewerId == "AI" ? "AI" : profileLookup.GetValueOrDefault(r.ReviewerId, "Anonymous")
        });
        return Ok(new { data = enriched, nextCursor = next });
    }

    [HttpPost("{id}/peer-reviews")]
    public async Task<IActionResult> CreatePeerReview(string id, [FromBody] CreatePeerReviewRequest req)
    {
        try
        {
            var (review, isNew) = await _reviewService.CreateAsync(id, UserId, req);
            return isNew ? StatusCode(201, review) : Ok(review);
        }
        catch (KeyNotFoundException) { return NotFound(new { message = "Essay not found" }); }
        catch (InvalidOperationException ex) { return StatusCode(403, new { message = ex.Message }); }
    }
}

[ApiController, Route("api/peer-reviews"), Authorize]
public class PeerReviewController : ControllerBase
{
    private readonly ReviewService _reviewService;
    private string UserId => User.FindFirst("userId")!.Value;
    public PeerReviewController(ReviewService reviewService) => _reviewService = reviewService;

    [HttpPatch("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdatePeerReviewRequest req)
    {
        try { return Ok(await _reviewService.UpdateAsync(id, UserId, req)); }
        catch (KeyNotFoundException) { return NotFound(new { message = "Review not found" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpGet("{id}/likes")]
    public async Task<IActionResult> GetLikes(string id) => Ok(await _reviewService.GetLikeStatusAsync(id, UserId));

    [HttpPost("{id}/likes")]
    public async Task<IActionResult> ToggleLike(string id) => Ok(await _reviewService.ToggleLikeAsync(id, UserId));

    [HttpPost("{id}/corrections")]
    public async Task<IActionResult> AddCorrection(string id, [FromBody] AddCorrectionRequest req)
    {
        try { return Ok(await _reviewService.AddCorrectionAsync(id, UserId, req)); }
        catch (KeyNotFoundException) { return NotFound(new { message = "Review not found" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden: You cannot add corrections to this review" }); }
        catch (InvalidOperationException) { return BadRequest(new { message = "Cannot add corrections to a submitted review" }); }
    }
}
