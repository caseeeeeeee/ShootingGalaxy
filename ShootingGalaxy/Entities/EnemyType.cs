namespace ShootingGalaxy.Entities;

/// <summary>일반 적의 종류. 종류마다 이동 패턴과 발사 패턴이 다르다.</summary>
public enum EnemyType
{
    /// <summary>좌우로 흔들리며 내려오고, 플레이어를 노려 1발 발사</summary>
    Sway,
    /// <summary>천천히 직진하며 3방향 부채꼴 발사</summary>
    Spread,
    /// <summary>화면 옆에서 들어와 곡선으로 지나가며 빠른 조준탄 1발</summary>
    Curve,
    /// <summary>내려와 멈춘 뒤 원형 탄을 뿌리고 떠남</summary>
    Turret
}
