using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class PositionManager : MonoBehaviour
{
    [Header("Position Update Settings")]
    public float positionUpdateInterval = 0.1f;
    public float positionThreshold = 0.1f;
    public float rotationThreshold = 5f;
    
    [Header("Current Player Data")]
    public int playerId = -1;
    public Vector3 lastSentPosition;
    public Vector3 lastSentRotation;
    public float lastSentHealth = 100f;
    public bool isAlive = true;
    
    public static PositionManager Instance { get; private set; }
    
    public event Action<PlayerMovementData> OnPlayerPositionUpdated;
    public event Action<PlayerHealthData> OnPlayerHealthUpdated;
    public event Action<string> OnPositionError;
    
    private Transform playerTransform;
    private float lastUpdateTime;
    private bool isPositionUpdateEnabled = false;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void Start()
    {
        playerTransform = transform;
        lastSentPosition = playerTransform.position;
        lastSentRotation = playerTransform.eulerAngles;
    }
    
    private void Update()
    {
        if (isPositionUpdateEnabled && playerId != -1)
        {
            UpdatePlayerPosition();
        }
    }
    
    public void Initialize(int playerId)
    {
        this.playerId = playerId;
        isPositionUpdateEnabled = true;
    }
    
    public void SetPlayerTransform(Transform transform)
    {
        playerTransform = transform;
        lastSentPosition = playerTransform.position;
        lastSentRotation = playerTransform.eulerAngles;
    }
    
    public void UpdatePlayerPosition()
    {
        if (Time.time - lastUpdateTime < positionUpdateInterval)
            return;
        
        Vector3 currentPosition = playerTransform.position;
        Vector3 currentRotation = playerTransform.eulerAngles;
        
        bool positionChanged = Vector3.Distance(currentPosition, lastSentPosition) > positionThreshold;
        bool rotationChanged = Vector3.Distance(currentRotation, lastSentRotation) > rotationThreshold;
        
        if (positionChanged || rotationChanged)
        {
            SendPositionUpdate(currentPosition, currentRotation);
            lastSentPosition = currentPosition;
            lastSentRotation = currentRotation;
            lastUpdateTime = Time.time;
        }
    }
    
    public void UpdatePlayerHealth(float health, float maxHealth, bool isAlive, int? attackerId = null)
    {
        if (Mathf.Abs(health - lastSentHealth) > 0.1f || this.isAlive != isAlive)
        {
            SendHealthUpdate(health, maxHealth, isAlive, attackerId);
            lastSentHealth = health;
            this.isAlive = isAlive;
        }
    }
    
    public void ForcePositionUpdate()
    {
        if (playerId == -1) return;
        
        Vector3 currentPosition = playerTransform.position;
        Vector3 currentRotation = playerTransform.eulerAngles;
        
        SendPositionUpdate(currentPosition, currentRotation);
        lastSentPosition = currentPosition;
        lastSentRotation = currentRotation;
        lastUpdateTime = Time.time;
    }
    
    private void SendPositionUpdate(Vector3 position, Vector3 rotation)
    {
        var movementData = new PlayerMovementData
        {
            PlayerId = playerId,
            X = position.x,
            Y = position.y,
            Z = position.z,
            RotationX = rotation.x,
            RotationY = rotation.y,
            RotationZ = rotation.z,
            Timestamp = DateTime.UtcNow
        };
        
        OnPlayerPositionUpdated?.Invoke(movementData);
    }
    
    private void SendHealthUpdate(float health, float maxHealth, bool isAlive, int? attackerId)
    {
        var healthData = new PlayerHealthData
        {
            PlayerId = playerId,
            Health = health,
            MaxHealth = maxHealth,
            IsAlive = isAlive,
            AttackerId = attackerId
        };
        
        OnPlayerHealthUpdated?.Invoke(healthData);
    }
    
    public void SetPosition(Vector3 position, Vector3 rotation)
    {
        if (playerTransform != null)
        {
            playerTransform.position = position;
            playerTransform.eulerAngles = rotation;
            
            lastSentPosition = position;
            lastSentRotation = rotation;
        }
    }
    
    public void EnablePositionUpdates(bool enable)
    {
        isPositionUpdateEnabled = enable;
    }
    
    public void Respawn(Vector3 spawnPosition, Vector3 spawnRotation)
    {
        SetPosition(spawnPosition, spawnRotation);
        UpdatePlayerHealth(100f, 100f, true);
        isAlive = true;
    }
    
    public Vector3 GetCurrentPosition()
    {
        return playerTransform != null ? playerTransform.position : Vector3.zero;
    }
    
    public Vector3 GetCurrentRotation()
    {
        return playerTransform != null ? playerTransform.eulerAngles : Vector3.zero;
    }
}

[Serializable]
public class PlayerMovementData
{
    public int PlayerId;
    public float X;
    public float Y;
    public float Z;
    public float RotationX;
    public float RotationY;
    public float RotationZ;
    public DateTime Timestamp;
}

[Serializable]
public class PlayerHealthData
{
    public int PlayerId;
    public float Health;
    public float MaxHealth;
    public bool IsAlive;
    public int? AttackerId;
}
