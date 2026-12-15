using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Score, coins, lives, timer, HUD (built in code), game over / level clear.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    static int score, coins, lives = 3;

    public PlayerController player;
    public float timeLimit = 300f;

    float timeLeft;
    bool levelOver, gameOver, waitingRestart;
    Text scoreText, coinText, worldText, timeText, livesText, centerText;
    AudioSource music;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { score = 0; coins = 0; lives = 3; }

    public static void AddScore(int n) { score += n; }

    public static void AddCoin()
    {
        coins++;
        score += 200;
        if (coins >= 100) { coins -= 100; lives++; }
        SoundFx.Play(SoundFx.Coin);
    }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        timeLeft = timeLimit;
        BuildHud();

        music = gameObject.AddComponent<AudioSource>();
        music.clip = SoundFx.Music;
        music.loop = true;
        music.volume = 0.35f;
        music.Play();
    }

    void Update()
    {
        if (!levelOver && !gameOver && player != null && !player.IsDead)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) { timeLeft = 0f; player.Die(); }
        }

        scoreText.text = "MARTY\n" + score.ToString("000000");
        coinText.text = "COINS\nx" + coins.ToString("00");
        worldText.text = "WORLD\n1-1";
        timeText.text = "TIME\n" + Mathf.CeilToInt(timeLeft);
        livesText.text = "LIVES\nx" + lives;

        if (waitingRestart && GameInput.ConfirmDown)
        {
            if (gameOver || levelOver) ResetStatics();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void PlayerDied()
    {
        if (levelOver) return;
        music.Stop();
        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        yield return new WaitForSeconds(2.5f);
        lives--;
        if (lives <= 0)
        {
            gameOver = true;
            centerText.text = "GAME OVER\n\n<size=24>Press Enter to try again</size>";
            SoundFx.Play(SoundFx.GameOver);
            waitingRestart = true;
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void LevelComplete()
    {
        if (levelOver) return;
        levelOver = true;
        music.Stop();
        SoundFx.Play(SoundFx.Win);
        int bonus = Mathf.CeilToInt(timeLeft) * 50;
        score += bonus;
        centerText.text = "COURSE CLEAR!\n<size=28>Time bonus: " + bonus + "</size>\n\n<size=24>Press Enter to play again</size>";
        StartCoroutine(EnableRestartLater());
    }

    IEnumerator EnableRestartLater()
    {
        yield return new WaitForSeconds(1.5f);
        waitingRestart = true;
    }

    // ---------------- HUD ----------------

    void BuildHud()
    {
        var canvasGO = new GameObject("HUD");
        canvasGO.transform.SetParent(transform);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);

        Font font = GetFont();
        scoreText = MakeTopText(canvasGO.transform, font, "Score", 0.00f, 0.20f, TextAnchor.UpperLeft);
        coinText  = MakeTopText(canvasGO.transform, font, "Coins", 0.25f, 0.40f, TextAnchor.UpperCenter);
        worldText = MakeTopText(canvasGO.transform, font, "World", 0.45f, 0.60f, TextAnchor.UpperCenter);
        timeText  = MakeTopText(canvasGO.transform, font, "Time",  0.65f, 0.80f, TextAnchor.UpperCenter);
        livesText = MakeTopText(canvasGO.transform, font, "Lives", 0.82f, 1.00f, TextAnchor.UpperRight);

        var go = new GameObject("CenterText");
        go.transform.SetParent(canvasGO.transform, false);
        centerText = go.AddComponent<Text>();
        centerText.font = font;
        centerText.fontSize = 56;
        centerText.alignment = TextAnchor.MiddleCenter;
        centerText.color = Color.white;
        centerText.supportRichText = true;
        centerText.horizontalOverflow = HorizontalWrapMode.Overflow;
        centerText.verticalOverflow = VerticalWrapMode.Overflow;
        go.AddComponent<Outline>();
        var rt = centerText.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(900f, 300f);
        rt.anchoredPosition = Vector2.zero;
    }

    static Text MakeTopText(Transform parent, Font font, string name, float xMin, float xMax, TextAnchor anchor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.fontSize = 28;
        t.alignment = anchor;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        go.AddComponent<Outline>();
        var rt = t.rectTransform;
        rt.anchorMin = new Vector2(xMin, 1f);
        rt.anchorMax = new Vector2(xMax, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -15f);
        rt.sizeDelta = new Vector2(-30f, 90f);
        return t;
    }

    static Font GetFont()
    {
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }
}
