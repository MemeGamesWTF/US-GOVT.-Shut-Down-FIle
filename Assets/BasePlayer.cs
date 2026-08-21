using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UI;
using static UnityEngine.GraphicsBuffer;
public class BasePlayer : MonoBehaviour
{
    public float moveSpeed = 10f;

    [Tooltip("X limits for player movement")]
    public float xMin = -2f;
    public float xMax = 2f;
    private float targetX;
    private Camera mainCamera;
    public UnityEngine.UI.Slider friendEnemySlider;
    public float sliderStep = 0.05f;
    private Rigidbody2D rb;

    public ParticleSystem poof;
    void Start()
    {
        mainCamera = Camera.main;
        targetX = transform.position.x;

        rb = GetComponent<Rigidbody2D>();
        // Freeze rotation so physics doesn't spin the player
        rb.freezeRotation = true;
    }


    void Update()
    {
        if (!GameManager.Instance.GameState)
            return;

        //DetectTapAndDestroy();

        HandleInput();
        MovePlayer();
    }

    private void HandleInput()
    {
        // Mouse input
        if (Input.GetMouseButton(0))
        {
            Vector3 screenPos = Input.mousePosition;
            UpdateTargetX(screenPos);
        }

        // Touch input
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            Vector3 screenPos = touch.position;
            UpdateTargetX(screenPos);
        }
    }

    private void DetectTapAndDestroy()
    {
        // For mouse (in editor) or single touch (on device)
        bool tapped = Input.GetMouseButtonDown(0);
        Vector2 tapPosition = Vector2.zero;


        if (tapped)
        {
            tapPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        }

        if (Input.touchCount > 0 && Input.touches[0].phase == TouchPhase.Began)
        {
            tapped = true;
            tapPosition = Camera.main.ScreenToWorldPoint(Input.touches[0].position);
        }


        if (!tapped)
            return;

        // Raycast at the tap point
        RaycastHit2D hit = Physics2D.Raycast(tapPosition, Vector2.zero);
        if (hit.collider != null)
        {
            var go = hit.collider.gameObject;
            if (go.CompareTag("Enemy"))
            {

                Vector2 spawnPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                GameManager.Instance.SpawnSlimeAt(spawnPos);
               
                // or GameOver(), etc.
            }
            else if (go.CompareTag("Friend"))
            {
                Destroy(go);
                GameManager.Instance.Tap.Play();
                Vector2 spawnPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);

            }
        }
    }

    private void ChangeSliderValue(float delta)
    {
        if (friendEnemySlider == null)
            return; // or log a warning if you want

        float newVal = Mathf.Clamp(friendEnemySlider.value + delta, friendEnemySlider.minValue, friendEnemySlider.maxValue);
        friendEnemySlider.value = newVal;
    }
    private void MovePlayer()
    {
        Vector3 currentPos = transform.position;
        float newX = Mathf.Lerp(currentPos.x, targetX, moveSpeed * Time.deltaTime);
        transform.position = new Vector3(newX, currentPos.y, currentPos.z);
    }

    private void UpdateTargetX(Vector3 screenPosition)
    {
        Vector3 worldPoint = mainCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y,
            Mathf.Abs(mainCamera.transform.position.z - transform.position.z))
        );

        targetX = Mathf.Clamp(worldPoint.x, xMin, xMax);
    }


    public void GameOver()
    {
        GameManager.Instance.GameOVer();
    }

    public void Reset()
    {
        friendEnemySlider.value = 0.5f;
        targetX = 0f;
        transform.position = new Vector3(0f, transform.position.y, transform.position.z);
        // any reset logic you need
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Enemy"))
        {
            poof.Play();
            Destroy(collision.gameObject);
            GameManager.Instance.Coin.Play();
            GameManager.Instance.enemyTapCount++;
           // GameManager.Instance.AddScore();

            ChangeSliderValue(-sliderStep);
        }


        if (collision.gameObject.CompareTag("Friend"))
        {
            poof.Play();
            Destroy(collision.gameObject);
            GameManager.Instance.Tap.Play();
            GameManager.Instance.friendTapCount++;
            GameManager.Instance.AddScore();

            ChangeSliderValue(sliderStep);
        }
    }

    
}
