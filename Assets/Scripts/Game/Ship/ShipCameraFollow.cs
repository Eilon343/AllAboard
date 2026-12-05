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

    [Tooltip("How long the zoom takes to catch up.")]
    [SerializeField, Min(0.01f)] private float _zoomSmoothTime = 0.5f;

    [Tooltip("Never zoom out further than this, even while escaping.")]
    [SerializeField, Min(0.1f)] private float _maxCombatSize = 12f;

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
    }

    /// <summary>
    /// Follow after the ship moves. The target is not rigidly locked to center;
    /// velocity look-ahead and smoothing create subtle relative screen motion.
    /// With a Focus, frame both and zoom out until they fit.
    /// </summary>
    private void LateUpdate()
    {
        if (_target == null) return;

        Vector3 desired;
        float targetSize;

        if (Focus != null)
        {
            // Fight: aim between both ships and zoom out until both fit.
            Vector2 a = _target.position;
            Vector2 b = Focus.position;
            Vector2 mid = (a + b) / 2f;
            desired = new Vector3(mid.x, mid.y, _cameraZ);

            float dx = Mathf.Abs(a.x - b.x);
            float dy = Mathf.Abs(a.y - b.y);
            float needed = Mathf.Max(dy / 2f, dx / 2f / _camera.aspect) + _combatPadding;
            targetSize = Mathf.Clamp(needed, _baseSize, _maxCombatSize);
        }
        else
        {
            // Normal sailing: follow with look-ahead, at the base size.
            Vector2 lookAhead = _targetBody != null
                ? Vector2.ClampMagnitude(_targetBody.linearVelocity * _lookAheadSeconds, _maxLookAhead)
                : Vector2.zero;

            desired = new Vector3(
                _target.position.x + lookAhead.x,
                _target.position.y + lookAhead.y,
                _cameraZ);
            targetSize = _baseSize;
        }

        // Both cases: smooth the position and the zoom.
        transform.position = Vector3.SmoothDamp(
            transform.position, desired, ref _cameraVelocity, _smoothTime);
        _camera.orthographicSize = Mathf.SmoothDamp(
            _camera.orthographicSize, targetSize, ref _zoomVelocity, _zoomSmoothTime);
    }
}
