using System.Collections;
using UnityEngine;

/// <summary>Pops out of a block, then walks along. Touch it to grow big.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PowerUpMushroom : MonoBehaviour
{
    public float speed = 3f;

    Rigidbody2D rb;
    int dir = 1;
    bool active;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        var c = GetComponent<Collider2D>();
        var mat = new PhysicsMaterial2D("NoFriction");
        mat.friction = 0f;
        if (c != null) c.sharedMaterial = mat;
    }

    IEnumerator Start()
    {
        rb.simulated = false;
        Vector3 a = transform.position;
        Vector3 b = a + Vector3.up;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            transform.position = Vector3.Lerp(a, b, t / 0.5f);
            yield return null;
        }
        transform.position = b;
        rb.simulated = true;
        active = true;
    }

    void FixedUpdate()
    {
        if (!active) return;
        Vector2 v = rb.GetVel();
        v.x = dir * speed;
        rb.SetVel(v);
        if (transform.position.y < -8f) Destroy(gameObject);
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        var p = c.collider.GetComponent<PlayerController>();
        if (p != null)
        {
            p.PowerUp();
            Destroy(gameObject);
            return;
        }
        if (Mathf.Abs(c.GetContact(0).normal.x) > 0.5f)
            dir = c.collider.bounds.center.x > transform.position.x ? -1 : 1;
    }
}
