using EasyEssay.Application.DTOs;
using EasyEssay.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EasyEssay.Api.Controllers;

[ApiController, Route("/")]
public class CommunityController : ControllerBase
{
    private readonly CommunityService _service;
    private string UserId => User.FindFirst("userId")!.Value;
    public CommunityController(CommunityService service) => _service = service;

    [HttpGet("api/communities")]
    public async Task<IActionResult> GetAll([FromQuery] string? userId, [FromQuery] int limit = 20, [FromQuery] string? cursor = null, [FromQuery] string? q = null)
    {
        var communities = await _service.GetCommunitiesAsync(userId, limit, cursor, q);
        return Ok(new { data = communities, nextCursor = communities.Count == limit ? communities[^1].CreatedAt.ToString("O") : (string?)null });
    }

    [HttpGet("api/communities/{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var c = await _service.GetCommunityAsync(id);
        return c != null ? Ok(c) : NotFound(new { message = "Community not found" });
    }

    [Authorize, HttpPost("api/communities")]
    public async Task<IActionResult> Create([FromBody] CreateCommunityRequest req) => StatusCode(201, await _service.CreateAsync(UserId, req));

    [Authorize, HttpPut("api/communities/{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateCommunityRequest req)
    {
        try { return Ok(await _service.UpdateAsync(id, UserId, req)); }
        catch (KeyNotFoundException) { return NotFound(new { message = "Not found" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [Authorize, HttpDelete("api/communities/{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        try { await _service.DeleteAsync(id, UserId); return NoContent(); }
        catch (KeyNotFoundException) { return NotFound(new { message = "Not found" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpGet("api/communities/{id}/members")]
    public async Task<IActionResult> GetMembers(string id) => Ok(await _service.GetMembersAsync(id) ?? new());

    [Authorize, HttpPost("api/communities/{id}/join")]
    public async Task<IActionResult> Join(string id)
    {
        try { return StatusCode(201, await _service.JoinAsync(id, UserId)); }
        catch (KeyNotFoundException) { return NotFound(new { message = "Not found" }); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [Authorize, HttpPost("api/communities/{id}/leave")]
    public async Task<IActionResult> Leave(string id)
    {
        try { await _service.LeaveAsync(id, UserId); return Ok(new { message = "Left community" }); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [Authorize, HttpPost("api/communities/{id}/transfer-leadership")]
    public async Task<IActionResult> Transfer(string id, [FromBody] TransferLeadershipRequest req)
    {
        try { await _service.TransferLeadershipAsync(id, UserId, req.NewLeaderId); return Ok(new { message = "Leadership transferred" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
        catch (InvalidOperationException) { return NotFound(new { message = "New leader must be a member" }); }
    }

    [Authorize, HttpPost("api/communities/{id}/members/{targetUserId}/promote")]
    public async Task<IActionResult> Promote(string id, string targetUserId) => Ok(await _service.UpdateMemberRoleAsync(id, UserId, targetUserId, "leader"));

    [Authorize, HttpPost("api/communities/{id}/members/{targetUserId}/demote")]
    public async Task<IActionResult> Demote(string id, string targetUserId)
    {
        try { return Ok(await _service.UpdateMemberRoleAsync(id, UserId, targetUserId, "member")); }
        catch (InvalidOperationException) { return BadRequest(new { message = "Cannot demote owner" }); }
    }

    [Authorize, HttpGet("api/communities/{id}/join-requests")]
    public async Task<IActionResult> GetJoinRequests(string id)
    {
        try { return Ok(await _service.GetJoinRequestsAsync(id, UserId)); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [Authorize, HttpPost("api/communities/{id}/join-requests/{requestId}/{action}")]
    public async Task<IActionResult> Respond(string id, string requestId, string action)
    {
        if (action != "approve" && action != "reject") return BadRequest(new { message = "Invalid action" });
        try { return Ok(await _service.RespondJoinRequestAsync(id, UserId, requestId, action)); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpGet("api/communities/{id}/topics")]
    public async Task<IActionResult> GetTopics(string id) => Ok(await _service.GetTopicsAsync(id) ?? new());

    [Authorize, HttpPost("api/communities/{id}/topics")]
    public async Task<IActionResult> CreateTopic(string id, [FromBody] CreateTopicRequest req)
    {
        try { return StatusCode(201, await _service.CreateTopicAsync(UserId, id, req)); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpGet("api/topics/{id}")]
    public async Task<IActionResult> GetTopic(string id)
    {
        var t = await _service.GetTopicAsync(id);
        return t != null ? Ok(t) : NotFound(new { message = "Topic not found" });
    }

    [Authorize, HttpPatch("api/topics/{id}")]
    public async Task<IActionResult> UpdateTopic(string id, [FromBody] UpdateTopicRequest req)
    {
        try { return Ok(await _service.UpdateTopicAsync(id, UserId, req)); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpGet("api/topics/{id}/submissions")]
    public async Task<IActionResult> GetSubmissions(string id) => Ok(await _service.GetSubmissionsAsync(id, "community") ?? new());

    [Authorize, HttpPost("api/topics/{id}/submissions")]
    public async Task<IActionResult> CreateSubmission(string id, [FromBody] CreateSubmissionRequest req)
    {
        try { return StatusCode(201, await _service.CreateSubmissionAsync(UserId, id, "community", req)); }
        catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [Authorize, HttpPost("api/explore/{id}/submissions")]
    public async Task<IActionResult> CreateExploreSubmission(string id, [FromBody] CreateSubmissionRequest req)
        => StatusCode(201, await _service.CreateSubmissionAsync(UserId, id, "explore", req));

    [Authorize, HttpPatch("api/submissions/{id}/review")]
    public async Task<IActionResult> ReviewSubmission(string id) => Ok(await _service.MarkSubmissionReviewedAsync(id, UserId));

    [Authorize, HttpGet("api/user/communities")]
    public async Task<IActionResult> GetUserCommunities() => Ok(await _service.GetUserCommunitiesWithDetailsAsync(UserId));

    [Authorize, HttpGet("api/user/pending-requests")]
    public async Task<IActionResult> GetPendingRequests() => Ok(await _service.GetUserPendingRequestsAsync(UserId) ?? new());
}
