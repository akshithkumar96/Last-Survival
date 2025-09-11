using Microsoft.EntityFrameworkCore;
using LastSurvivalServer.Data;
using LastSurvivalServer.DTOs;
using LastSurvivalServer.Models;

namespace LastSurvivalServer.Services;

public class GameService : IGameService
{
    private readonly GameDbContext _context;
    private readonly Dictionary<int, PlayerMovementData> _playerPositions = new();
    private readonly object _positionLock = new();

    public GameService(GameDbContext context)
    {
        _context = context;
    }

    public async Task<bool> UpdatePlayerPositionAsync(PlayerMovementData data)
    {
        var player = await _context.Players.FindAsync(data.PlayerId);
        if (player == null || !player.IsAlive)
            return false;

        lock (_positionLock)
        {
            _playerPositions[data.PlayerId] = data;
        }

        player.LastSeen = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdatePlayerHealthAsync(PlayerHealthData data)
    {
        var player = await _context.Players.FindAsync(data.PlayerId);
        if (player == null)
            return false;

        player.Health = Math.Max(0, data.Health);
        player.MaxHealth = data.MaxHealth;
        player.IsAlive = data.IsAlive;

        if (!data.IsAlive && data.AttackerId.HasValue)
        {
            var attacker = await _context.Players.FindAsync(data.AttackerId.Value);
            if (attacker != null)
            {
                attacker.Kills++;
                attacker.Score += 100;
            }
            player.Deaths++;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> EquipWeaponAsync(int playerId, string weaponName)
    {
        var player = await _context.Players
            .Include(p => p.Weapons)
            .FirstOrDefaultAsync(p => p.Id == playerId);

        if (player == null || !player.IsAlive)
            return false;

        if (WeaponData.DefaultWeapons.TryGetValue(weaponName, out var weaponTemplate))
        {
            var existingWeapon = player.Weapons.FirstOrDefault(w => w.Name == weaponName);
            if (existingWeapon != null)
            {
                foreach (var w in player.Weapons)
                {
                    w.IsEquipped = false;
                }
                existingWeapon.IsEquipped = true;
            }
            else
            {
                var newWeapon = new Weapon
                {
                    Name = weaponTemplate.Name,
                    Type = weaponTemplate.Type,
                    Damage = weaponTemplate.Damage,
                    AmmoCount = weaponTemplate.AmmoCount,
                    MaxAmmo = weaponTemplate.MaxAmmo,
                    FireRate = weaponTemplate.FireRate,
                    Range = weaponTemplate.Range,
                    IsEquipped = true,
                    PlayerId = playerId
                };

                foreach (var w in player.Weapons)
                {
                    w.IsEquipped = false;
                }

                player.Weapons.Add(newWeapon);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        return false;
    }

    public async Task<bool> FireWeaponAsync(WeaponFireData data)
    {
        var player = await _context.Players
            .Include(p => p.Weapons)
            .FirstOrDefaultAsync(p => p.Id == data.PlayerId);

        if (player == null || !player.IsAlive)
            return false;

        var weapon = player.Weapons.FirstOrDefault(w => w.Name == data.WeaponName && w.IsEquipped);
        if (weapon == null)
            return false;

        if (weapon.AmmoCount > 0)
        {
            weapon.AmmoCount--;
        }
        else if (weapon.AmmoCount != -1)
        {
            return false;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<PlayerMovementData>> GetPlayerPositionsAsync(int roomId)
    {
        var players = await _context.Players
            .Where(p => p.GameRoomId == roomId && p.IsAlive)
            .ToListAsync();

        var positions = new List<PlayerMovementData>();
        
        lock (_positionLock)
        {
            foreach (var player in players)
            {
                if (_playerPositions.TryGetValue(player.Id, out var position))
                {
                    positions.Add(position);
                }
            }
        }

        return positions;
    }

    public async Task<Player?> GetPlayerAsync(int playerId)
    {
        return await _context.Players
            .Include(p => p.User)
            .Include(p => p.Weapons)
            .FirstOrDefaultAsync(p => p.Id == playerId);
    }

    public async Task<bool> RespawnPlayerAsync(int playerId)
    {
        var player = await _context.Players.FindAsync(playerId);
        if (player == null)
            return false;

        player.Health = player.MaxHealth;
        player.IsAlive = true;
        player.LastSeen = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }
}
