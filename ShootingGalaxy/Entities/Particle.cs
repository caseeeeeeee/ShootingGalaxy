namespace ShootingGalaxy.Entities;

/// <summary>폭발 효과 입자</summary>
public class Particle
{
    public float X, Y, Vx, Vy;
    /// <summary>1에서 0으로 줄어드는 남은 수명(투명도)</summary>
    public float Life;
    public Color Color;
}
