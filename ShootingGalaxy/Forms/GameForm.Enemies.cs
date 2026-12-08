using ShootingGalaxy.Entities;

namespace ShootingGalaxy.Forms;

/// <summary>적 생성·이동 패턴, 보스 등장·패턴, 탄막 발사 함수</summary>
public partial class GameForm
{
    void UpdatePhase()
    {
        switch (phase)
        {
            case Phase.Normal:
                framesSinceBoss++;
                if (score >= nextBossScore || framesSinceBoss >= BossTimeFrames)
                {
                    phase = Phase.Warning;
                    phaseTimer = 150;
                    break;
                }
                SpawnEnemies();
                break;

            case Phase.Warning:
                // Wait for the remaining small fry to leave, then bring the boss in.
                if (--phaseTimer <= 0)
                {
                    int hp = 120 + (stage - 1) * 60;
                    boss = new Boss { X = W / 2f, Y = -70, Hp = hp, MaxHp = hp };
                    phase = Phase.Boss;
                }
                break;

            case Phase.Boss:
                break;
        }
    }

    void SpawnEnemies()
    {
        int interval = Math.Max(20, 65 - score / 300 - (stage - 1) * 5);
        if (++spawnTimer < interval) return;
        spawnTimer = 0;

        // New types unlock as the score climbs.
        var pool = new List<EnemyType> { EnemyType.Sway, EnemyType.Sway };
        if (score >= 800 || stage > 1) pool.Add(EnemyType.Spread);
        if (score >= 1500 || stage > 1) { pool.Add(EnemyType.Curve); pool.Add(EnemyType.Curve); }
        if (score >= 2500 || stage > 1) pool.Add(EnemyType.Turret);
        var type = pool[rnd.Next(pool.Count)];

        float speedBonus = (stage - 1) * 0.3f;
        var e = new Enemy { Type = type, Phase = (float)(rnd.NextDouble() * Math.PI * 2), FireCooldown = rnd.Next(50, 120) };
        switch (type)
        {
            case EnemyType.Sway:
                e.X = e.BaseX = rnd.Next(40, W - 40); e.Y = -30;
                e.Vy = 1.3f + (float)rnd.NextDouble() * 1.3f + speedBonus;
                e.Hp = 1;
                break;
            case EnemyType.Spread:
                e.X = rnd.Next(40, W - 40); e.Y = -30;
                e.Vy = 1.0f + speedBonus;
                e.Hp = 2;
                break;
            case EnemyType.Curve:
                bool fromLeft = rnd.Next(2) == 0;
                e.X = fromLeft ? -25 : W + 25; e.Y = rnd.Next(70, 200);
                e.Vx = (fromLeft ? 1 : -1) * (3f + speedBonus);
                e.Vy = -0.6f;
                e.Hp = 1;
                break;
            case EnemyType.Turret:
                e.X = rnd.Next(60, W - 60); e.Y = -30;
                e.Vy = 1.6f;
                e.StopY = rnd.Next(110, 220);
                e.Hp = 4;
                break;
        }
        enemies.Add(e);
    }

    void UpdateEnemy(Enemy e)
    {
        e.Timer++;
        switch (e.Type)
        {
            case EnemyType.Sway:
                e.Y += e.Vy;
                e.X = e.BaseX + (float)Math.Sin(e.Timer * 0.04 + e.Phase) * 35;
                if (--e.FireCooldown <= 0 && e.Y > 0 && e.Y < py - 60)
                {
                    e.FireCooldown = rnd.Next(100, 200);
                    FireAimed(e.X, e.Y + 15, 4f);
                }
                break;

            case EnemyType.Spread:
                e.Y += e.Vy;
                if (--e.FireCooldown <= 0 && e.Y > 0 && e.Y < H - 150)
                {
                    e.FireCooldown = 110;
                    FireFan(e.X, e.Y + 15, Math.PI / 2, 3, 0.3, 3.5f, Color.Orange);
                }
                break;

            case EnemyType.Curve:
                // Gravity-like pull turns the horizontal pass into a swooping arc.
                e.X += e.Vx; e.Y += e.Vy;
                e.Vy += 0.035f;
                if (e.Timer == 40) FireAimed(e.X, e.Y, 5f);
                break;

            case EnemyType.Turret:
                if (e.Y < e.StopY && e.Timer < 400) e.Y += e.Vy;
                else if (e.Timer < 400)
                {
                    if (--e.FireCooldown <= 0)
                    {
                        e.FireCooldown = 70;
                        FireRing(e.X, e.Y, 12, e.Timer * 0.1, 2.6f, Color.MediumPurple);
                    }
                }
                else e.Y += 3f; // leave after its stay
                break;
        }
    }

