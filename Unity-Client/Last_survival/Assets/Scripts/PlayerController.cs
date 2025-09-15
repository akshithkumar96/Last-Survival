using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 100f;
    public float jumpForce = 5f;
    
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public bool isAlive = true;
    
    [Header("Input Settings")]
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode respawnKey = KeyCode.R;
    
    private Rigidbody rb;
    private bool isGrounded = true;
    private Vector3 lastPosition;
    private Vector3 lastRotation;
    
    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        
        currentHealth = maxHealth;
        lastPosition = transform.position;
        lastRotation = transform.eulerAngles;
        
        PositionManager.Instance.SetPlayerTransform(transform);
    }
    
    private void Update()
    {
        if (!isAlive) return;
        
        HandleMovement();
        HandleJump();
        HandleRespawn();
        UpdateHealth();
    }
    
    private void HandleMovement()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        
        Vector3 movement = new Vector3(horizontal, 0f, vertical) * moveSpeed * Time.deltaTime;
        transform.Translate(movement, Space.World);
        
        if (horizontal != 0f || vertical != 0f)
        {
            Vector3 lookDirection = new Vector3(horizontal, 0f, vertical);
            if (lookDirection.magnitude > 0.1f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }
    }
    
    private void HandleJump()
    {
        if (Input.GetKeyDown(jumpKey) && isGrounded)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isGrounded = false;
        }
    }
    
    private void HandleRespawn()
    {
        if (Input.GetKeyDown(respawnKey))
        {
            Respawn();
        }
    }
    
    private void UpdateHealth()
    {
        if (PositionManager.Instance != null)
        {
            PositionManager.Instance.UpdatePlayerHealth(currentHealth, maxHealth, isAlive);
        }
    }
    
    public void TakeDamage(float damage, int attackerId = -1)
    {
        if (!isAlive) return;
        
        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        
        if (currentHealth <= 0f)
        {
            Die();
        }
    }
    
    public void Heal(float amount)
    {
        if (!isAlive) return;
        
        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
    }
    
    private void Die()
    {
        isAlive = false;
        currentHealth = 0f;
        
        Debug.Log("Player died!");
    }
    
    public void Respawn()
    {
        currentHealth = maxHealth;
        isAlive = true;
        
        Vector3 spawnPosition = GetRandomSpawnPosition();
        Vector3 spawnRotation = Vector3.zero;
        
        transform.position = spawnPosition;
        transform.rotation = Quaternion.Euler(spawnRotation);
        
        if (PositionManager.Instance != null)
        {
            PositionManager.Instance.Respawn(spawnPosition, spawnRotation);
        }
        
        Debug.Log("Player respawned!");
    }
    
    private Vector3 GetRandomSpawnPosition()
    {
        float x = Random.Range(-10f, 10f);
        float z = Random.Range(-10f, 10f);
        return new Vector3(x, 1f, z);
    }
    
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = true;
        }
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("HealthPickup"))
        {
            Heal(25f);
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("DamageZone"))
        {
            TakeDamage(10f);
        }
    }
    
    public void SetPlayerId(int playerId)
    {
        if (PositionManager.Instance != null)
        {
            PositionManager.Instance.Initialize(playerId);
        }
    }
    
    public void SetPosition(Vector3 position, Vector3 rotation)
    {
        transform.position = position;
        transform.rotation = Quaternion.Euler(rotation);
        
        if (PositionManager.Instance != null)
        {
            PositionManager.Instance.SetPosition(position, rotation);
        }
    }
    
    public Vector3 GetPosition()
    {
        return transform.position;
    }
    
    public Vector3 GetRotation()
    {
        return transform.eulerAngles;
    }
}
