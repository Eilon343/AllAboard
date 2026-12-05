using System.Collections;
using UnityEngine;
public sealed class Broadside : MonoBehaviour
{
    public enum Side { Left, Right }
    [SerializeField] private ShipCombatant owner; //the ship that this side belongs to
    [SerializeField] private Side side;
    [SerializeField] private Transform[] muzzles; //where ball start
    [SerializeField] private CannonBallPool cannonBallPool;
    [SerializeField] private float volleyStagger = 0.05f; //feel, not balance


    // TEMPORARY for this task, removed in Task 8:
    [SerializeField] private ShipCombatant startTarget;

    public ShipCombatant Target { get; set; }
    public bool Firing { get; set; }
    public bool TargetInArc { get; private set; }

    private Vector2 SideNormal => side == Side.Right ? (Vector2)owner.transform.right : -(Vector2)owner.transform.right;
    private float _reloadTimer;
    private WaitForSeconds _wait;

    private void Awake()
    {
        _wait = new WaitForSeconds(volleyStagger);
    }

    private void Start()
    {
        // TEMPORARY (Task 8 removes this): fight startTarget right away
        if (startTarget != null)
        {
            Target = startTarget;
            Firing = true;
        }
    }
    private void Update()
    {
        //1. Reload
        if (_reloadTimer > 0f) _reloadTimer -= Time.deltaTime;
        //2. is the target beside this side and in range?
        CombatConfig combat = Services.Config.Combat;
        TargetInArc = Target != null && !Target.IsSunk && CombatMath.IsInArc(owner.Body.position, SideNormal, Target.Body.position, combat.broadsideArcDegrees, combat.cannonRange);
        //3. fire when allowed
        if (Firing && TargetInArc && _reloadTimer <= 0f && !owner.IsSunk)
        {
            StartCoroutine(FireVolley());
            _reloadTimer = (owner.Team == Team.Player) ? combat.playerReloadSeconds : combat.enemyReloadSeconds;
        }
    }
    private IEnumerator FireVolley()
    {
        CombatConfig combat = Services.Config.Combat;
        bool isPlayer = owner.Team == Team.Player;
        int damage = isPlayer ? combat.playerCannonDamage : combat.enemyCannonDamage;
        float assist = isPlayer ? combat.aimAssistDegrees : 0f;

        int count = Mathf.Min(muzzles.Length, combat.cannonsPerSide);
        for (int i = 0; i < count; i++)
        {
            if (Target == null || Target.IsSunk) yield break;   // target sank mid-volley

            Vector2 muzzle = muzzles[i].position;
            Vector2 direction = CombatMath.AssistDirection(SideNormal, muzzle,
                Target.Body.position, Target.Body.linearVelocity, combat.cannonBallSpeed, assist);

            cannonBallPool.Get().Launch(muzzle, direction, owner.Team, damage,
                combat.cannonBallSpeed, combat.cannonRange, cannonBallPool);

            yield return _wait;   // short gap before the next cannon
        }
    }
}
