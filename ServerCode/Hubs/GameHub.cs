using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using LastSurvivalServer.DTOs;
using LastSurvivalServer.Services;

namespace LastSurvivalServer.Hubs;

[Authorize]
public class GameHub : Hub
{
    private readonly IGameService _gameService;
    private readonly IMatchmakingService _matchmakingService;
    private readonly IAuthService _authService;
    private static readonly Dictionary<string, int> _connectionToPlayer = new();
    private static readonly Dictionary<int, string> _playerToConnection = new();

    public GameHub(IGameService gameService, IMatchmakingService matchmakingService, IAuthService authService)
    {
        _gameService = gameService;
        _matchmakingService = matchmakingService;
        _authService = authService;
    }

    public override async Task OnConnectedAsync()
    {
        try
        {
            var userId = await _authService.GetUserIdFromTokenAsync(Context.GetHttpContext()?.Request.Query["access_token"].FirstOrDefault() ?? "");
            var player = await _gameService.GetPlayerAsync(userId);
            
            if (player != null)
            {
                _connectionToPlayer[Context.ConnectionId] = player.Id;
                _playerToConnection[player.Id] = Context.ConnectionId;
                
                await Groups.AddToGroupAsync(Context.ConnectionId, $"Room_{player.GameRoomId}");
                await Clients.Group($"Room_{player.GameRoomId}").SendAsync("PlayerConnected", player.Id, player.PlayerName);
            }
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Connection failed: {ex.Message}");
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (_connectionToPlayer.TryGetValue(Context.ConnectionId, out var playerId))
        {
            _connectionToPlayer.Remove(Context.ConnectionId);
            _playerToConnection.Remove(playerId);
            
            var player = await _gameService.GetPlayerAsync(playerId);
            if (player != null)
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Room_{player.GameRoomId}");
                await Clients.Group($"Room_{player.GameRoomId}").SendAsync("PlayerDisconnected", playerId, player.PlayerName);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinRoom(int roomId)
    {
        try
        {
            var userId = await _authService.GetUserIdFromTokenAsync(Context.GetHttpContext()?.Request.Query["access_token"].FirstOrDefault() ?? "");
            var room = await _matchmakingService.JoinRoomAsync(new JoinRoomRequest { RoomId = roomId }, userId, Context.ConnectionId);
            
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Room_{roomId}");
            await Clients.Group($"Room_{roomId}").SendAsync("RoomUpdated", room);
            await Clients.Caller.SendAsync("JoinedRoom", room);
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to join room: {ex.Message}");
        }
    }

    public async Task LeaveRoom()
    {
        try
        {
            var userId = await _authService.GetUserIdFromTokenAsync(Context.GetHttpContext()?.Request.Query["access_token"].FirstOrDefault() ?? "");
            var success = await _matchmakingService.LeaveRoomAsync(userId);
            
            if (success)
            {
                await Clients.Caller.SendAsync("LeftRoom");
            }
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to leave room: {ex.Message}");
        }
    }

    public async Task StartGame(int roomId)
    {
        try
        {
            var userId = await _authService.GetUserIdFromTokenAsync(Context.GetHttpContext()?.Request.Query["access_token"].FirstOrDefault() ?? "");
            var success = await _matchmakingService.StartGameAsync(roomId, userId);
            
            if (success)
            {
                await Clients.Group($"Room_{roomId}").SendAsync("GameStarted");
            }
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to start game: {ex.Message}");
        }
    }

    public async Task UpdatePosition(PlayerMovementData data)
    {
        try
        {
            var success = await _gameService.UpdatePlayerPositionAsync(data);
            if (success)
            {
                var player = await _gameService.GetPlayerAsync(data.PlayerId);
                if (player != null)
                {
                    await Clients.OthersInGroup($"Room_{player.GameRoomId}").SendAsync("PlayerPositionUpdated", data);
                }
            }
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to update position: {ex.Message}");
        }
    }

    public async Task UpdateHealth(PlayerHealthData data)
    {
        try
        {
            var success = await _gameService.UpdatePlayerHealthAsync(data);
            if (success)
            {
                var player = await _gameService.GetPlayerAsync(data.PlayerId);
                if (player != null)
                {
                    await Clients.Group($"Room_{player.GameRoomId}").SendAsync("PlayerHealthUpdated", data);
                }
            }
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to update health: {ex.Message}");
        }
    }

    public async Task EquipWeapon(string weaponName)
    {
        try
        {
            var userId = await _authService.GetUserIdFromTokenAsync(Context.GetHttpContext()?.Request.Query["access_token"].FirstOrDefault() ?? "");
            var player = await _gameService.GetPlayerAsync(userId);
            
            if (player != null)
            {
                var success = await _gameService.EquipWeaponAsync(player.Id, weaponName);
                if (success)
                {
                    await Clients.Group($"Room_{player.GameRoomId}").SendAsync("WeaponEquipped", player.Id, weaponName);
                }
            }
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to equip weapon: {ex.Message}");
        }
    }

    public async Task FireWeapon(WeaponFireData data)
    {
        try
        {
            var success = await _gameService.FireWeaponAsync(data);
            if (success)
            {
                var player = await _gameService.GetPlayerAsync(data.PlayerId);
                if (player != null)
                {
                    await Clients.OthersInGroup($"Room_{player.GameRoomId}").SendAsync("WeaponFired", data);
                }
            }
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to fire weapon: {ex.Message}");
        }
    }

    public async Task Respawn()
    {
        try
        {
            var userId = await _authService.GetUserIdFromTokenAsync(Context.GetHttpContext()?.Request.Query["access_token"].FirstOrDefault() ?? "");
            var player = await _gameService.GetPlayerAsync(userId);
            
            if (player != null)
            {
                var success = await _gameService.RespawnPlayerAsync(player.Id);
                if (success)
                {
                    await Clients.Group($"Room_{player.GameRoomId}").SendAsync("PlayerRespawned", player.Id);
                }
            }
        }
        catch (Exception ex)
        {
            await Clients.Caller.SendAsync("Error", $"Failed to respawn: {ex.Message}");
        }
    }
}
