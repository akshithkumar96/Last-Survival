# Last Survival - Multiplayer FPS Server

A comprehensive ASP.NET Core backend server for a multiplayer first-person shooter game with real-time synchronization, matchmaking, and authentication.

## Features

- **Authentication System**: JWT-based user registration and login
- **Matchmaking**: Create and join game rooms with player limits
- **Real-time Communication**: SignalR hubs for live game synchronization
- **Player Movement Sync**: Real-time position and rotation updates
- **Health System**: Player health synchronization and damage handling
- **Weapon System**: Primary (melee) and Secondary (ranged) weapon support
- **Game State Management**: Room status tracking and game lifecycle

## Project Structure

```
LastSurvivalServer/
├── Controllers/
│   ├── AuthController.cs          # Authentication endpoints
│   └── GameController.cs          # Game room management
├── Data/
│   └── GameDbContext.cs           # Entity Framework context
├── DTOs/
│   ├── AuthDTOs.cs                # Authentication data transfer objects
│   └── GameDTOs.cs                # Game data transfer objects
├── Hubs/
│   └── GameHub.cs                 # SignalR hub for real-time communication
├── Models/
│   ├── User.cs                    # User model
│   ├── GameRoom.cs                # Game room model
│   ├── Player.cs                  # Player model
│   └── Weapon.cs                  # Weapon model with types
├── Services/
│   ├── IAuthService.cs            # Authentication service interface
│   ├── AuthService.cs             # Authentication service implementation
│   ├── IMatchmakingService.cs     # Matchmaking service interface
│   ├── MatchmakingService.cs      # Matchmaking service implementation
│   ├── IGameService.cs            # Game logic service interface
│   └── GameService.cs             # Game logic service implementation
├── Program.cs                     # Application startup
├── appsettings.json              # Configuration
└── LastSurvivalServer.csproj     # Project file
```

## Setup Instructions

### Prerequisites
- .NET 8.0 SDK
- Visual Studio 2022 or VS Code
- SQL Server (optional, uses In-Memory database by default)

### Installation

1. **Clone and Navigate**
   ```bash
   cd LastSurvivalServer
   ```

2. **Restore Dependencies**
   ```bash
   dotnet restore
   ```

3. **Run the Server**
   ```bash
   dotnet run
   ```

The server will start on `https://localhost:5001` and `http://localhost:5000`

## API Endpoints

### Authentication
- `POST /api/auth/login` - User login
- `POST /api/auth/register` - User registration
- `POST /api/auth/validate` - Token validation

### Game Management
- `GET /api/game/rooms` - Get available rooms
- `POST /api/game/rooms` - Create new room
- `GET /api/game/rooms/{id}` - Get specific room
- `POST /api/game/rooms/join` - Join a room
- `POST /api/game/rooms/leave` - Leave current room
- `POST /api/game/rooms/{id}/start` - Start game
- `POST /api/game/rooms/{id}/end` - End game

### SignalR Hub
- **Endpoint**: `/gamehub`
- **Authentication**: JWT token via query parameter

## Unity Client Integration

### 1. Install SignalR Client
Add the SignalR client package to your Unity project:
```bash
Install-Package Microsoft.AspNetCore.SignalR.Client
```

### 2. Authentication Example
```csharp
public class AuthManager : MonoBehaviour
{
    private string baseUrl = "https://localhost:5001";
    
    public async Task<bool> Login(string username, string password)
    {
        var loginData = new
        {
            Username = username,
            Password = password
        };
        
        using var client = new HttpClient();
        var json = JsonUtility.ToJson(loginData);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        var response = await client.PostAsync($"{baseUrl}/api/auth/login", content);
        var result = await response.Content.ReadAsStringAsync();
        
        var authResponse = JsonUtility.FromJson<AuthResponse>(result);
        if (authResponse.Success)
        {
            PlayerPrefs.SetString("JWTToken", authResponse.Token);
            return true;
        }
        return false;
    }
}
```

