using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 6f;
    public float runSpeed = 9.5f;
    public float groundAccel = 55f;
    public float groundDecel = 45f;
    public float airAccel = 35f;

    [Header("Jump")]
    public float jumpSpeed = 15.5f;
    public float gravityScale = 3f;
    public float fallGravityMult = 1.5f;
    public float lowJumpGravityMult = 2.5f;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.12f;

    [Header("Sprites")]
    public Sprite idleSprite;
    public Sprite walkSprite;
    public Sprite jumpSprite;

    public bool IsBig { get; private set; }
    public bool IsDead { get; private set; }

    Rigidbody2D rb;
    BoxCollider2D col;
    SpriteRenderer sr;

    float moveInput;
    bool runHeld, jumpHeld;
    float jumpBufferTimer, coyoteTimer;
    bool grounded;
    bool controlLocked, autoWalk;
    float invulTimer, animTimer;
    bool walkFrame;
    readonly ContactPoint2D[] contacts = new ContactPoint2D[10];

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        sr = GetComponent<SpriteRenderer>();

        rb.freezeRotation = true;
        rb.gravityScale = gravityScale;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var mat = new PhysicsMaterial2D("NoFriction");
        mat.friction = 0f;
        mat.bounciness = 0f;
        col.sharedMaterial = mat;
        col.edgeRadius = 0.03f; // rounded corners = no snagging on tile seams
    }

    void Update()
    {
        if (IsDead) return;

        if (!controlLocked)
        {
            moveInput = GameInput.Horizontal;
            runHeld = GameInput.Run;
            jumpHeld = GameInput.JumpHeld;
            if (GameInput.JumpDown) jumpBufferTimer = jumpBuffer;
        }
        else
        {
            moveInput = autoWalk ? 0.5f : 0f;
            runHeld = false;
            jumpHeld = false;
        }
        jumpBufferTimer -= Time.deltaTime;

        if (transform.position.y < -4f) Die(); // fell into a pit

        // blink while invulnerable
        if (invulTimer > 0f)
        {
            invulTimer -= Time.deltaTime;
            sr.enabled = ((int)(Time.time * 20f)) % 2 == 0;
        }
        else sr.enabled = true;

        // animation
        if (Mathf.Abs(moveInput) > 0.01f) sr.flipX = moveInput < 0f;
        if (!grounded) sr.sprite = jumpSprite;
        else if (Mathf.Abs(rb.GetVel().x) > 0.5f)
        {
            animTimer += Time.deltaTime * (runHeld ? 1.5f : 1f);
            if (animTimer > 0.1f) { animTimer = 0f; walkFrame = !walkFrame; }
            sr.sprite = walkFrame ? walkSprite : idleSprite;
        }
        else sr.sprite = idleSprite;
    }

    void FixedUpdate()
    {
        if (IsDead) return;

        Vector2 v = rb.GetVel();
        grounded = CheckGround() && v.y <= 0.1f;
        if (grounded) coyoteTimer = coyoteTime; else coyoteTimer -= Time.fixedDeltaTime;

        float target = moveInput * (runHeld ? runSpeed : walkSpeed);
        float accel = grounded ? (Mathf.Abs(target) > 0.01f ? groundAccel : groundDecel) : airAccel;
        v.x = Mathf.MoveTowards(v.x, target, accel * Time.fixedDeltaTime);

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            v.y = jumpSpeed;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            SoundFx.Play(SoundFx.Jump);
        }

        // variable jump height + snappy falling
        if (v.y < 0f) rb.gravityScale = gravityScale * fallGravityMult;
        else if (v.y > 0f && !jumpHeld) rb.gravityScale = gravityScale * lowJumpGravityMult;
        else rb.gravityScale = gravityScale;

        // can't walk off the left side of the screen
        float left = CameraFollow.LeftLimit + 0.5f;
        if (rb.position.x < left)
        {
            rb.position = new Vector2(left, rb.position.y);
            if (v.x < 0f) v.x = 0f;
        }

        rb.SetVel(v);
    }

    bool CheckGround()
    {
        int n = rb.GetContacts(contacts);
        for (int i = 0; i < n; i++)
            if (contacts[i].normal.y > 0.7f) return true;
        return false;
    }

    // ---------- called by other scripts ----------

    public void Bounce()
    {
        Vector2 v = rb.GetVel();
        v.y = jumpHeld ? 14f : 10f;
        rb.SetVel(v);
    }

    public void Hurt()
    {
        if (IsDead || invulTimer > 0f || controlLocked) return;
        if (IsBig)
        {
            SetBig(false);
            invulTimer = 2f;
            SoundFx.Play(SoundFx.Shrink);
        }
        else Die();
    }

    public void PowerUp()
    {
        SoundFx.Play(SoundFx.PowerUp);
        GameManager.AddScore(1000);
        if (!IsBig) SetBig(true);
    }

    void SetBig(bool big)
    {
        if (IsBig == big) return;
        IsBig = big;
        transform.localScale = big ? new Vector3(1f, 1.8f, 1f) : Vector3.one;
        rb.position += Vector2.up * (big ? 0.4f : -0.4f);
    }

    public void WinWalk()
    {
        controlLocked = true;
        autoWalk = true;
    }

    public void Die()
    {
        if (IsDead) return;
        IsDead = true;
        sr.enabled = true;
        sr.sprite = jumpSprite;
        sr.sortingOrder = 100;
        col.enabled = false;
        rb.gravityScale = gravityScale;
        rb.SetVel(new Vector2(0f, 13f));
        SoundFx.Play(SoundFx.Die);
        if (GameManager.Instance != null) GameManager.Instance.PlayerDied();
    }
}
