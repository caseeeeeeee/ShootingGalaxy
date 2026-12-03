using System.Drawing.Drawing2D;

namespace ShootingGalaxy;

public class GameForm : Form
{
    enum State { Title, Playing, GameOver }
    enum Phase { Normal, Warning, Boss }

    // Sway: zig-zags down, aimed single shot
    // Spread: flies straight down, 3-way fan shot
    // Curve: enters from a side and sweeps across, quick aimed shot
    // Turret: descends, stops, fires a ring of bullets, then leaves
    enum EnemyType { Sway, Spread, Curve, Turret }

    const int W = 450, H = 540;
    const int MaxLife = 3;
    const int FirstBossScore = 5000;
    const int BossTimeFrames = 60 * 90; // a boss also arrives after 90 s without one

    class Star { public float X, Y, Speed, Len; public Color Color; }
    class Bullet { public float X, Y, Vx, Vy; public bool Enemy; public Color Color = Color.OrangeRed; }
    class Particle { public float X, Y, Vx, Vy, Life; public Color Color; }
    class Enemy
    {
        public EnemyType Type;
        public float X, Y, Vx, Vy, Phase, BaseX, StopY;
        public int Hp, FireCooldown, Timer;
    }
    class Boss
    {
        public float X, Y, Vx = 1.5f, Angle;
        public int Hp, MaxHp, Timer, Flash;
        public int Pattern => Hp > MaxHp * 2 / 3 ? 0 : Hp > MaxHp / 3 ? 1 : 2;
    }

    readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    readonly HashSet<Keys> keys = new();
    readonly Random rnd = new();

    readonly List<Star> stars = new();
    readonly List<Bullet> bullets = new();
    readonly List<Enemy> enemies = new();
    readonly List<Particle> particles = new();

    State state = State.Title;
    Phase phase = Phase.Normal;
    Boss? boss;
    float px, py;
    int score, life, shotCooldown, spawnTimer, invincible, frame;
    int stage, nextBossScore, framesSinceBoss, phaseTimer, bannerTimer;
    string banner = "";

    readonly Font hudFont = new("Segoe UI", 15, FontStyle.Bold);
    readonly Font smallFont = new("Segoe UI", 9, FontStyle.Bold);
    readonly Font helpFont = new("Segoe UI", 8.5f, FontStyle.Bold);
    readonly Font titleFont = new("Segoe UI", 30, FontStyle.Bold);
    readonly Font subFont = new("Segoe UI", 12, FontStyle.Bold);
    readonly Color bg = Color.FromArgb(38, 36, 72);
    readonly Color helpColor = Color.FromArgb(240, 200, 40);

    public GameForm()
    {
        Text = "SHOOTING GALAXY VER 1.0.0";
        ClientSize = new Size(W, H);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = bg;
        DoubleBuffered = true;
        KeyPreview = true;

        for (int i = 0; i < 60; i++) stars.Add(NewStar(rnd.Next(H)));

        timer.Tick += (_, _) => { UpdateGame(); Invalidate(); };
        timer.Start();
    }

    Star NewStar(float y)
    {
        int c = rnd.Next(170, 256);
        return new Star
        {
            X = rnd.Next(W), Y = y,
            Speed = 1f + (float)rnd.NextDouble() * 5f,
            Len = rnd.Next(1, 4) == 1 ? rnd.Next(6, 16) : 2,
            Color = rnd.Next(5) == 0 ? Color.FromArgb(c, 230, 170, 80) : Color.FromArgb(c, 220, 220, 210)
        };
    }

    void StartGame()
    {
        bullets.Clear(); enemies.Clear(); particles.Clear();
        boss = null;
        px = W / 2f; py = H - 90;
        score = 0; life = MaxLife; shotCooldown = 0; spawnTimer = 0; invincible = 60;
        stage = 1; nextBossScore = FirstBossScore; framesSinceBoss = 0;
        phase = Phase.Normal;
        ShowBanner("STAGE 1");
        state = State.Playing;
    }

    void ShowBanner(string text) { banner = text; bannerTimer = 120; }

