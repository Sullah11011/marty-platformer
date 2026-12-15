using UnityEngine;

/// <summary>Walking enemy: stomp it from above, get hurt from the side.</summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class Enemy : MonoBehaviour
{
    public float speed = 2f;
    public int scoreValue = 100;

    Rigidbody2D rb;
    BoxCollider2D col;
    int dir = -1;
    bool active, dead;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        rb.freezeRotation = true;
        var mat = new PhysicsMaterial2D("NoFriction");
        mat.friction = 0f;
        col.sharedMaterial = mat;
        rb.simulated = false; // sleeps until the camera gets close
    }

    void Update()
    {
        if (dead) return;
        if (!active)
        {
            var cam = Camera.main;
            if (cam != null && transform.position.x < cam.transform.position.x + cam.orthographicSize * cam.aspect + 1f)
            {
                active = true;
                rb.simulated = true;
            }
            return;
        }
        if (transform.position.y < -8f) Destroy(gameObject);
    }

    void FixedUpdate()
    {
        if (!active || dead) return;
        Vector2 v = rb.GetVel();
        v.x = dir * speed;
        rb.SetVel(v);
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        if (dead) return;

        var player = c.collider.GetComponent<PlayerController>();
        if (player != null)
        {
            if (player.IsDead) return;
            if (c.collider.bounds.min.y > col.bounds.center.y) { Squash(); player.Bounce(); }
            else player.Hurt();
            return;
        }

        // bounced off a wall / another enemy
        if (Mathf.Abs(c.GetContact(0).normal.x) > 0.5f)
            dir = c.collider.bounds.center.x > transform.position.x ? -1 : 1;
    }

    void Squash()
    {
        dead = true;
        GameManager.AddScore(scoreValue);
        SoundFx.Play(SoundFx.Stomp);
        col.enabled = false;
        rb.simulated = false;
        transform.localScale = new Vector3(1f, 0.3f, 1f);
        transform.position += Vector3.down * 0.33f;
        Destroy(gameObject, 0.5f);
    }
}
