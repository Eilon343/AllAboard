using UnityEngine;
using UnityEngine.EventSystems;

// Turns the on-screen wheel the way a finger does, through its own pointer events.
public sealed class LabWheel
{
    const float MaxStepDegrees = 120f;   // per frame; the wheel reads the shortest angle, so it must stay under 180
    const float DragRadius = 200f;
    const float FullTurn = 0.3f;         // the rudder is already about 93% over here

    readonly ShipWheelInput _wheel;
    readonly PointerEventData _pointer;
    float _pointerAngle;

    public LabWheel(ShipWheelInput wheel)
    {
        _wheel = wheel;
        _pointer = new PointerEventData(EventSystem.current);
        MovePointer(0f);
        _wheel.OnPointerDown(_pointer);
    }

    // Steers the ship's bow towards a world direction. Call it every frame.
    public void SteerTowards(Transform ship, Vector2 direction)
    {
        float angle = Vector2.SignedAngle(ship.up, direction);            // positive: the direction is to the left
        float steering = Mathf.Clamp(-angle / 45f, -1f, 1f) * FullTurn;   // positive steering turns right
        float step = -steering * _wheel.MaxAngle - _wheel.CurrentAngle;
        MovePointer(_pointerAngle + Mathf.Clamp(step, -MaxStepDegrees, MaxStepDegrees));
        _wheel.OnDrag(_pointer);
    }

    void MovePointer(float angle)
    {
        _pointerAngle = angle;
        var rect = (RectTransform)_wheel.transform;
        Vector2 center = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        _pointer.position = center + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector2.right) * DragRadius;
    }
}
