namespace ShootingGalaxy.Entities;

/// <summary>보스 기체. 남은 체력에 따라 3단계 패턴으로 바뀐다.</summary>
public class Boss
{
    public float X, Y, Vx = 1.5f;
    /// <summary>나선 탄(2페이즈)의 현재 회전 각도</summary>
    public float Angle;
    public int Hp, MaxHp, Timer;
    /// <summary>피격 시 하얗게 번쩍이는 남은 프레임</summary>
    public int Flash;

    /// <summary>0: 체력 2/3 초과, 1: 1/3 초과, 2: 그 이하(분노)</summary>
    public int Pattern => Hp > MaxHp * 2 / 3 ? 0 : Hp > MaxHp / 3 ? 1 : 2;
}