### 3. SignalR Connection Example
```csharp
public class GameNetworkManager : MonoBehaviour
{
    private HubConnection connection;
    private string token;
    
    void Start()
    {
        token = PlayerPrefs.GetString("JWTToken");
        ConnectToServer();
    }
    
    private async void ConnectToServer()
    {
        connection = new HubConnectionBuilder()
            .WithUrl($"https://localhost:5001/gamehub?access_token={token}")
            .Build();
            
        // Register event handlers
        connection.On<PlayerMovementData>("PlayerPositionUpdated", OnPlayerPositionUpdated);
        connection.On<PlayerHealthData>("PlayerHealthUpdated", OnPlayerHealthUpdated);
        connection.On<WeaponFireData>("WeaponFired", OnWeaponFired);
        connection.On<string>("Error", OnError);
        
        await connection.StartAsync();
    }
    
    public async void UpdatePlayerPosition(Vector3 position, Vector3 rotation)
    {
        var movementData = new PlayerMovementData
        {
            PlayerId = GetCurrentPlayerId(),
            X = position.x,
            Y = position.y,
            Z = position.z,
            RotationX = rotation.x,
            RotationY = rotation.y,
            RotationZ = rotation.z,
            Timestamp = DateTime.UtcNow
        };
        
        await connection.InvokeAsync("UpdatePosition", movementData);
    }
    
    public async void FireWeapon(Vector3 startPos, Vector3 direction, string weaponName)
    {
        var fireData = new WeaponFireData
        {
            PlayerId = GetCurrentPlayerId(),
            WeaponName = weaponName,
            StartX = startPos.x,
            StartY = startPos.y,
            StartZ = startPos.z,
            DirectionX = direction.x,
            DirectionY = direction.y,
            DirectionZ = direction.z,
            Timestamp = DateTime.UtcNow
        };
        
        await connection.InvokeAsync("FireWeapon", fireData);
    }
}
```

### 4. Weapon System Integration
```csharp
public class WeaponManager : MonoBehaviour
{
    public async void EquipWeapon(string weaponName)
    {
        if (connection != null && connection.State == HubConnectionState.Connected)
        {
            await connection.InvokeAsync("EquipWeapon", weaponName);
        }
    }
    
    public async void FireWeapon()
    {
        var currentWeapon = GetCurrentWeapon();
        if (currentWeapon != null)
        {
            var startPos = weaponFirePoint.position;
            var direction = weaponFirePoint.forward;
            
            await connection.InvokeAsync("FireWeapon", new WeaponFireData
            {
                PlayerId = GetCurrentPlayerId(),
                WeaponName = currentWeapon.name,
                StartX = startPos.x,
                StartY = startPos.y,
                StartZ = startPos.z,
                DirectionX = direction.x,
                DirectionY = direction.y,
                DirectionZ = direction.z,
                Timestamp = DateTime.UtcNow
            });
        }
    }
}
```

## Weapon Types

### Primary Weapons (Melee)
- **Combat Knife**: High damage, short range, unlimited ammo
- Damage: 50, Range: 2.0m, Fire Rate: 1.0s

### Secondary Weapons (Ranged)
- **Pistol**: Medium damage, medium range, 12 rounds
- **Assault Rifle**: High damage, long range, 30 rounds
- **Shotgun**: Very high damage, short range, 8 rounds

## Configuration

Update `appsettings.json` to configure:
- JWT secret key
- Database connection strings
- CORS policies
- Logging levels

## Database

The project uses Entity Framework Core with In-Memory database by default. To use SQL Server:

1. Update connection string in `Program.cs`
2. Run migrations: `dotnet ef migrations add InitialCreate`
3. Update database: `dotnet ef database update`

## Security Features

- JWT token authentication
- Password hashing with BCrypt
- CORS configuration for Unity client
- Input validation and error handling

## Real-time Features

- Player position synchronization
- Health updates and damage events
- Weapon firing and equipment changes
- Room state management
- Player connection/disconnection handling

This server provides a complete backend solution for your Unity FPS multiplayer game with all the essential features for real-time gameplay synchronization.
