using System.Collections;
using UnityEngine;

/// <summary>Small player bumps it; big player smashes it.</summary>
public class Brick : MonoBehaviour
{
    public Sprite debrisSprite;

    bool busy;
    Collider2D col;
    SpriteRenderer sr;
    Vector3 home;

    void Awake()
    {
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        home = transform.position;
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        if (busy) return;
        var p = c.collider.GetComponent<PlayerController>();
        if (p == null) return;
        if (c.collider.bounds.max.y > col.bounds.min.y + 0.25f) return;

        busy = true;
        if (p.IsBig)
        {
            GameManager.AddScore(50);
            SoundFx.Play(SoundFx.Break);
            StartCoroutine(Shatter());
        }
        else
        {
            SoundFx.Play(SoundFx.Bump);
            StartCoroutine(Bounce());
        }
    }

    IEnumerator Bounce()
    {
        for (float t = 0f; t < 0.15f; t += Time.deltaTime)
        {
            transform.position = home + Vector3.up * Mathf.Sin(t / 0.15f * Mathf.PI) * 0.2f;
            yield return null;
        }
        transform.position = home;
        busy = false;
    }

    IEnumerator Shatter()
    {
        col.enabled = false;
        sr.enabled = false;

        var pieces = new Transform[4];
        var vel = new Vector2[4];
        for (int i = 0; i < 4; i++)
        {
            var g = new GameObject("Debris");
            g.transform.position = home + new Vector3(i % 2 == 0 ? -0.25f : 0.25f, i < 2 ? 0.25f : -0.25f, 0f);
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = debrisSprite;
            r.sortingOrder = 20;
            pieces[i] = g.transform;
            vel[i] = new Vector2((i % 2 == 0 ? -1f : 1f) * (2f + i * 0.4f), i < 2 ? 9f : 6f);
        }

        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            for (int i = 0; i < 4; i++)
            {
                vel[i].y -= 30f * Time.deltaTime;
                pieces[i].position += (Vector3)(vel[i] * Time.deltaTime);
                pieces[i].Rotate(0f, 0f, 360f * Time.deltaTime);
            }
            yield return null;
        }
        for (int i = 0; i < 4; i++) Destroy(pieces[i].gameObject);
        Destroy(gameObject);
    }
}