    // ---------- Input ----------
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Arrow keys would otherwise be swallowed for focus navigation.
        if (keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
        {
            keys.Add(keyData);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        keys.Add(e.KeyCode);
        switch (e.KeyCode)
        {
            case Keys.Q: Close(); break;
            case Keys.R: state = State.Title; break;
            case Keys.Enter when state != State.Playing: StartGame(); break;
        }
    }

    protected override void OnKeyUp(KeyEventArgs e) => keys.Remove(e.KeyCode);

    protected override void OnDeactivate(EventArgs e) { keys.Clear(); base.OnDeactivate(e); }

    // ---------- Update ----------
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
        if (life < MaxLife) life++; // reward: recover one heart
        stage++;
        nextBossScore = score + 6000 + stage * 1000;
        framesSinceBoss = 0;
        phase = Phase.Normal;
        ShowBanner($"BOSS CLEAR!  STAGE {stage}");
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

    void Explode(float x, float y, Color c, int count)
    {
        for (int i = 0; i < count; i++)
        {
            double a = rnd.NextDouble() * Math.PI * 2, s = 1 + rnd.NextDouble() * 4;
            particles.Add(new Particle { X = x, Y = y, Vx = (float)(Math.Cos(a) * s), Vy = (float)(Math.Sin(a) * s), Life = 1f, Color = c });
        }
    }

    void UpdateParticles()
    {
        foreach (var p in particles) { p.X += p.Vx; p.Y += p.Vy; p.Vx *= 0.95f; p.Vy *= 0.95f; p.Life -= 0.025f; }
        particles.RemoveAll(p => p.Life <= 0);
    }

    // ---------- Drawing ----------
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(bg);

        foreach (var s in stars)
        {
            using var pen = new Pen(s.Color, s.Len > 2 ? 2 : 1.5f);
            g.DrawLine(pen, s.X, s.Y, s.X, s.Y + s.Len);
        }

        if (state == State.Title) { DrawTitle(g); return; }

        foreach (var en in enemies) DrawEnemy(g, en);
        if (boss != null) DrawBoss(g, boss);
        foreach (var b in bullets) DrawBullet(g, b);
        if (state == State.Playing && (invincible == 0 || frame / 4 % 2 == 0)) DrawPlayer(g, px, py);
        foreach (var p in particles)
        {
            using var br = new SolidBrush(Color.FromArgb((int)(p.Life * 255), p.Color));
            g.FillEllipse(br, p.X - 2, p.Y - 2, 4, 4);
        }

        DrawHud(g);

        if (state == State.Playing && phase == Phase.Warning && frame / 15 % 2 == 0)
        {
            using var band = new SolidBrush(Color.FromArgb(110, 200, 0, 0));
            g.FillRectangle(band, 0, H / 2f - 35, W, 70);
            DrawCentered(g, "WARNING", titleFont, Color.White, H / 2f - 30);
        }
        if (state == State.Playing && bannerTimer > 0 && phase != Phase.Warning)
            DrawCentered(g, banner, subFont, helpColor, H / 2f - 10);

        if (state == State.GameOver)
        {
            DrawCentered(g, "GAME OVER", titleFont, Color.White, H / 2f - 50);
            DrawCentered(g, $"FINAL SCORE  {score}   (STAGE {stage})", subFont, helpColor, H / 2f + 5);
            DrawCentered(g, "PRESS ENTER TO RETRY", subFont, Color.White, H / 2f + 40);
        }
    }

    void DrawTitle(Graphics g)
    {
        DrawCentered(g, "SHOOTING", titleFont, Color.White, 150);
        DrawCentered(g, "GALAXY", titleFont, helpColor, 195);
        DrawPlayer(g, W / 2f, 320);
        if (frame / 30 % 2 == 0) DrawCentered(g, "PRESS ENTER TO START", subFont, Color.White, 390);
        DrawHelp(g);
    }

    void DrawHud(Graphics g)
    {
        using var white = new SolidBrush(Color.FromArgb(240, 240, 230));
        g.DrawString("SCORE", hudFont, white, 8, 18);
        g.DrawString(score.ToString(), hudFont, white, 155, 18);
        g.DrawString("LIFE", hudFont, white, 258, 18);
        for (int i = 0; i < life; i++) DrawHeart(g, 340 + i * 22, 32);
        g.DrawString($"STAGE {stage}", smallFont, white, 10, 50);

        if (boss != null)
        {
            const float bx = 115, by = 54, bw = W - 130, bh = 9;
            g.DrawString("BOSS", smallFont, Brushes.OrangeRed, bx - 40, by - 4);
            using var back = new SolidBrush(Color.FromArgb(70, 70, 90));
            g.FillRectangle(back, bx, by, bw, bh);
            Color fill = boss.Pattern switch { 0 => Color.LimeGreen, 1 => Color.Orange, _ => Color.Red };
            using var front = new SolidBrush(fill);
            g.FillRectangle(front, bx, by, bw * boss.Hp / boss.MaxHp, bh);
            g.DrawRectangle(Pens.White, bx, by, bw, bh);
        }
        DrawHelp(g);
    }

