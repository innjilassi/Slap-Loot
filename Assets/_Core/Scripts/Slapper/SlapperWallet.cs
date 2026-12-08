using System;
using UnityEngine;

/// <summary>
/// Single-player wallet. Holds the player's cash and notifies listeners on change.
/// </summary>
public class PlayerWallet : MonoBehaviour
{
    public static PlayerWallet Instance { get; private set; }

    [SerializeField] private int startingCash = 0;

    /// <summary>Current cash balance.</summary>
    public int Cash { get; private set; }

    /// <summary>Fires with the new cash total whenever it changes.</summary>
    public event Action<int> CashChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        Cash = startingCash;
    }

    private void Start()
    {
        // Broadcast initial value so UIs that subscribed in Awake/OnEnable get a value.
        CashChanged?.Invoke(Cash);
    }

    /// <summary>Attempts to spend <paramref name="amount"/>. Returns false if insufficient.</summary>
    public bool TrySpendCash(int amount)
    {
        if (amount <= 0) return false;
        if (Cash < amount) return false;

        Cash -= amount;
        CashChanged?.Invoke(Cash);
        return true;
    }

    /// <summary>Adds cash (refund, pickup, reward).</summary>
    public void AddCash(int amount)
    {
        if (amount <= 0) return;
        Cash += amount;
        CashChanged?.Invoke(Cash);
    }

    /// <summary>Direct setter — use for load/save or debug.</summary>
    public void SetCash(int amount)
    {
        Cash = Mathf.Max(0, amount);
        CashChanged?.Invoke(Cash);
    }
}