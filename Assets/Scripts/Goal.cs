using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider2D))]
public class Goal : MonoBehaviour
{
    public UnityEvent onReached;

    public int TimesReached { get; private set; }

    void Reset() => GetComponent<Collider2D>().isTrigger = true;

    void Awake() => GetComponent<Collider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponent<ShadowPlayer>();
        if (player == null) return;
        TimesReached++;
        Debug.Log($"Goal reached! ({TimesReached})");
        onReached?.Invoke();
        player.Respawn();
    }
}
