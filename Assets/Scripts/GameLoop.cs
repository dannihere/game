using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum RunState
{
    Ready,
    Running,
    Choosing,
    Won,
    Lost
}

[DefaultExecutionOrder(-50)]
public class GameLoop : MonoBehaviour
{
    public RunState State { get; private set; } = RunState.Ready;
    public event Action<RunState> StateChanged;
    public int EnemiesAlive { get; private set; }
    public int EnemiesAtStart { get; private set; }
    public int Kills { get; private set; }
    public event Action RoomCleared;

    public void RegisterEnemy()
    {
        EnemiesAtStart++;
        EnemiesAlive++;
    }

    public void NotifyEnemyDied()
    {
        Kills++;
        if (EnemiesAlive > 0)
            EnemiesAlive--;
        if (State == RunState.Running && EnemiesAlive == 0)
            RoomCleared?.Invoke();
    }

    public void EnterChoice()
    {
        if (State == RunState.Running)
            Set(RunState.Choosing);
    }

    public void ResumeCombat()
    {
        if (State == RunState.Choosing)
            Set(RunState.Running);
    }

    public void NotifyPlayerDied()
    {
        Lose();
    }

    public void StartRun()
    {
        if (State == RunState.Ready)
            Set(RunState.Running);
    }

    public void Win()
    {
        if (State == RunState.Running)
            Set(RunState.Won);
    }

    public void Lose()
    {
        if (State == RunState.Running)
            Set(RunState.Lost);
    }

    public void Restart()
    {
        SceneManager.LoadScene(gameObject.scene.name);
    }

    void Set(RunState next)
    {
        State = next;
        StateChanged?.Invoke(next);
    }
}
