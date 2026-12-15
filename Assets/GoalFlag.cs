using UnityEngine;

public class GoalFlag : MonoBehaviour
{
    bool done;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (done) return;
        var p = other.GetComponent<PlayerController>();
        if (p == null || p.IsDead) return;
        done = true;

        // higher on the pole = more points
        int pts = Mathf.Clamp(Mathf.RoundToInt((other.transform.position.y - 1.5f) * 500f), 100, 4000);
        GameManager.AddScore(pts);
        p.WinWalk();
        if (GameManager.Instance != null) GameManager.Instance.LevelComplete();
    }
}
