using Godot;

namespace StopPlayingGod;

/// <summary>
/// World-space particle effects – fire and smoke on burning houses, golden sparkles for Bless, blue motes for
/// Inspire, a lightning bolt for Smite, red sparks for riots. One fixed pool of particle structs: nothing is
/// allocated while effects play.
/// </summary>
public sealed partial class FxLayer : Node2D
{
    private const int MaxParticles = 700;
    private const int MaxFires = 8;

    private readonly Particle[] _particles = new Particle[MaxParticles];
    private readonly Blaze[] _fires = new Blaze[MaxFires];
    private readonly Vector2[] _bolt = new Vector2[9];
    private readonly Spg.Core.Randomness.SeededRandom _rng = new(12345);
    private float _boltLife;
    private int _cursor;
    private bool _active;

    private struct Particle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Life;
        public float MaxLife;
        public float Size;
        public Color Colour;
        public bool Grows;
    }

    private struct Blaze
    {
        public Vector2 Position;
        public float Life;
    }

    /// <summary>Time multiplier (the smoke test shortens effects).</summary>
    public float TimeScale { get; set; } = 1;

    public float TileSize { get; set; } = 32;

    public void Fire(Vector2 at, float seconds = 6)
    {
        for (var i = 0; i < MaxFires; i++)
        {
            if (_fires[i].Life <= 0)
            {
                _fires[i] = new Blaze { Position = at, Life = seconds };
                _active = true;
                return;
            }
        }
    }

    public void Sparkles(Vector2 at, float radiusPx, Color colour, int count = 60)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = (float)(_rng.NextDouble() * Mathf.Tau);
            var r = (float)_rng.NextDouble() * radiusPx;
            var pos = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * r;
            Spawn(pos, new Vector2(0, -20 - (float)(_rng.NextDouble() * 30)), 0.8f + (float)_rng.NextDouble(), 1.5f + (float)(_rng.NextDouble() * 2), colour, false);
        }
    }

    public void Lightning(Vector2 target)
    {
        var top = target + new Vector2(-TileSize * 0.8f, -TileSize * 7);
        for (var i = 0; i < _bolt.Length; i++)
        {
            var t = i / (float)(_bolt.Length - 1);
            var jag = i == 0 || i == _bolt.Length - 1 ? 0 : ((float)_rng.NextDouble() - 0.5f) * TileSize * 0.9f;
            _bolt[i] = top.Lerp(target, t) + new Vector2(jag, 0);
        }

        _boltLife = 0.35f;
        Sparkles(target, TileSize * 0.6f, new Color(1f, 1f, 0.8f), 30);
        _active = true;
    }

    public void Riot(Vector2 at)
    {
        for (var i = 0; i < 40; i++)
        {
            var v = new Vector2(((float)_rng.NextDouble() - 0.5f) * 120, -40 - (float)(_rng.NextDouble() * 60));
            Spawn(at + new Vector2(((float)_rng.NextDouble() - 0.5f) * TileSize * 3, 0), v, 0.7f, 2, new Color(1f, 0.35f, 0.15f), false);
        }
    }

    public override void _Process(double delta)
    {
        if (!_active)
        {
            return;
        }

        var d = (float)delta / Mathf.Max(0.01f, TimeScale);
        var any = false;
        for (var i = 0; i < MaxFires; i++)
        {
            ref var f = ref _fires[i];
            if (f.Life <= 0)
            {
                continue;
            }

            any = true;
            f.Life -= d;
            var jitter = new Vector2(((float)_rng.NextDouble() - 0.5f) * TileSize * 0.6f, 0);
            Spawn(f.Position + jitter, new Vector2(jitter.X * 0.3f, -45), 0.6f, 4, new Color(1f, 0.55f + ((float)_rng.NextDouble() * 0.3f), 0.1f), false);
            if (_rng.NextDouble() < 0.4)
            {
                Spawn(f.Position + jitter + new Vector2(0, -TileSize * 0.5f), new Vector2(8, -25), 2.2f, 4, new Color(0.25f, 0.25f, 0.25f, 0.6f), true);
            }
        }

        for (var i = 0; i < MaxParticles; i++)
        {
            ref var p = ref _particles[i];
            if (p.Life <= 0)
            {
                continue;
            }

            any = true;
            p.Life -= d;
            p.Position += p.Velocity * d;
        }

        if (_boltLife > 0)
        {
            _boltLife -= d;
            any = true;
        }

        _active = any;
        QueueRedraw();
    }

    public override void _Draw()
    {
        for (var i = 0; i < MaxParticles; i++)
        {
            var p = _particles[i];
            if (p.Life <= 0)
            {
                continue;
            }

            var k = p.Life / p.MaxLife;
            var size = p.Grows ? p.Size * (2 - k) : p.Size * (0.4f + (0.6f * k));
            DrawCircle(p.Position, size, p.Colour with { A = p.Colour.A * k });
        }

        if (_boltLife > 0)
        {
            var alpha = Mathf.Clamp(_boltLife / 0.35f, 0, 1);
            DrawPolyline(_bolt, new Color(0.8f, 0.85f, 1f, alpha * 0.5f), 7);
            DrawPolyline(_bolt, new Color(1f, 1f, 1f, alpha), 2.5f);
        }
    }

    private void Spawn(Vector2 pos, Vector2 velocity, float life, float size, Color colour, bool grows)
    {
        for (var n = 0; n < MaxParticles; n++)
        {
            _cursor = (_cursor + 1) % MaxParticles;
            if (_particles[_cursor].Life <= 0)
            {
                _particles[_cursor] = new Particle { Position = pos, Velocity = velocity, Life = life, MaxLife = life, Size = size, Colour = colour, Grows = grows };
                _active = true;
                return;
            }
        }
    }
}
