using UnityEngine;
using System.Collections;
using System.Collections.Generic;


/// <summary>
/// Coins that burst out of a place in the world and fly to the coin counter.
/// Only shows them: the coins are already saved.
/// </summary>
public class CoinFly : MonoBehaviour
{
    [SerializeField] private CoinCounter counter;
    [SerializeField] private RectTransform target;
    [SerializeField] private RectTransform coinTemplate;
    [SerializeField] private int maxCoins = 10;
    [Header("feel")]
    [SerializeField] private float burstRadius = 110f;
    [SerializeField] private float burstSeconds = 0.2f;
    [SerializeField] private float flySeconds = 0.4f;
    [SerializeField] private float gapSeconds = 0.05f;
    [SerializeField] private float soundLead = 0.1f; //the sound starts this long before the coin lands: audio reaches the speaker late
    [SerializeField] private AudioSource landSound; //plays when a coin reached the counter

    private readonly Queue<RectTransform> _free = new();

    private void Awake()
    {
        for (int i = 0; i < maxCoins; i++) 
            _free.Enqueue(Create());
    }

    private RectTransform Create() => Instantiate(coinTemplate, transform);

    public void Play(Vector3 worldPosition, int amount)
    {
        Vector3 from = Camera.main.WorldToScreenPoint(worldPosition);
        from.z = 0f;
        int count = Mathf.Min(amount, maxCoins);
        for (int i = 0; i < count; i++)
        {
            int worth = amount * (i + 1) / count - amount * i / count;
            StartCoroutine(Fly(from, worth, i * gapSeconds));
        }
    }

    // Real time: the coins keep flying when the booster cards stop the game.
    private IEnumerator Fly(Vector3 from, int worth, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        RectTransform coin = _free.Count > 0 ? _free.Dequeue() : Create();
        coin.position = from;
        coin.gameObject.SetActive(true);
        Vector3 spread = from + (Vector3)(Random.insideUnitCircle * (burstRadius * target.lossyScale.x));
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / burstSeconds)
        {
            coin.position = Vector3.Lerp(from, spread, 1f - (1f - t) * (1f - t)); //fast, then slows down
            yield return null;
        }
        bool rang = false;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / flySeconds)
        {
            if (!rang && (1f - t) * flySeconds <= soundLead)
            {
                rang = true;
                landSound.PlayOneShot(landSound.clip);
            }
            coin.position = Vector3.Lerp(spread, target.position, t * t); //slow, then speeds up
            yield return null;
        }
        if (!rang) landSound.PlayOneShot(landSound.clip); //a long frame can skip the early start
        coin.gameObject.SetActive(false);
        _free.Enqueue(coin);
        counter.Land(worth);
    }
}
