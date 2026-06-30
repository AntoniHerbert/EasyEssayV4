using EasyEssay.Application.DTOs;
using EasyEssay.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EasyEssay.Api.Controllers;

[ApiController, Route("api/friendships"), Authorize]
public class FriendshipController : ControllerBase
{
    private readonly FriendshipService _service;
    private string UserId => User.FindFirst("userId")!.Value;
    public FriendshipController(FriendshipService service) => _service = service;

    [HttpGet("{userId}")]
    public async Task<IActionResult> Get(string userId, [FromQuery] string? status)
    {
        try { return Ok(await _service.GetFriendshipsAsync(userId, UserId, status)); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateFriendshipRequest req)
    {
        try { return StatusCode(201, await _service.CreateFriendRequestAsync(UserId, req.AddresseeId)); }
        catch (InvalidOperationException ex) when (ex.Message == "CANNOT_ADD_SELF") { return BadRequest(new { message = "Cannot add yourself" }); }
        catch (InvalidOperationException ex) when (ex.Message == "FRIENDSHIP_ALREADY_EXISTS") { return Conflict(new { message = "Already exists" }); }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateFriendshipRequest req)
    {
        try { return Ok(await _service.UpdateFriendshipStatusAsync(id, UserId, req.Status)); }
        catch (KeyNotFoundException) { return NotFound(new { message = "Friendship not found" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }
}

[ApiController, Route("api/messages"), Authorize]
public class MessageController : ControllerBase
{
    private readonly MessageService _service;
    private string UserId => User.FindFirst("userId")!.Value;
    public MessageController(MessageService service) => _service = service;

    [HttpGet("{userId}")]
    public async Task<IActionResult> Get(string userId, [FromQuery] bool unreadOnly = false)
    {
        try { return Ok(await _service.GetUserMessagesAsync(userId, UserId, unreadOnly)); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }

    [HttpPost]
    public async Task<IActionResult> Send([FromBody] CreateMessageRequest req)
    {
        try { return StatusCode(201, await _service.SendMessageAsync(UserId, req.ToUserId, req.Message, req.Type, req.RelatedEssayId)); }
        catch (InvalidOperationException) { return BadRequest(new { message = "Cannot send to yourself" }); }
    }

    [HttpPatch("{id}/read")]
    public async Task<IActionResult> MarkAsRead(string id)
    {
        try { return Ok(await _service.MarkAsReadAsync(id, UserId)); }
        catch (KeyNotFoundException) { return NotFound(new { message = "Message not found" }); }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }
}
