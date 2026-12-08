namespace ShootingGalaxy.Entities;

/// <summary>플레이어 탄과 적 탄</summary>
public class Bullet
{
    public float X, Y, Vx, Vy;
    /// <summary>true면 적이 쏜 탄</summary>
    public bool Enemy;
    public Color Color = Color.OrangeRed;
}
