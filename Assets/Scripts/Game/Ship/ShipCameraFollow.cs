using UnityEngine;

/// <summary>
/// Smoothly follows a world-space ship while looking slightly ahead of its movement.
/// Camera lag keeps the ship from feeling permanently glued to the screen center.
/// The UI Canvas remains screen-space and does not follow the camera.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class ShipCameraFollow : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Transform of the world-space PlayerShip, not the UI Image.")]
    [SerializeField] private Transform _target;

    [Tooltip("Optional Rigidbody2D used to look in the direction of travel.")]
    [SerializeField] private Rigidbody2D _targetBody;

    [Header("Camera Feel")]
    [Tooltip("How long the camera takes to catch up. Higher values add more lag.")]
    [SerializeField, Min(0.01f)] private float _smoothTime = 0.3f;

    [Tooltip("Seconds of velocity projected ahead for camera framing.")]
    [SerializeField, Min(0f)] private float _lookAheadSeconds = 0.35f;

    [Tooltip("Maximum distance of camera look-ahead in world units.")]
    [SerializeField, Min(0f)] private float _maxLookAhead = 1.5f;

    [Header("Combat Framing")]
    [Tooltip("Extra world units around both ships while framing a fight.")]
    [SerializeField, Min(0f)] private float _combatPadding = 2f;

    [Header("Screen Layout")]
    [Tooltip("Share of the screen height covered at the bottom")]
    [SerializeField, Range(0f, 0.5f)] private float _bottomCovered = 0.28f;
    [Tooltip("Share of the height covered at the top")]
    [SerializeField, Range(0f, 0.3f)] private float _topCovered = 0.08f;

    [Tooltip("How long the zoom takes to catch up.")]
    [SerializeField, Min(0.01f)] private float _zoomSmoothTime = 0.5f;

    [Tooltip("Never zoom out further than this, even while escaping.")]
    [SerializeField, Min(0.1f)] private float _maxCombatSize = 12f;

    [Header("Intro")]
    [Tooltip("Size on the first frame. Must match the camera in Home.")]
    [SerializeField, Min(0.1f)] private float _introSize = 3.3f;

    private Vector3 _followPosition;   // where the smooth follow is, without the shake
    private float _shakeStrength;
    private float _shakeSeconds;
    private float _shakeTimer;

    /// <summary>A second thing to keep on screen, such as the enemy in a fight. Null = normal follow.</summary>
    public Transform Focus { get; set; }

    /// <summary>The largest orthographic size this camera zooms out to (used to size the ocean).</summary>
    public float MaxSize => _maxCombatSize;

    private Camera _camera;
    private float _baseSize;
    private float _zoomVelocity;
    private Vector3 _cameraVelocity;
    private float _cameraZ;

    /// <summary>Remember the camera's original depth and size to keep a correct 2D view.</summary>
    private void Awake()
    {
        _cameraZ = transform.position.z;
        _camera = GetComponent<Camera>();
        _baseSize = _camera.orthographicSize;
        _camera.orthographicSize = _introSize;   // starts close, then the normal zoom takes it out
        _followPosition = transform.position;
    }


    /// <summary>Shakes the view for a moment. A stronger shake replaces a weaker one.</summary>
    public void Shake(float strength, float seconds)
    {
        if (_shakeTimer > 0f && strength < _shakeStrength) return;

        _shakeStrength = strength;
        _shakeSeconds = seconds;
        _shakeTimer = seconds;
    }

    /// <summary>
    /// Follow after the ship moves. The target is not rigidly locked to center;
    /// velocity look-ahead and smoothing create subtle relative screen motion.
    /// With a Focus, frame both and zoom out until they fit.
    /// </summary>
    private void LateUpdate()
    {
        if (_target == null) return;

        //the free area: the part of the screen between HUD and the wheel
        float freeShare = 1f - _bottomCovered - _topCovered;
        float freeCenter = (_bottomCovered + 1f - _topCovered) / 2f; //0.5 middle of the screen

        Vector2 aim;
        float targetSize;

        if (Focus != null)
        {
            //fight: aim between both ships and zoom out until both fit in the free area
            Vector2 a = _target.position;
            Vector2 toEnemy = (Vector2)Focus.position - a;
            float dx = Mathf.Abs(toEnemy.x) / 2f;
            float dy = Mathf.Abs(toEnemy.y) / 2f;

            float neededForHeight = (dy + _combatPadding) / freeShare;
            float neededForWidth = (dx + _combatPadding) / _camera.aspect;
            float fightSize = Mathf.Clamp(Mathf.Max(neededForHeight, neededForWidth), _baseSize, _maxCombatSize);

            //too far to fit both: go back to the player, the compass shows the enemy
            float maxDx = _maxCombatSize * _camera.aspect - _combatPadding;
            float maxDy = _maxCombatSize * freeShare - _combatPadding;
            float fit = Mathf.Max(dx / maxDx, dy / maxDy);      // 1 = both just fit
            float away = Mathf.InverseLerp(1f, 1.5f, fit);      // 0 = frame both, 1 = only the player

            aim = a + toEnemy / 2f * (1f - away);
            targetSize = Mathf.Lerp(fightSize, _baseSize, away);
        }
        else
        {
            //normal sail, follow with look ahead
            Vector2 lookAhead = _targetBody != null ?
                Vector2.ClampMagnitude(_targetBody.linearVelocity * _lookAheadSeconds, _maxLookAhead) : Vector2.zero;
            aim = (Vector2)_target.position + lookAhead;
            targetSize = _baseSize;
        }

        //put the aim point in the middle of the free area, not middle of screen
        //the camers sits a little below it
        float offsetY = (freeCenter - 0.5f) * 2f * _camera.orthographicSize;
        Vector3 desired = new Vector3(aim.x, aim.y - offsetY, _cameraZ);

        //both cases, smooth the position and the zoom
        float dt = Mathf.Min(Time.deltaTime, 0.05f);   // no jump on the long frame after a load
        _followPosition = Vector3.SmoothDamp(_followPosition, desired, ref _cameraVelocity, _smoothTime, Mathf.Infinity, dt);

        //the shake is added on top and never fed back into the follow
        Vector3 shake = Vector3.zero;
        if (_shakeTimer > 0f)
        {
            _shakeTimer -= Time.deltaTime;
            float fade = Mathf.Clamp01(_shakeTimer / _shakeSeconds);   // strong at first, then calms down
            shake = (Vector3)(Random.insideUnitCircle * (_shakeStrength * fade));
        }
        transform.position = _followPosition + shake;
        _camera.orthographicSize = Mathf.SmoothDamp(_camera.orthographicSize, targetSize, ref _zoomVelocity, _zoomSmoothTime, Mathf.Infinity, dt);
    }
}
