using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class ShadowPlayer : MonoBehaviour
{
    public ShadowLevel level;
    public Transform spawnPoint;
    public LayerMask groundMask;
    public float moveSpeed = 6f;
    public float jumpSpeed = 12f;
    [Tooltip("Lemmings-style: walks by itself and turns around at walls.")]
    public bool autoWalk = false;
    [Tooltip("Keep the player inside the left/right edges of the shadow grid.")]
    public bool clampToGrid = true;

    Rigidbody2D rb;
    Collider2D col;
    int dir = 1;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    void Start() => Respawn();

    void Update()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        float x = 0f;
        bool jump = false;

        if (autoWalk)
        {
            if (HitWall()) dir = -dir;
            x = dir;
        }
        else
        {
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            }
            if (pad != null)
            {
                float stick = pad.leftStick.x.ReadValue() + pad.dpad.x.ReadValue();
                if (Mathf.Abs(stick) > 0.25f) x += Mathf.Sign(stick);
            }
            x = Mathf.Clamp(x, -1f, 1f);
        }

        if (kb != null)
            jump |= kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
        if (pad != null)
            jump |= pad.buttonSouth.wasPressedThisFrame;

        Vector2 v = rb.linearVelocity;
        v.x = x * moveSpeed;
        if (jump && Grounded()) v.y = jumpSpeed;
        rb.linearVelocity = v;

        if (clampToGrid && level != null && level.Width > 0)
        {
            float half = col.bounds.extents.x;
            Vector3 p = transform.position;
            float cx = Mathf.Clamp(p.x, half, level.Width - half);
            if (cx != p.x) { p.x = cx; transform.position = p; }
        }

        UnstickIfBuried();
        if (transform.position.y < -3f) Respawn();
    }

    bool Grounded()
    {
        Bounds b = col.bounds;
        Vector2 center = new Vector2(b.center.x, b.min.y - 0.05f);
        return Physics2D.OverlapBox(center, new Vector2(b.size.x * 0.9f, 0.1f), 0f, groundMask);
    }

    bool HitWall()
    {
        Bounds b = col.bounds;
        return Physics2D.Raycast(b.center, Vector2.right * dir, b.extents.x + 0.1f, groundMask);
    }

    // If a new shadow appears on top of the player, pop them up to the nearest free cell.
    void UnstickIfBuried()
    {
        if (level == null || !level.IsSolidAt(transform.position)) return;
        for (int k = 1; k <= level.Height; k++)
        {
            Vector2 p = (Vector2)transform.position + Vector2.up * k;
            if (!level.IsSolidAt(p))
            {
                transform.position = new Vector3(transform.position.x, Mathf.Floor(p.y) + 0.5f, 0f);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                return;
            }
        }
        Respawn();
    }

    public void Respawn()
    {
        if (spawnPoint != null) transform.position = spawnPoint.position;
        rb.linearVelocity = Vector2.zero;
    }
}
