using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshPro))]
public class DamageNumber : MonoBehaviour
{
    [SerializeField] private float lifetime = 0.6f;  //feel
    [SerializeField] private float riseSpeed = 1.5f;

    private TextMeshPro _text;
    private DamageNumberPool _pool;
    private float _age;
    private Color _color;

    private void Awake()
    {
        _text = GetComponent<TextMeshPro>();
    }

    public void Play(Vector3 position, int amount, Color color, DamageNumberPool pool)
    {
        transform.position = position; 
        _pool = pool;
        _age = 0f;
        _color = color;
        _text.color = color;
        _text.SetText("-{0}", amount); 
    }

    private void Update()
    {
        _age += Time.deltaTime;
        transform.position += Vector3.up * (riseSpeed * Time.deltaTime);

        Color c = _color;
        c.a = Mathf.Clamp01(2f * (1f - _age / lifetime));
        _text.color = c;

        if (_age >= lifetime)
        {
            _pool.Return(this);
        }
    }
}
