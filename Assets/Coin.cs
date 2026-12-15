using UnityEngine;

public class Coin : MonoBehaviour
{
    Vector3 start;
    float t;

    void Start()
    {
        start = transform.position;
        t = Random.value * 6f;
    }

    void Update()
    {
        t += Time.deltaTime;
        transform.position = start + Vector3.up * Mathf.Sin(t * 4f) * 0.06f;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() == null) return;
        GameManager.AddCoin();
        Destroy(gameObject);
    }
}
