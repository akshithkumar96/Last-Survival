using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LastSurvivalServer.DTOs;
using LastSurvivalServer.Services;

namespace LastSurvivalServer.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class GameController : ControllerBase
{
    private readonly IMatchmakingService _matchmakingService;
    private readonly IAuthService _authService;

    public GameController(IMatchmakingService matchmakingService, IAuthService authService)
    {
        _matchmakingService = matchmakingService;
        _authService = authService;
    }

    [HttpPost("rooms")]
    public async Task<ActionResult<RoomResponse>> CreateRoom([FromBody] CreateRoomRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var userId = await GetCurrentUserId();
            var room = await _matchmakingService.CreateRoomAsync(request, userId);
            return Ok(room);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("rooms")]
    public async Task<ActionResult<List<RoomResponse>>> GetAvailableRooms()
    {
        var rooms = await _matchmakingService.GetAvailableRoomsAsync();
        return Ok(rooms);
    }

    [HttpGet("rooms/{roomId}")]
    public async Task<ActionResult<RoomResponse>> GetRoom(int roomId)
    {
        var room = await _matchmakingService.GetRoomByIdAsync(roomId);
        if (room == null)
            return NotFound();

        return Ok(room);
    }

    [HttpPost("rooms/join")]
    public async Task<ActionResult<RoomResponse>> JoinRoom([FromBody] JoinRoomRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var userId = await GetCurrentUserId();
            var room = await _matchmakingService.JoinRoomAsync(request, userId, string.Empty);
            return Ok(room);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("rooms/leave")]
    public async Task<ActionResult> LeaveRoom()
    {
        try
        {
            var userId = await GetCurrentUserId();
            var success = await _matchmakingService.LeaveRoomAsync(userId);
            
            if (success)
                return Ok();
            else
                return BadRequest("Failed to leave room");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("rooms/{roomId}/start")]
    public async Task<ActionResult> StartGame(int roomId)
    {
        try
        {
            var userId = await GetCurrentUserId();
            var success = await _matchmakingService.StartGameAsync(roomId, userId);
            
            if (success)
                return Ok();
            else
                return BadRequest("Failed to start game");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("rooms/{roomId}/end")]
    public async Task<ActionResult> EndGame(int roomId)
    {
        try
        {
            var userId = await GetCurrentUserId();
            var success = await _matchmakingService.EndGameAsync(roomId, userId);
            
            if (success)
                return Ok();
            else
                return BadRequest("Failed to end game");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    private async Task<int> GetCurrentUserId()
    {
        var token = Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();
        if (string.IsNullOrEmpty(token))
            throw new UnauthorizedAccessException("No token provided");

        return await _authService.GetUserIdFromTokenAsync(token);
    }
}