    void DrawHelp(Graphics g) =>
        DrawCentered(g, "MOVE : ← → ↑ ↓     ATTACK : SPACE BAR     MAIN : R     EXIT : Q", helpFont, helpColor, H - 20);

    void DrawCentered(Graphics g, string text, Font font, Color color, float y)
    {
        var size = g.MeasureString(text, font);
        using var br = new SolidBrush(color);
        g.DrawString(text, font, br, (W - size.Width) / 2, y);
    }

    static void DrawHeart(Graphics g, float cx, float cy)
    {
        using var path = new GraphicsPath();
        path.AddBezier(cx, cy + 8, cx - 12, cy, cx - 9, cy - 10, cx, cy - 4);
        path.AddBezier(cx, cy - 4, cx + 9, cy - 10, cx + 12, cy, cx, cy + 8);
        g.FillPath(Brushes.Red, path);
    }

    static void DrawBullet(Graphics g, Bullet b)
    {
        if (b.Enemy)
        {
            using var glow = new SolidBrush(Color.FromArgb(90, b.Color));
            g.FillEllipse(glow, b.X - 6, b.Y - 6, 12, 12);
            using var core = new SolidBrush(b.Color);
            g.FillEllipse(core, b.X - 3.5f, b.Y - 3.5f, 7, 7);
            return;
        }
        // Blue teardrop
        using var path = new GraphicsPath();
        path.AddBezier(b.X, b.Y - 8, b.X + 4, b.Y, b.X + 4, b.Y + 6, b.X, b.Y + 6);
        path.AddBezier(b.X, b.Y + 6, b.X - 4, b.Y + 6, b.X - 4, b.Y, b.X, b.Y - 8);
        using var br = new SolidBrush(Color.FromArgb(60, 130, 240));
        g.FillPath(br, path);
    }

    static void DrawPlayer(Graphics g, float x, float y)
    {
        PointF[] wings = { new(x, y - 6), new(x + 22, y + 10), new(x + 20, y + 18), new(x, y + 12), new(x - 20, y + 18), new(x - 22, y + 10) };
        using (var br = new SolidBrush(Color.FromArgb(150, 160, 180))) g.FillPolygon(br, wings);
        g.DrawPolygon(Pens.DimGray, wings);

        using (var pod = new SolidBrush(Color.FromArgb(200, 205, 220)))
        {
            g.FillRectangle(pod, x - 15, y + 6, 6, 14);
            g.FillRectangle(pod, x + 9, y + 6, 6, 14);
        }

        PointF[] body = { new(x, y - 22), new(x + 7, y - 6), new(x + 6, y + 16), new(x, y + 20), new(x - 6, y + 16), new(x - 7, y - 6) };
        using (var br = new LinearGradientBrush(new PointF(x - 7, y), new PointF(x + 7, y), Color.FromArgb(230, 232, 240), Color.FromArgb(120, 125, 140)))
            g.FillPolygon(br, body);
        g.DrawPolygon(Pens.DimGray, body);

        using (var cp = new SolidBrush(Color.FromArgb(70, 140, 230))) g.FillEllipse(cp, x - 3, y - 10, 6, 10);

        using var flame = new SolidBrush(Color.FromArgb(200, 120, 200, 255));
        g.FillEllipse(flame, x - 3, y + 19, 6, 6 + (Environment.TickCount / 60 % 3) * 2);
    }

    void DrawEnemy(Graphics g, Enemy e)
    {
        switch (e.Type)
        {
            case EnemyType.Sway: DrawBat(g, e, Color.FromArgb(130, 60, 70), 1f); break;
            case EnemyType.Curve: DrawBat(g, e, Color.FromArgb(50, 120, 110), 0.8f); break;
            case EnemyType.Spread: DrawSpread(g, e); break;
            case EnemyType.Turret: DrawTurret(g, e); break;
        }
    }

    void DrawBat(Graphics g, Enemy e, Color wingColor, float s)
    {
        float x = e.X, y = e.Y;
        float flap = (float)Math.Sin(frame * 0.2 + e.Phase) * 3;
        PointF P(float dx, float dy) => new(x + dx * s, y + dy * s);
        PointF[] wings =
        {
            P(0, -6), P(14, -12), P(24, -6 + flap), P(22, 6 + flap), P(14, 2), P(8, 10),
            P(0, 4), P(-8, 10), P(-14, 2), P(-22, 6 + flap), P(-24, -6 + flap), P(-14, -12)
        };
        using (var br = new SolidBrush(wingColor)) g.FillPolygon(br, wings);
        using (var pen = new Pen(Color.FromArgb(25, 20, 30), 2)) g.DrawPolygon(pen, wings);
        using (var body = new SolidBrush(Color.FromArgb(200, 170, 175))) g.FillEllipse(body, x - 7 * s, y - 8 * s, 14 * s, 20 * s);
        g.DrawEllipse(Pens.Black, x - 7 * s, y - 8 * s, 14 * s, 20 * s);
        using (var core = new SolidBrush(Color.FromArgb(120, 230, 255))) g.FillEllipse(core, x - 3 * s, y + 4 * s, 6 * s, 8 * s);
    }

