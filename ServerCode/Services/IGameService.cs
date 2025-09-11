using LastSurvivalServer.DTOs;

namespace LastSurvivalServer.Services;

public interface IGameService
{
    Task<bool> UpdatePlayerPositionAsync(PlayerMovementData data);
    Task<bool> UpdatePlayerHealthAsync(PlayerHealthData data);
    Task<bool> EquipWeaponAsync(int playerId, string weaponName);
    Task<bool> FireWeaponAsync(WeaponFireData data);
    Task<List<PlayerMovementData>> GetPlayerPositionsAsync(int roomId);
    Task<Player?> GetPlayerAsync(int playerId);
    Task<bool> RespawnPlayerAsync(int playerId);
}
