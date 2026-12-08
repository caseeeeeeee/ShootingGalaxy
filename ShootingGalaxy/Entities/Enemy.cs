namespace ShootingGalaxy.Entities;

/// <summary>일반 적 기체</summary>
public class Enemy
{
    public EnemyType Type;
    public float X, Y, Vx, Vy;
    /// <summary>흔들림·날갯짓 애니메이션 위상</summary>
    public float Phase;
    /// <summary>Sway 적이 흔들리는 중심 X 좌표</summary>
    public float BaseX;
    /// <summary>Turret 적이 멈추는 Y 좌표</summary>
    public float StopY;
    public int Hp, FireCooldown, Timer;
}