    void UpdateBoss(Boss b)
    {
        b.Timer++;
        if (b.Flash > 0) b.Flash--;

        // Entrance
        if (b.Y < 110) { b.Y += 1.2f; return; }

        float speed = b.Pattern switch { 0 => 1.5f, 1 => 2f, _ => 2.8f };
        b.X += Math.Sign(b.Vx) * speed;
        if (b.X < 70 || b.X > W - 70) b.Vx = -b.Vx;
        b.X = Math.Clamp(b.X, 70, W - 70);

        float difficulty = 1f + (stage - 1) * 0.15f;
        switch (b.Pattern)
        {
            case 0: // Phase 1: wide fan shots
                if (b.Timer % 45 == 0) FireFan(b.X, b.Y + 30, Math.PI / 2, 7, 0.22, 3.2f * difficulty, Color.Orange);
                if (b.Timer % 90 == 20) FireAimed(b.X - 40, b.Y + 20, 4.5f * difficulty);
                if (b.Timer % 90 == 25) FireAimed(b.X + 40, b.Y + 20, 4.5f * difficulty);
                break;
            case 1: // Phase 2: rotating spiral
                if (b.Timer % 5 == 0)
                {
                    b.Angle += 0.35f;
                    FireRing(b.X, b.Y + 10, 3, b.Angle, 2.8f * difficulty, Color.MediumPurple);
                }
                if (b.Timer % 70 == 0) FireFan(b.X, b.Y + 30, Math.PI / 2, 5, 0.3, 3.5f, Color.Orange);
                break;
            default: // Phase 3: enraged — rings + aimed bursts
                if (b.Timer % 50 == 0) FireRing(b.X, b.Y, 18, b.Timer * 0.05, 3f * difficulty, Color.Crimson);
                if (b.Timer % 50 is 20 or 26 or 32) FireAimed(b.X, b.Y + 30, 6f * difficulty);
                break;
        }
    }

    void FireAimed(float x, float y, float speed)
    {
        double a = Math.Atan2(py - y, px - x);
        bullets.Add(new Bullet { X = x, Y = y, Vx = (float)Math.Cos(a) * speed, Vy = (float)Math.Sin(a) * speed, Enemy = true });
    }

    void FireFan(float x, float y, double center, int count, double gap, float speed, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            double a = center + (i - (count - 1) / 2.0) * gap;
            bullets.Add(new Bullet { X = x, Y = y, Vx = (float)Math.Cos(a) * speed, Vy = (float)Math.Sin(a) * speed, Enemy = true, Color = color });
        }
    }

    void FireRing(float x, float y, int count, double offset, float speed, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            double a = offset + i * Math.PI * 2 / count;
            bullets.Add(new Bullet { X = x, Y = y, Vx = (float)Math.Cos(a) * speed, Vy = (float)Math.Sin(a) * speed, Enemy = true, Color = color });
        }
    }

    static int ScoreOf(EnemyType t) => t switch
    {
        EnemyType.Sway => 100,
        EnemyType.Curve => 150,
        EnemyType.Spread => 200,
        _ => 300
    };

}
