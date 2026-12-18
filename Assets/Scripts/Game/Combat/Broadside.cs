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

    public ShipCombatant Target { get; set; }
    public bool Firing { get; set; }
    public bool TargetInArc { get; private set; }
    public bool Warning { get; private set; } //warning before enemy fires
    private float _warningTimer;
    private Vector2 _aimPoint;

    private Vector2 SideNormal => side == Side.Right ? (Vector2)owner.transform.right : -(Vector2)owner.transform.right;
    private float _reloadTimer;
    private WaitForSeconds _wait;

    private void Awake()
    {
        _wait = new WaitForSeconds(volleyStagger);
    }

    private void Update()
    {
        //1. Reload
        if (_reloadTimer > 0f) _reloadTimer -= Time.deltaTime;
        //2. is the target beside this side and in range?
        CombatConfig combat = Services.Config.Combat;
        TargetInArc = Target != null && !Target.IsSunk && CombatMath.IsInArc(owner.Body.position, SideNormal, Target.Body.position, combat.broadsideArcDegrees, combat.cannonRange);
        //3. fire when allowed
        bool canFire = Firing && TargetInArc && _reloadTimer <= 0f && !owner.IsSunk;
        //thr player fires, no warning
        if (owner.Team == Team.Player)
        {
            if (canFire)
                Fire(combat);
            return;
        }

        if (!canFire)
        {
            Warning = false;
            return;
        }

        //enemy start the warning
        if (!Warning)
        {
            Warning = true;
            _warningTimer = combat.enemyTelegraphSeconds;
            float flightTime = Vector2.Distance(owner.Body.position, Target.Body.position) / combat.cannonBallSpeed;
            _aimPoint = Target.Body.position + Target.Body.linearVelocity * (combat.enemyTelegraphSeconds + flightTime);
            return;
        }

        //enemy warning over, starts fire
        _warningTimer -= Time.deltaTime;
        if (_warningTimer < 0f)
        {
            Warning = false;
            Fire(combat);
        }
    }

    private void Fire(CombatConfig combat)
    {
        StartCoroutine(FireVolley());
        _reloadTimer = (owner.Team == Team.Player) ? combat.playerReloadSeconds : combat.enemyReloadSeconds;
    }
    private IEnumerator FireVolley()
    {
        CombatConfig combat = Services.Config.Combat;
        bool isPlayer = owner.Team == Team.Player;
        int damage = isPlayer ? combat.playerCannonDamage : combat.enemyCannonDamage;
        float assist = isPlayer ? combat.aimAssistDegrees : combat.enemyAimAssistDegrees;

        int count = Mathf.Min(muzzles.Length, combat.cannonsPerSide);
        for (int i = 0; i < count; i++)
        {
            if (Target == null || Target.IsSunk) yield break;   // target sank mid-volley

            Vector2 muzzle = muzzles[i].position;
            // player: aim at the target now. Enemy: aim at the point locked when the warning started.
            Vector2 aimAt = isPlayer ? Target.Body.position : _aimPoint;
            Vector2 aimVelocity = isPlayer ? Target.Body.linearVelocity : Vector2.zero;
            Vector2 direction = CombatMath.AssistDirection(SideNormal, muzzle,
                aimAt, aimVelocity, combat.cannonBallSpeed, assist);

            cannonBallPool.Get().Launch(muzzle, direction, owner.Team, damage,
                combat.cannonBallSpeed, combat.cannonRange, cannonBallPool);

            yield return _wait;   // short gap before the next cannon
        }
    }
}
