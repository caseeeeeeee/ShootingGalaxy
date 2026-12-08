using ShootingGalaxy.Entities;

namespace ShootingGalaxy.Forms;

/// <summary>게임 창: 상수, 게임 상태 필드, 초기화와 게임 시작</summary>
public partial class GameForm : Form
{
    enum State { Title, Playing, GameOver, Clear }
    enum Phase { Normal, Warning, Boss }

    const int W = 450, H = 540;
    const int MaxLife = 3;
    const int FirstBossScore = 5000;
    const int BossTimeFrames = 60 * 90; // a boss also arrives after 90 s without one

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
