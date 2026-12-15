using System.Collections;
using UnityEngine;

/// <summary>Hit it from below: gives a coin or a mushroom.</summary>
public class QuestionBlock : MonoBehaviour
{
    public enum Content { Coin, Mushroom }

    public Content content = Content.Coin;
    public Sprite usedSprite;
    public Sprite coinSprite;
    public GameObject mushroomPrefab;

    bool used;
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
        if (used) return;
        if (c.collider.GetComponent<PlayerController>() == null) return;
        if (c.collider.bounds.max.y > col.bounds.min.y + 0.25f) return; // must hit from below

        used = true;
        sr.sprite = usedSprite;
        StartCoroutine(Bounce());

        if (content == Content.Coin)
        {
            GameManager.AddCoin();
            StartCoroutine(CoinPop());
        }
        else
        {
            SoundFx.Play(SoundFx.Bump);
            if (mushroomPrefab != null) Instantiate(mushroomPrefab, home, Quaternion.identity);
        }
    }

    IEnumerator Bounce()
    {
        for (float t = 0f; t < 0.15f; t += Time.deltaTime)
        {
            transform.position = home + Vector3.up * Mathf.Sin(t / 0.15f * Mathf.PI) * 0.25f;
            yield return null;
        }
        transform.position = home;
    }

    IEnumerator CoinPop()
    {
        var g = new GameObject("CoinPop");
        var r = g.AddComponent<SpriteRenderer>();
        r.sprite = coinSprite;
        r.sortingOrder = 1;
        for (float t = 0f; t < 0.45f; t += Time.deltaTime)
        {
            float k = t / 0.45f;
            g.transform.position = home + Vector3.up * (0.5f + Mathf.Sin(k * Mathf.PI) * 2.2f);
            yield return null;
        }
        Destroy(g);
    }
}
