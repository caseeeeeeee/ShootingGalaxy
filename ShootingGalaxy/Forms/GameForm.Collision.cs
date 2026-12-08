using ShootingGalaxy.Entities;

namespace ShootingGalaxy.Forms;

/// <summary>충돌 판정: 플레이어 탄 → 적/보스, 적 탄/적 → 플레이어</summary>
public partial class GameForm
{
    void HandlePlayerShots()
    {
        foreach (var b in bullets.Where(b => !b.Enemy).ToList())
        {
            if (boss != null && boss.Y > 0 && Math.Abs(boss.X - b.X) < 55 && Math.Abs(boss.Y - b.Y) < 32)
            {
                bullets.Remove(b);
                boss.Hp--;
                boss.Flash = 3;
                Explode(b.X, b.Y, Color.White, 3);
                if (boss.Hp <= 0) DefeatBoss();
                continue;
            }

            var hit = enemies.FirstOrDefault(e => Math.Abs(e.X - b.X) < 22 && Math.Abs(e.Y - b.Y) < 18);
            if (hit == null) continue;
            bullets.Remove(b);
            if (--hit.Hp <= 0)
            {
                enemies.Remove(hit);
                score += ScoreOf(hit.Type);
                Explode(hit.X, hit.Y, Color.OrangeRed, 22);
            }
            else Explode(b.X, b.Y, Color.White, 4);
        }
    }

    void DefeatBoss()
    {
        var b = boss!;
        for (int i = 0; i < 6; i++) Explode(b.X + rnd.Next(-45, 46), b.Y + rnd.Next(-25, 26), i % 2 == 0 ? Color.Orange : Color.White, 30);
        score += 5000 * stage;
        boss = null;
        bullets.RemoveAll(x => x.Enemy);
        // 보스를 쓰러뜨리면 게임 클리어: 게임을 끝내고 클리어 화면을 띄운다.
        enemies.Clear();
        phase = Phase.Normal;
        state = State.Clear;
    }

    void HandlePlayerDamage()
    {
        if (invincible > 0) { invincible--; return; }

        var eb = bullets.FirstOrDefault(b => b.Enemy && Math.Abs(b.X - px) < 10 && Math.Abs(b.Y - py) < 14);
        var ee = enemies.FirstOrDefault(e => Math.Abs(e.X - px) < 30 && Math.Abs(e.Y - py) < 28);
        bool bossHit = boss != null && Math.Abs(boss.X - px) < 60 && Math.Abs(boss.Y - py) < 40;
        if (eb == null && ee == null && !bossHit) return;

        if (eb != null) bullets.Remove(eb);
        if (ee != null) { enemies.Remove(ee); Explode(ee.X, ee.Y, Color.OrangeRed, 22); }
        life--;
        invincible = 90;
        Explode(px, py, Color.DeepSkyBlue, 18);
        if (life <= 0)
        {
            Explode(px, py, Color.White, 40);
            state = State.GameOver;
        }
    }

}