    static void DrawSpread(Graphics g, Enemy e)
    {
        float x = e.X, y = e.Y;
        // Arrow-head fighter pointing down
        PointF[] hull = { new(x, y + 18), new(x + 20, y - 10), new(x + 8, y - 6), new(x, y - 16), new(x - 8, y - 6), new(x - 20, y - 10) };
        using (var br = new SolidBrush(Color.FromArgb(190, 110, 40))) g.FillPolygon(br, hull);
        using (var pen = new Pen(Color.FromArgb(40, 25, 10), 2)) g.DrawPolygon(pen, hull);
        using var eye = new SolidBrush(Color.Gold);
        g.FillEllipse(eye, x - 4, y - 2, 8, 8);
    }

    void DrawTurret(Graphics g, Enemy e)
    {
        float x = e.X, y = e.Y;
        using (var ring = new Pen(Color.FromArgb(150, 110, 200), 3))
        {
            float r = 20 + (float)Math.Sin(frame * 0.15) * 2;
            g.DrawEllipse(ring, x - r, y - r, r * 2, r * 2);
        }
        using (var br = new SolidBrush(Color.FromArgb(80, 60, 120))) g.FillEllipse(br, x - 15, y - 15, 30, 30);
        for (int i = 0; i < 4; i++)
        {
            double a = e.Timer * 0.05 + i * Math.PI / 2;
            float cx = x + (float)Math.Cos(a) * 15, cy = y + (float)Math.Sin(a) * 15;
            g.FillEllipse(Brushes.Plum, cx - 4, cy - 4, 8, 8);
        }
        g.FillEllipse(Brushes.White, x - 5, y - 5, 10, 10);
    }

    void DrawBoss(Graphics g, Boss b)
    {
        float x = b.X, y = b.Y;
        Color hullColor = b.Flash > 0 ? Color.White : b.Pattern switch
        {
            0 => Color.FromArgb(110, 70, 90),
            1 => Color.FromArgb(140, 70, 50),
            _ => Color.FromArgb(160, 30, 40)
        };

        // Big wings
        PointF[] wings =
        {
            new(x - 70, y - 10), new(x - 40, y - 30), new(x, y - 22), new(x + 40, y - 30), new(x + 70, y - 10),
            new(x + 60, y + 20), new(x + 30, y + 10), new(x, y + 36), new(x - 30, y + 10), new(x - 60, y + 20)
        };
        using (var br = new SolidBrush(hullColor)) g.FillPolygon(br, wings);
        using (var pen = new Pen(Color.FromArgb(20, 15, 25), 3)) g.DrawPolygon(pen, wings);

        // Cannons
        using (var gun = new SolidBrush(Color.FromArgb(90, 90, 100)))
        {
            g.FillRectangle(gun, x - 44, y + 4, 8, 22);
            g.FillRectangle(gun, x + 36, y + 4, 8, 22);
        }

        // Core body
        using (var body = new LinearGradientBrush(new PointF(x, y - 25), new PointF(x, y + 30), Color.FromArgb(210, 200, 210), Color.FromArgb(90, 80, 100)))
            g.FillEllipse(body, x - 24, y - 25, 48, 55);
        g.DrawEllipse(Pens.Black, x - 24, y - 25, 48, 55);

        // Pulsing eye
        float pulse = 8 + (float)Math.Sin(frame * 0.2) * 2;
        Color eyeColor = b.Pattern == 2 ? Color.Red : Color.FromArgb(120, 230, 255);
        using (var glow = new SolidBrush(Color.FromArgb(80, eyeColor))) g.FillEllipse(glow, x - pulse * 1.8f, y - pulse * 1.8f + 4, pulse * 3.6f, pulse * 3.6f);
        using (var eye = new SolidBrush(eyeColor)) g.FillEllipse(eye, x - pulse, y - pulse + 4, pulse * 2, pulse * 2);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            hudFont.Dispose(); smallFont.Dispose(); helpFont.Dispose(); titleFont.Dispose(); subFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
