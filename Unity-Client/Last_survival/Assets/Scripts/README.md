# Last Survival - Unity Client Scripts

This folder contains the Unity client scripts that provide authentication, room management, and position verification functionality for the Last Survival game.

## Scripts Overview

### Core Managers

1. **AuthenticationManager.cs**
   - Handles user login, registration, and token validation
   - Manages authentication state and credentials
   - Communicates with the server's AuthController

2. **RoomManager.cs**
   - Manages room creation, joining, and leaving
   - Handles room listing and game state management
   - Communicates with the server's GameController

3. **PositionManager.cs**
   - Handles player position and rotation updates
   - Manages health updates and respawn functionality
   - Optimizes network traffic with position thresholds

4. **NetworkManager.cs**
   - Manages SignalR connection to the game server
   - Handles real-time communication with GameHub
   - Processes incoming game events and updates

5. **GameManager.cs**
   - Coordinates all other managers
   - Manages overall game state
   - Handles state transitions and events

### UI and Player Scripts

6. **UIController.cs**
   - Provides UI for authentication, lobby, and game
   - Handles user input and displays game information
   - Manages UI state based on game state

7. **PlayerController.cs**
   - Controls player movement and actions
   - Handles health, respawn, and damage
   - Integrates with PositionManager for network updates

## Setup Instructions

### 1. Dependencies
Add these packages to your Unity project:
- **Newtonsoft.Json** (for JSON serialization)
- **Microsoft.AspNetCore.SignalR.Client** (for SignalR communication)

### 2. Scene Setup
1. Create empty GameObjects for each manager:
   - AuthenticationManager
   - RoomManager
   - PositionManager
   - NetworkManager
   - GameManager
   - UIController

2. Attach the corresponding scripts to each GameObject

3. Set up your UI elements and assign them to the UIController

### 3. Configuration
Update the server URLs in the managers to match your server:
- Default: `https://localhost:7000`
- Change in AuthenticationManager, RoomManager, and NetworkManager

### 4. Player Setup
1. Create a player GameObject with the PlayerController script
2. Add a Rigidbody component
3. Set up colliders for ground detection and interactions
4. Assign the player to the PositionManager

## Usage Examples

### Authentication
```csharp
// Login
GameManager.Instance.Login("username", "password");

// Register
GameManager.Instance.Register("username", "email@example.com", "password");

// Check if authenticated
bool isAuth = AuthenticationManager.Instance.IsAuthenticated();
```

### Room Management
```csharp
// Create room
GameManager.Instance.CreateRoom("My Room", "Map1", 10);

// Join room
GameManager.Instance.JoinRoom(roomId);

// Leave room
GameManager.Instance.LeaveRoom();

// Get available rooms
RoomManager.Instance.GetAvailableRooms();
```

### Position Updates
```csharp
// Position updates are automatic when PositionManager is enabled
// Force position update
PositionManager.Instance.ForcePositionUpdate();

// Update health
PositionManager.Instance.UpdatePlayerHealth(80f, 100f, true);

// Respawn player
PositionManager.Instance.Respawn(spawnPosition, spawnRotation);
```

### Network Communication
```csharp
// Connect to server
NetworkManager.Instance.Connect();

// Send position update
NetworkManager.Instance.UpdatePosition(movementData);

// Send health update
NetworkManager.Instance.UpdateHealth(healthData);

// Equip weapon
NetworkManager.Instance.EquipWeapon("rifle");
```

## Event System

All managers use C# events for communication:

### Authentication Events
- `OnLoginResult(bool success, string message)`
- `OnRegisterResult(bool success, string message)`
- `OnTokenValidationResult(bool isValid)`

### Room Events
- `OnRoomCreated(RoomResponse room)`
- `OnRoomJoined(RoomResponse room)`
- `OnRoomLeft()`
- `OnRoomsListUpdated(List<RoomResponse> rooms)`
- `OnGameStarted()`
- `OnGameEnded()`

### Network Events
- `OnConnected()`
- `OnDisconnected()`
- `OnPlayerConnected(int playerId, string playerName)`
- `OnPlayerDisconnected(int playerId, string playerName)`
- `OnPlayerPositionUpdated(PlayerMovementData data)`
- `OnPlayerHealthUpdated(PlayerHealthData data)`

### Position Events
- `OnPlayerPositionUpdated(PlayerMovementData data)`
- `OnPlayerHealthUpdated(PlayerHealthData data)`

## Data Structures

### PlayerMovementData
```csharp
public class PlayerMovementData
{
    public int PlayerId;
    public float X, Y, Z;
    public float RotationX, RotationY, RotationZ;
    public DateTime Timestamp;
}
```

### PlayerHealthData
```csharp
public class PlayerHealthData
{
    public int PlayerId;
    public float Health;
    public float MaxHealth;
    public bool IsAlive;
    public int? AttackerId;
}
```

### RoomResponse
```csharp
public class RoomResponse
{
    public int Id;
    public string Name;
    public string MapName;
    public int MaxPlayers;
    public int CurrentPlayers;
    public GameRoomStatus Status;
    public List<PlayerInfo> Players;
}
```

## Game States

The game uses a state machine with these states:
- **MainMenu**: Initial state, shows login/register UI
- **Lobby**: After authentication, shows room list and creation
- **InGame**: During active gameplay
- **GameOver**: After game ends

## Error Handling

All managers include error handling and will fire appropriate events:
- Network errors are logged and events are fired
- Authentication failures show user-friendly messages
- Room operations provide feedback on success/failure

## Performance Considerations

- Position updates are throttled based on `positionUpdateInterval`
- Position changes below `positionThreshold` are ignored
- Rotation changes below `rotationThreshold` are ignored
- Health updates only send when values change significantly

## Security Notes

- Tokens are stored in PlayerPrefs (consider using secure storage for production)
- All API calls include proper authorization headers
- Server-side validation should be implemented for all operations
