using EasyEssay.Application.DTOs;
using EasyEssay.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EasyEssay.Api.Controllers;

[ApiController, Route("api/explore")]
public class ExploreController : ControllerBase
{
    private readonly ExploreService _service;
    private readonly ProfileService _profileService;
    private string? OptionalUserId => User.FindFirst("userId")?.Value;
    private string UserId => User.FindFirst("userId")!.Value;

    public ExploreController(ExploreService service, ProfileService profileService)
    { _service = service; _profileService = profileService; }

    [HttpGet]
    public async Task<IActionResult> GetFeed([FromQuery] string? type, [FromQuery] string? authorId, [FromQuery] int limit = 20, [FromQuery] string? cursor = null, [FromQuery] string? q = null)
    {
        var (items, nextCursor) = await _service.GetFeedAsync(OptionalUserId, type, authorId, limit, cursor, q);
        return Ok(new { items, nextCursor });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetItem(string id)
    {
        var item = await _service.GetItemAsync(id, OptionalUserId);
        return item != null ? Ok(item) : NotFound(new { message = "Item not found" });
    }

    [Authorize, HttpGet("saved")]
    public async Task<IActionResult> GetSaved() => Ok(new { items = await _service.GetSavedItemsAsync(UserId), nextCursor = (string?)null });

    [Authorize, HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateExploreItemRequest req)
    {
        var profile = await _profileService.GetByUserIdAsync(UserId);
        var authorName = profile?.DisplayName ?? "Anonymous";
        return StatusCode(201, await _service.CreateItemAsync(UserId, authorName, req));
    }

    [Authorize, HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        try { await _service.DeleteItemAsync(id, UserId); return Ok(new { message = "Item deleted" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Unauthorized" }); }
    }

    [Authorize, HttpPost("{id}/like")]
    public async Task<IActionResult> ToggleLike(string id)
    {
        var item = await _service.GetItemAsync(id, null);
        if (item == null) return NotFound(new { message = "Item not found" });
        return Ok(new { isLiked = await _service.ToggleLikeAsync(id, UserId) });
    }

    [Authorize, HttpPost("{id}/save")]
    public async Task<IActionResult> ToggleSave(string id)
    {
        var item = await _service.GetItemAsync(id, null);
        if (item == null) return NotFound(new { message = "Item not found" });
        return Ok(new { isSaved = await _service.ToggleSaveAsync(id, UserId) });
    }
}
