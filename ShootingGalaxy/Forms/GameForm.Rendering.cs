using System.Drawing.Drawing2D;
using ShootingGalaxy.Entities;

namespace ShootingGalaxy.Forms;

/// <summary>화면 그리기: 배경, 기체, 탄, HUD, 타이틀/게임오버 화면</summary>
public partial class GameForm
{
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

        if (state == State.Clear)
        {
            Color glow = frame / 20 % 2 == 0 ? helpColor : Color.White;
            DrawCentered(g, "GAME CLEAR!", titleFont, glow, H / 2f - 50);
            DrawCentered(g, $"FINAL SCORE  {score}", subFont, helpColor, H / 2f + 5);
            DrawCentered(g, "PRESS ENTER TO PLAY AGAIN", subFont, Color.White, H / 2f + 40);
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
}
