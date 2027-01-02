using UnityEngine;
using System.Collections.Generic;

public class CannonBallPool : MonoBehaviour
{
    [SerializeField] private CannonBall prefab;
    [SerializeField] private int size = 24;
    [SerializeField] private AudioSource shotSound;

    [Header("Effects")]
    //effects and sounds for the cannonballs
    [SerializeField] private ParticleSystem woodChips;
    [SerializeField] private ParticleSystem splashRing;
    [SerializeField] private ParticleSystem splashDrops;
    [Header("Sounds")]
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip splashClip;
    private readonly Queue<CannonBall> _pool = new Queue<CannonBall>();
    private void CreateBall()
    {
        CannonBall ball = Instantiate(prefab, transform);
        ball.gameObject.SetActive(false);
        _pool.Enqueue(ball);
    }
    private void Awake()
    {
        for (int i = 0; i < size; i++)
            CreateBall();
    }

    public CannonBall Get()
    {
        if (_pool.Count == 0)
        {
            Debug.LogWarning("CannonBallPool: pool empty, creating a new ball");
            CreateBall();
        }
        CannonBall ball = _pool.Dequeue();
        ball.gameObject.SetActive(true);
        return ball;
    }
    public void Return(CannonBall ball)
    {
        ball.gameObject.SetActive(false);
        _pool.Enqueue(ball);
    }
    [ContextMenu("Test fire")]
    private void TestFire()
    {
        var combat = Services.Config.Combat;
        Get().Launch(transform.position, Vector2.up, Team.Player, combat.playerCannonDamage,
            combat.cannonBallSpeed, combat.cannonRange, this);
    }

    public void PlayShot(float volume) => shotSound.PlayOneShot(shotSound.clip, volume);
    public void PlayHit(Vector2 position)
    {
        Burst(woodChips, position, 12);
        shotSound.PlayOneShot(hitClip, 0.4f);
    }
    public void PlaySplash(Vector2 position)
    {
        Burst(splashRing, position, 1);
        Burst(splashDrops, position, 7);
        shotSound.PlayOneShot(splashClip, 0.25f); //quieter: a miss matters less than a hit
    }
    //one system serves every ball: move it there and let out a few particles
    private static void Burst(ParticleSystem effect, Vector2 position, int count)
    {
        effect.transform.position = position;
        effect.Emit(count);
    }
}