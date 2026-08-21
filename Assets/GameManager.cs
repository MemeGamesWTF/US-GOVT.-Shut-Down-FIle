using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;
using static UnityEngine.ParticleSystem;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int enemyTapCount = 0;
    public int friendTapCount = 0;
    public int GameID = 0;
    public Slider gameSlider;

    public float maxTime = 30f;    // total duration in seconds
    public Text TimerText;         // Assign this in the Unity Inspector
    private float currentTime;     // single timer variable
    private bool isTimerRunning = false;

    public GameObject GameOverScreen, GameWinScreen, InfoScreen;
    public GameObject Information;
    public bool GameState = false;
    public BasePlayer Player;

    private ScoreObj Score;

    public GameObject[] face;
    public Transform[] spawnPoints;
    public float spawnDelay = 1f;
    private List<GameObject> spawnedFaces = new List<GameObject>();

    public ParticleSystem poff;

    public GameObject OldGame;
    public GameObject NewGame;

    public Text ScoreText;
    private int currentScore;

    public AudioSource GameOverReal;
    public AudioSource GameOverCartoon;
    public AudioSource Coin;
    public AudioSource Tap;
    public AudioSource UISound;
    public GameObject slimePrefab;
    public ParticleSystem particle;
    public ParticleSystem confetti;

    [DllImport("__Internal")]
    private static extern void SendScore(int score, int game);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Another instance of GameManager already exists. Destroying this instance.");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        InfoScreen.SetActive(true);

        // Initialize timer
        currentTime = maxTime;
        UpdateTimerUI();

        StartCoroutine(SpawnFacesCoroutine());
    }

    void Update()
    {
        // Only run timer logic while the game is active
        if (!GameState)
            return;

        if (isTimerRunning)
        {
            // count down
            currentTime -= Time.deltaTime;
            currentTime = Mathf.Clamp(currentTime, 0f, maxTime);

            UpdateTimerUI();

            if (currentTime <= 0f)
            {
                // time's up
               

                // decide win/lose
                if (gameSlider.value < 0.5f)
                {
                    GameOVer();
                }
                else if (gameSlider.value > 0.6f)
                {
                    confetti.Play();
                    GameWin();
                }
                else // tie
                {
                    GameOVer();
                }
            }
        }
    }

    IEnumerator SpawnFacesCoroutine()
    {
        while (true)
        {
            if (GameState)
            {
                int facesToSpawn = Random.Range(2, 4);

                for (int i = 0; i < facesToSpawn; i++)
                {
                    int randomIndex = Random.Range(0, face.Length);
                    GameObject randomFace = face[randomIndex];

                    if (spawnPoints.Length > 0)
                    {
                        int spawnIndex = Random.Range(0, spawnPoints.Length);
                        GameObject spawnedFace = Instantiate(randomFace, spawnPoints[spawnIndex].position, Quaternion.identity);
                        spawnedFaces.Add(spawnedFace);
                    }
                    else
                    {
                        Debug.LogWarning("No spawn points assigned!");
                    }
                }

                yield return new WaitForSeconds(spawnDelay);
            }
            else
            {
                yield return null;
            }
        }
    }

    public void SpawnSlimeAt(Vector2 position)
    {
        particle.transform.position = position;
        particle.Play();
    }

    private void DestroyAllSpawnedFaces()
    {
        foreach (GameObject faceObj in spawnedFaces)
        {
            if (faceObj != null)
            {
                Destroy(faceObj);
            }
        }
        spawnedFaces.Clear();
    }

    private void UpdateTimerUI()
    {
        if (TimerText == null)
            return;

        int minutes = Mathf.FloorToInt(currentTime / 60f);
        int seconds = Mathf.FloorToInt(currentTime % 60f);
        TimerText.text = $"{minutes:00}:{seconds:00}";
    }

    public void PlayGame()
    {
        Time.timeScale = 1;
        Information.SetActive(false);

        GameState = true;
        isTimerRunning = true;
    }

    public void PauseGame()
    {
        Information.SetActive(true);
        isTimerRunning = false;
        StartCoroutine(Pause());
    }

    public void uiSound()
    {
        UISound.Play();
    }

    IEnumerator Pause()
    {
        yield return new WaitForSeconds(0.2f);
        Time.timeScale = 0;
    }

    public void GameWin()
    {
        DestroyAllSpawnedFaces();
        Debug.Log(enemyTapCount);
        Debug.Log(friendTapCount);
        GameState = false;
        isTimerRunning = false;
        Invoke(nameof(DoShowGameWin), 0.5f);
        Debug.Log(currentScore);
        SendScore(currentScore, 199);
    }

    public void GameOVer()
    {
        Debug.Log(enemyTapCount);
        Debug.Log(friendTapCount);
        DestroyAllSpawnedFaces();

        GameState = false;
        isTimerRunning = false;
        Invoke(nameof(DoShowGameOver), 0.5f);
        Debug.Log(currentScore);
        SendScore(currentScore, 199);
    }

    private void DoShowGameOver()
    {
        GameOverScreen.SetActive(true);
    }
    private void DoShowGameWin()
    {
        GameWinScreen.SetActive(true);
    }

    public void GameResetScreen()
    {
        isTimerRunning = false;
        enemyTapCount = 0;
        friendTapCount = 0;
        ScoreText.text = "0";
        Score.score = 0;
        currentScore = 0;

        InfoScreen.SetActive(false);
        GameOverScreen.SetActive(false);
        GameWinScreen.SetActive(false);

        // reset timer
        currentTime = maxTime;
        UpdateTimerUI();

        GameState = true;      // allow spawning and Update loop
        isTimerRunning = true; // start countdown
        Player.Reset();
    }

    public void AddScore()
    {
        if (int.TryParse(ScoreText.text, out currentScore))
        {
            currentScore += 10;
            ScoreText.text = currentScore.ToString();
        }
        else
        {
            ScoreText.text = "0";
        }
    }

    public void AddScore(float f)
    {
        Score.score += f;
    }

    public Vector2 GetRandomPointInsideSprite(SpriteRenderer SpawnBounds)
    {
        if (SpawnBounds == null || SpawnBounds.sprite == null)
        {
            Debug.LogWarning("Invalid sprite renderer or sprite.");
            return Vector2.zero;
        }

        Bounds bounds = SpawnBounds.sprite.bounds;
        Vector2 randomPoint = new Vector2(
            Random.Range(bounds.min.x, bounds.max.x),
            Random.Range(bounds.min.y, bounds.max.y)
        );

        return SpawnBounds.transform.TransformPoint(randomPoint);
    }

    public struct ScoreObj
    {
        public float score;
    }
}
