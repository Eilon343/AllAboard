using UnityEngine;
using System.Collections.Generic;

public class DamageNumberPool : MonoBehaviour
{
    [SerializeField] private DamageNumber prefab;
    [SerializeField] private int size = 12;
    private readonly Queue<DamageNumber> _pool = new Queue<DamageNumber>();

    private void Awake()
    {
        for (int i = 0; i < size; i++)
        {
            Create();
        }
    }

    private void Create()
    {
        DamageNumber number = Instantiate(prefab, transform);
        number.gameObject.SetActive(false);
        _pool.Enqueue(number);
    }

    public DamageNumber Get()
    {
        if (_pool.Count == 0 )
        {
            Debug.LogWarning("DamageNumberPool: pool empty, creating a new number");
            Create();
        }
        DamageNumber number = _pool.Dequeue();
        number.gameObject.SetActive(true);
        return number;
    }

    public void Return(DamageNumber number)
    {
        number.gameObject.SetActive(false);
        _pool.Enqueue(number);
    }
}
