using ShootingGalaxy.Entities;

namespace ShootingGalaxy.Forms;

/// <summary>타이머마다 실행되는 메인 게임 루프와 플레이어 이동·발사</summary>
public partial class GameForm
{
    void UpdateGame()
    {
        frame++;
        foreach (var s in stars)
        {
            // Stars rush faster during a boss fight for extra tension.
            s.Y += s.Speed * (phase == Phase.Boss && state == State.Playing ? 1.6f : 1f);
            if (s.Y > H) { var n = NewStar(-10); s.X = n.X; s.Y = n.Y; s.Speed = n.Speed; s.Len = n.Len; s.Color = n.Color; }
        }
        UpdateParticles();
        if (bannerTimer > 0) bannerTimer--;
        if (state != State.Playing) return;

        UpdatePlayer();
        UpdatePhase();

        foreach (var b in bullets) { b.X += b.Vx; b.Y += b.Vy; }
        bullets.RemoveAll(b => b.Y < -20 || b.Y > H + 20 || b.X < -20 || b.X > W + 20);

        foreach (var e in enemies) UpdateEnemy(e);
        enemies.RemoveAll(e => e.Y > H + 40 || e.Y < -80 || e.X < -60 || e.X > W + 60);

        if (boss != null) UpdateBoss(boss);

        HandlePlayerShots();
        HandlePlayerDamage();
    }

    void UpdatePlayer()
    {
        const float sp = 5f;
        if (keys.Contains(Keys.Left)) px -= sp;
        if (keys.Contains(Keys.Right)) px += sp;
        if (keys.Contains(Keys.Up)) py -= sp;
        if (keys.Contains(Keys.Down)) py += sp;
        px = Math.Clamp(px, 22, W - 22);
        py = Math.Clamp(py, 70, H - 50);

        if (shotCooldown > 0) shotCooldown--;
        if (keys.Contains(Keys.Space) && shotCooldown == 0)
        {
            bullets.Add(new Bullet { X = px - 11, Y = py - 20, Vy = -10 });
            bullets.Add(new Bullet { X = px + 11, Y = py - 20, Vy = -10 });
            shotCooldown = 9;
        }
    }

}
