using UnityEngine;

public abstract class BossState : IState
{
    protected BossController boss;
    protected float time;

    public BossState(BossController boss) => this.boss = boss;

    public virtual void Enter() { time = 0; }
    
    public void Tick()
    {
        time += Time.deltaTime;
        OnTick();
    }

    protected abstract void OnTick();
    public virtual void Exit() { }

    // Atalhos
    protected void Go(IState next) => boss.ChangeState(next);
    
    protected void ChaseAfter(float seconds)
    {
        if (time >= seconds) Go(new ChaseState(boss));
    }
}