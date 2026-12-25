using UnityEngine;
using System.Collections.Generic;

public class CannonBallPool : MonoBehaviour
{
    [SerializeField] private CannonBall prefab;
    [SerializeField] private int size = 24;
    [SerializeField] private AudioSource shotSound;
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
}