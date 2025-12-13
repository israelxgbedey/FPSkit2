using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Vector3 = UnityEngine.Vector3;

public class Target : MonoBehaviour
{
    public float health = 5.0f;
    public int pointValue;

    public ParticleSystem DestroyedEffect;

    [Header("Audio")]
    public RandomPlayer HitPlayer;
    public AudioSource IdleSource;

    [Header("Drop Settings")]
    public GameObject dropPrefab; // The object to drop
    public float dropChance = 1.0f; // 1.0 = 100% chance to drop

    public bool Destroyed => m_Destroyed;

    bool m_Destroyed = false;
    float m_CurrentHealth;

    void Awake()
    {
        Helpers.RecursiveLayerChange(transform, LayerMask.NameToLayer("Target"));
    }

    void Start()
    {
        if (DestroyedEffect)
            PoolSystem.Instance.InitPool(DestroyedEffect, 16);

        m_CurrentHealth = health;
        if (IdleSource != null)
            IdleSource.time = Random.Range(0.0f, IdleSource.clip.length);
    }

    public void Got(float damage)
    {
        m_CurrentHealth -= damage;

        if (HitPlayer != null)
            HitPlayer.PlayRandom();

        if (m_CurrentHealth > 0)
            return;

        // Prevent multiple destruction calls
        if (m_Destroyed)
            return;

        Vector3 position = transform.position;

        // Play world audio
        if (HitPlayer != null)
        {
            var source = WorldAudioPool.GetWorldSFXSource();
            if (source != null)
            {
                source.transform.position = position;
                source.pitch = HitPlayer.source.pitch;
                source.PlayOneShot(HitPlayer.GetRandomClip());
            }
        }

        // Play destroy effect
        if (DestroyedEffect != null)
        {
            var effect = PoolSystem.Instance.GetInstance<ParticleSystem>(DestroyedEffect);
            if (effect != null)
            {
                effect.time = 0.0f;
                effect.Play();
                effect.transform.position = position;
            }
        }

        // Spawn drop at EXACT target position
        if (dropPrefab != null && Random.value <= dropChance)
        {
            SpawnAmmoBox(position);
        }

        m_Destroyed = true;
        gameObject.SetActive(false);

        // Safely call GameSystem
        if (GameSystem.Instance != null)
        {
            GameSystem.Instance.TargetDestroyed(pointValue);
        }
        else
        {
            Debug.LogWarning("GameSystem.Instance is null!");
        }
    }

    private void SpawnAmmoBox(Vector3 position)
    {
        try
        {
            // Spawn at EXACT same position as target
            GameObject ammoBox = Instantiate(dropPrefab, position, Quaternion.identity);
            
            if (ammoBox == null)
            {
                Debug.LogError("Failed to instantiate ammo box!");
                return;
            }

            // Name it for debugging
            ammoBox.name = "AmmoBox_Dropped_" + Time.time;
            
            // Check if ammo box has a Rigidbody
            Rigidbody rb = ammoBox.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // OPTION 1: Disable gravity temporarily
                rb.useGravity = false;
                
                // OPTION 2: OR make it kinematic (won't fall)
                // rb.isKinematic = true;
                
                // OPTION 3: OR add a small upward force instead of disabling gravity
                // rb.AddForce(Vector3.up * 3f, ForceMode.Impulse);
                
                Debug.Log("Ammo box spawned with Rigidbody at position: " + position);
            }
            else
            {
                Debug.Log("Ammo box spawned (no Rigidbody) at position: " + position);
            }
            
            // Optional: Enable gravity after a short delay if you want it to fall
            if (rb != null && rb.useGravity == false)
            {
                StartCoroutine(EnableGravityAfterDelay(rb, 0.5f));
            }
            
            // Draw debug sphere to see where it spawned
            Debug.DrawRay(position, Vector3.up * 2f, Color.green, 5f);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error spawning ammo box: " + e.Message);
        }
    }

    private IEnumerator EnableGravityAfterDelay(Rigidbody rb, float delay)
    {
        yield return new WaitForSeconds(delay);
        
        if (rb != null)
        {
            rb.useGravity = true;
            Debug.Log("Enabled gravity on ammo box");
        }
    }

    // Visual debug in scene view
    void OnDrawGizmos()
    {
        if (dropPrefab != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            Gizmos.DrawIcon(transform.position, "d_Package Manager@2x", true);
        }
    }

    // Add this to ensure drop chance is always valid
    void OnValidate()
    {
        dropChance = Mathf.Clamp01(dropChance);
    }
}