using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public int maxHp = 5;
    public bool Invulnerable;
    public int Current { get; private set; }
    public bool IsAlive => Current > 0;
    public bool LastCrit { get; private set; }
    public bool LastBlocked { get; private set; }
    public float KnockScale = 1f;
    public event Action<int, Vector2> Damaged;
    public event Action Died;

    GameLoop loop;

    void Awake()
    {
        Current = maxHp;
        loop = FindAnyObjectByType<GameLoop>();
    }

    public void Damage(int amount, Vector2 source, bool crit = false)
    {
        LastCrit = false;
        LastBlocked = false;
        if (!IsAlive || Invulnerable || amount <= 0)
            return;
        if (loop != null && loop.State != RunState.Running)
            return;

        var build = GetComponent<RunBuild>();
        if (build != null && build.TryBlock())
        {
            LastBlocked = true;
            Damaged?.Invoke(0, source);
            return;
        }

        LastCrit = crit;
        Current = Mathf.Max(0, Current - amount);
        Damaged?.Invoke(amount, source);
        if (Current == 0)
            Died?.Invoke();
    }

    public void SetMax(int value, bool fill)
    {
        maxHp = Mathf.Max(1, value);
        if (fill)
            Current = maxHp;
        else if (Current > maxHp)
            Current = maxHp;
    }

    public void Heal(int amount)
    {
        if (!IsAlive || amount <= 0)
            return;
        Current = Mathf.Min(maxHp, Current + amount);
    }
}
