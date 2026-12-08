using ShootingGalaxy.Entities;

namespace ShootingGalaxy.Forms;

/// <summary>폭발 파티클 효과</summary>
public partial class GameForm
{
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

}
