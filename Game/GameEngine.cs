namespace CrimsonSurvivors.Game;

public enum GamePhase { Start, Playing, LevelUp, GameOver }
public enum WeaponKind { MagicBolt, HolyAura, OrbitBlades }
public enum EnemyKind { Ghoul, Bat, Brute }

public sealed class Enemy
{
    public float X, Y;
    public float Hp, MaxHp;
    public float Speed;
    public float Radius;
    public float Damage;
    public int XpValue;
    public EnemyKind Kind;
    public float BladeHitTimer;
    public float KnockX, KnockY;
}

public sealed class Projectile
{
    public float X, Y, Vx, Vy;
    public float Damage;
    public float Life;
}

public sealed class Gem
{
    public float X, Y;
    public int Value;
    public bool Big;
    public bool Magnetized;
}

public sealed class FloatText
{
    public float X, Y;
    public float Value;
    public bool Crit;
    public float Life;
    public float MaxLife;
}

public sealed class Weapon
{
    public WeaponKind Kind;
    public int Level = 1;
    public float Damage;
    public float Cooldown;
    public float Timer;
    public int Count = 1;      // projectiles / blades
    public float Radius;       // aura / orbit radius
}

public sealed class UpgradeChoice
{
    public required string Title;
    public required string Desc;
    public required Action<GameEngine> Apply;
}

public sealed class GameEngine
{
    private readonly Random _rng = new();

    public GamePhase Phase { get; private set; } = GamePhase.Start;

    // Player
    public float PlayerX, PlayerY;
    public float PlayerHp = 100f, PlayerMaxHp = 100f;
    public float PlayerSpeed = 230f;
    public float PlayerRadius = 16f;
    public float InvulnTimer;
    public float RegenPerSec;
    public float MagnetRadius = 95f;
    public float GlobalDamageMul = 1f;
    public float GlobalCooldownMul = 1f;
    public float CritChance = 0.10f;
    public float FacingX = 1f, FacingY;

    // Progression
    public int Level = 1;
    public int Xp;
    public int XpNeeded = 5;
    public int Kills;
    public float Elapsed;

    public List<Enemy> Enemies { get; } = new();
    public List<Projectile> Projectiles { get; } = new();
    public List<Gem> Gems { get; } = new();
    public List<FloatText> Texts { get; } = new();
    public List<Weapon> Weapons { get; } = new();
    public List<UpgradeChoice> CurrentChoices { get; } = new();

    private float _spawnTimer;
    private float _auraTimer;
    private float _bladeAngle;
    private const int MaxEnemies = 300;
    private const int MaxTexts = 220;

    public float ViewW = 1280f, ViewH = 720f;

    public GameEngine() => Reset();

    public void Reset()
    {
        PlayerX = 0; PlayerY = 0;
        PlayerMaxHp = 100f; PlayerHp = PlayerMaxHp;
        PlayerSpeed = 230f;
        InvulnTimer = 0; RegenPerSec = 0;
        MagnetRadius = 95f;
        GlobalDamageMul = 1f; GlobalCooldownMul = 1f;
        CritChance = 0.10f;
        Level = 1; Xp = 0; XpNeeded = 5;
        Kills = 0; Elapsed = 0;
        Enemies.Clear(); Projectiles.Clear(); Gems.Clear(); Texts.Clear();
        Weapons.Clear();
        Weapons.Add(new Weapon { Kind = WeaponKind.MagicBolt, Damage = 12f, Cooldown = 0.8f, Count = 1 });
        _spawnTimer = 0.5f; _auraTimer = 0; _bladeAngle = 0;
        Phase = GamePhase.Start;
    }

    public void StartGame()
    {
        Reset();
        Phase = GamePhase.Playing;
    }

    public Weapon? GetWeapon(WeaponKind kind) => Weapons.FirstOrDefault(w => w.Kind == kind);

    public void Tick(float dt, float moveX, float moveY)
    {
        if (Phase != GamePhase.Playing) return;
        if (dt <= 0f) return;
        if (dt > 0.05f) dt = 0.05f;

        Elapsed += dt;

        // --- Player movement ---
        float len = MathF.Sqrt(moveX * moveX + moveY * moveY);
        if (len > 0.01f)
        {
            float nx = moveX / len, ny = moveY / len;
            PlayerX += nx * PlayerSpeed * dt;
            PlayerY += ny * PlayerSpeed * dt;
            FacingX = nx; FacingY = ny;
        }

        if (InvulnTimer > 0f) InvulnTimer -= dt;
        if (RegenPerSec > 0f && PlayerHp < PlayerMaxHp)
            PlayerHp = MathF.Min(PlayerMaxHp, PlayerHp + RegenPerSec * dt);

        SpawnEnemies(dt);
        UpdateEnemies(dt);
        UpdateWeapons(dt);
        UpdateProjectiles(dt);
        UpdateGems(dt);
        UpdateTexts(dt);
    }

    private void SpawnEnemies(float dt)
    {
        _spawnTimer -= dt;
        if (_spawnTimer > 0f || Enemies.Count >= MaxEnemies) return;

        float interval = MathF.Max(0.30f, 1.5f - Elapsed * 0.011f);
        _spawnTimer = interval;
        int batch = 1 + (int)(Elapsed / 45f);
        float hpScale = 1f + Elapsed / 60f * 0.38f;
        float spawnDist = MathF.Max(ViewW, ViewH) * 0.62f + 70f;

        for (int i = 0; i < batch && Enemies.Count < MaxEnemies; i++)
        {
            float ang = (float)(_rng.NextDouble() * Math.PI * 2);
            float sx = PlayerX + MathF.Cos(ang) * spawnDist;
            float sy = PlayerY + MathF.Sin(ang) * spawnDist;

            EnemyKind kind = EnemyKind.Ghoul;
            double roll = _rng.NextDouble();
            if (Elapsed > 110f && roll < 0.16) kind = EnemyKind.Brute;
            else if (Elapsed > 40f && roll < 0.42) kind = EnemyKind.Bat;

            var e = new Enemy { X = sx, Y = sy, Kind = kind };
            switch (kind)
            {
                case EnemyKind.Ghoul:
                    e.MaxHp = 20f * hpScale; e.Speed = 92f; e.Radius = 15f; e.Damage = 8f; e.XpValue = 1;
                    break;
                case EnemyKind.Bat:
                    e.MaxHp = 11f * hpScale; e.Speed = 175f; e.Radius = 11f; e.Damage = 5f; e.XpValue = 1;
                    break;
                case EnemyKind.Brute:
                    e.MaxHp = 130f * hpScale; e.Speed = 56f; e.Radius = 27f; e.Damage = 18f; e.XpValue = 5;
                    break;
            }
            e.Hp = e.MaxHp;
            Enemies.Add(e);
        }
    }

    private void UpdateEnemies(float dt)
    {
        // Move toward player + knockback decay
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            float dx = PlayerX - e.X, dy = PlayerY - e.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d > 0.001f)
            {
                e.X += dx / d * e.Speed * dt;
                e.Y += dy / d * e.Speed * dt;
            }
            e.X += e.KnockX * dt;
            e.Y += e.KnockY * dt;
            e.KnockX *= 0.86f; e.KnockY *= 0.86f;
            if (e.BladeHitTimer > 0f) e.BladeHitTimer -= dt;

            // Contact damage
            float touch = e.Radius + PlayerRadius;
            if (d < touch && InvulnTimer <= 0f)
            {
                PlayerHp -= e.Damage;
                InvulnTimer = 0.6f;
                e.KnockX = -dx / MathF.Max(d, 0.001f) * 160f;
                e.KnockY = -dy / MathF.Max(d, 0.001f) * 160f;
                if (PlayerHp <= 0f)
                {
                    PlayerHp = 0f;
                    Phase = GamePhase.GameOver;
                    return;
                }
            }
        }

        // Separation (pairwise, capped enemy count keeps this cheap)
        for (int i = 0; i < Enemies.Count; i++)
        {
            var a = Enemies[i];
            for (int j = i + 1; j < Enemies.Count; j++)
            {
                var b = Enemies[j];
                float dx = b.X - a.X, dy = b.Y - a.Y;
                float minDist = a.Radius + b.Radius;
                float d2 = dx * dx + dy * dy;
                if (d2 < minDist * minDist && d2 > 0.0001f)
                {
                    float d = MathF.Sqrt(d2);
                    float push = (minDist - d) * 0.5f;
                    float ux = dx / d, uy = dy / d;
                    a.X -= ux * push; a.Y -= uy * push;
                    b.X += ux * push; b.Y += uy * push;
                }
            }
        }
    }

    private void UpdateWeapons(float dt)
    {
        foreach (var w in Weapons)
        {
            switch (w.Kind)
            {
                case WeaponKind.MagicBolt:
                    w.Timer -= dt;
                    if (w.Timer <= 0f)
                    {
                        var target = NearestEnemy(760f);
                        if (target != null)
                        {
                            w.Timer = w.Cooldown * GlobalCooldownMul;
                            float baseAng = MathF.Atan2(target.Y - PlayerY, target.X - PlayerX);
                            for (int k = 0; k < w.Count; k++)
                            {
                                float spread = (k - (w.Count - 1) / 2f) * 0.14f;
                                float ang = baseAng + spread;
                                Projectiles.Add(new Projectile
                                {
                                    X = PlayerX, Y = PlayerY,
                                    Vx = MathF.Cos(ang) * 540f,
                                    Vy = MathF.Sin(ang) * 540f,
                                    Damage = w.Damage,
                                    Life = 1.6f
                                });
                            }
                        }
                        else w.Timer = 0.08f;
                    }
                    break;

                case WeaponKind.HolyAura:
                    _auraTimer -= dt;
                    if (_auraTimer <= 0f)
                    {
                        _auraTimer = 0.35f;
                        for (int i = Enemies.Count - 1; i >= 0; i--)
                        {
                            var e = Enemies[i];
                            float dx = e.X - PlayerX, dy = e.Y - PlayerY;
                            if (dx * dx + dy * dy <= (w.Radius + e.Radius) * (w.Radius + e.Radius))
                                DamageEnemy(i, w.Damage);
                        }
                    }
                    break;

                case WeaponKind.OrbitBlades:
                    _bladeAngle += 2.6f * dt;
                    for (int b = 0; b < w.Count; b++)
                    {
                        float ang = _bladeAngle + b * (MathF.PI * 2f / w.Count);
                        float bx = PlayerX + MathF.Cos(ang) * w.Radius;
                        float by = PlayerY + MathF.Sin(ang) * w.Radius;
                        for (int i = Enemies.Count - 1; i >= 0; i--)
                        {
                            var e = Enemies[i];
                            if (e.BladeHitTimer > 0f) continue;
                            float dx = e.X - bx, dy = e.Y - by;
                            float rr = e.Radius + 14f;
                            if (dx * dx + dy * dy <= rr * rr)
                            {
                                e.BladeHitTimer = 0.45f;
                                DamageEnemy(i, w.Damage);
                            }
                        }
                    }
                    break;
            }
        }
    }

    public (float X, float Y)[] BladePositions()
    {
        var w = GetWeapon(WeaponKind.OrbitBlades);
        if (w == null) return Array.Empty<(float, float)>();
        var pts = new (float, float)[w.Count];
        for (int b = 0; b < w.Count; b++)
        {
            float ang = _bladeAngle + b * (MathF.PI * 2f / w.Count);
            pts[b] = (PlayerX + MathF.Cos(ang) * w.Radius, PlayerY + MathF.Sin(ang) * w.Radius);
        }
        return pts;
    }

    private Enemy? NearestEnemy(float maxDist)
    {
        Enemy? best = null;
        float bestD2 = maxDist * maxDist;
        foreach (var e in Enemies)
        {
            float dx = e.X - PlayerX, dy = e.Y - PlayerY;
            float d2 = dx * dx + dy * dy;
            if (d2 < bestD2) { bestD2 = d2; best = e; }
        }
        return best;
    }

    private void UpdateProjectiles(float dt)
    {
        for (int i = Projectiles.Count - 1; i >= 0; i--)
        {
            var p = Projectiles[i];
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Life -= dt;
            bool dead = p.Life <= 0f;
            if (!dead)
            {
                for (int j = Enemies.Count - 1; j >= 0; j--)
                {
                    var e = Enemies[j];
                    float dx = e.X - p.X, dy = e.Y - p.Y;
                    float rr = e.Radius + 5f;
                    if (dx * dx + dy * dy <= rr * rr)
                    {
                        DamageEnemy(j, p.Damage);
                        dead = true;
                        break;
                    }
                }
            }
            if (dead) Projectiles.RemoveAt(i);
        }
    }

    private void DamageEnemy(int index, float rawDamage)
    {
        if (index < 0 || index >= Enemies.Count) return;
        var e = Enemies[index];
        bool crit = _rng.NextDouble() < CritChance;
        float dmg = rawDamage * GlobalDamageMul * (crit ? 2f : 1f);
        e.Hp -= dmg;

        if (Texts.Count < MaxTexts)
        {
            Texts.Add(new FloatText
            {
                X = e.X + (float)(_rng.NextDouble() * 16 - 8),
                Y = e.Y - e.Radius - 4f,
                Value = dmg,
                Crit = crit,
                Life = 0.75f,
                MaxLife = 0.75f
            });
        }

        if (e.Hp <= 0f)
        {
            Kills++;
            Gems.Add(new Gem { X = e.X, Y = e.Y, Value = e.XpValue, Big = e.XpValue >= 5 });
            Enemies.RemoveAt(index);
        }
    }

    private void UpdateGems(float dt)
    {
        for (int i = Gems.Count - 1; i >= 0; i--)
        {
            var g = Gems[i];
            float dx = PlayerX - g.X, dy = PlayerY - g.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (!g.Magnetized && d <= MagnetRadius) g.Magnetized = true;
            if (g.Magnetized && d > 0.001f)
            {
                float pull = 560f;
                g.X += dx / d * pull * dt;
                g.Y += dy / d * pull * dt;
            }
            if (d <= PlayerRadius + 10f)
            {
                GainXp(g.Value);
                Gems.RemoveAt(i);
            }
        }
    }

    private void GainXp(int value)
    {
        Xp += value;
        if (Xp >= XpNeeded && Phase == GamePhase.Playing)
        {
            Xp -= XpNeeded;
            Level++;
            XpNeeded = 5 + (Level - 1) * 4;
            BuildChoices();
            Phase = GamePhase.LevelUp;
        }
    }

    private void UpdateTexts(float dt)
    {
        for (int i = Texts.Count - 1; i >= 0; i--)
        {
            var t = Texts[i];
            t.Life -= dt;
            t.Y -= 46f * dt;
            if (t.Life <= 0f) Texts.RemoveAt(i);
        }
    }

    // ---------- Upgrades ----------

    private void BuildChoices()
    {
        var pool = new List<UpgradeChoice>();

        if (GetWeapon(WeaponKind.HolyAura) == null)
            pool.Add(new UpgradeChoice
            {
                Title = "Holy Aura",
                Desc = "New weapon: a burning ring damages all nearby enemies.",
                Apply = e => e.Weapons.Add(new Weapon { Kind = WeaponKind.HolyAura, Damage = 7f, Radius = 115f })
            });

        if (GetWeapon(WeaponKind.OrbitBlades) == null)
            pool.Add(new UpgradeChoice
            {
                Title = "Orbit Blades",
                Desc = "New weapon: 2 blades circle you, shredding what they touch.",
                Apply = e => e.Weapons.Add(new Weapon { Kind = WeaponKind.OrbitBlades, Damage = 11f, Radius = 78f, Count = 2 })
            });

        var bolt = GetWeapon(WeaponKind.MagicBolt);
        if (bolt != null)
        {
            pool.Add(new UpgradeChoice
            {
                Title = "Magic Bolt +Damage",
                Desc = "Magic Bolt damage +6.",
                Apply = e => { var w = e.GetWeapon(WeaponKind.MagicBolt); if (w != null) { w.Damage += 6f; w.Level++; } }
            });
            pool.Add(new UpgradeChoice
            {
                Title = "Magic Bolt +Projectile",
                Desc = "Magic Bolt fires +1 projectile.",
                Apply = e => { var w = e.GetWeapon(WeaponKind.MagicBolt); if (w != null) { w.Count++; w.Level++; } }
            });
            pool.Add(new UpgradeChoice
            {
                Title = "Magic Bolt +Speed",
                Desc = "Magic Bolt cooldown -15%.",
                Apply = e => { var w = e.GetWeapon(WeaponKind.MagicBolt); if (w != null) { w.Cooldown *= 0.85f; w.Level++; } }
            });
        }

        var aura = GetWeapon(WeaponKind.HolyAura);
        if (aura != null)
        {
            pool.Add(new UpgradeChoice
            {
                Title = "Holy Aura +Power",
                Desc = "Aura damage +4 and radius +18.",
                Apply = e => { var w = e.GetWeapon(WeaponKind.HolyAura); if (w != null) { w.Damage += 4f; w.Radius += 18f; w.Level++; } }
            });
        }

        var blades = GetWeapon(WeaponKind.OrbitBlades);
        if (blades != null)
        {
            pool.Add(new UpgradeChoice
            {
                Title = "Orbit Blades +Blade",
                Desc = "+1 orbiting blade, damage +3.",
                Apply = e => { var w = e.GetWeapon(WeaponKind.OrbitBlades); if (w != null) { w.Count++; w.Damage += 3f; w.Level++; } }
            });
        }

        pool.Add(new UpgradeChoice
        {
            Title = "Swift Boots",
            Desc = "Move speed +12%.",
            Apply = e => e.PlayerSpeed *= 1.12f
        });
        pool.Add(new UpgradeChoice
        {
            Title = "Vitality",
            Desc = "Max HP +25 and heal 25.",
            Apply = e => { e.PlayerMaxHp += 25f; e.PlayerHp = MathF.Min(e.PlayerMaxHp, e.PlayerHp + 25f); }
        });
        pool.Add(new UpgradeChoice
        {
            Title = "Magnet Charm",
            Desc = "XP magnet radius +40%.",
            Apply = e => e.MagnetRadius *= 1.4f
        });
        pool.Add(new UpgradeChoice
        {
            Title = "Power Sigil",
            Desc = "All damage +15%.",
            Apply = e => e.GlobalDamageMul *= 1.15f
        });
        pool.Add(new UpgradeChoice
        {
            Title = "Haste Rune",
            Desc = "All cooldowns -8%.",
            Apply = e => e.GlobalCooldownMul *= 0.92f
        });
        pool.Add(new UpgradeChoice
        {
            Title = "Regeneration",
            Desc = "Regenerate +0.6 HP per second.",
            Apply = e => e.RegenPerSec += 0.6f
        });
        pool.Add(new UpgradeChoice
        {
            Title = "Deadly Eye",
            Desc = "Crit chance +6%.",
            Apply = e => e.CritChance += 0.06f
        });

        CurrentChoices.Clear();
        while (CurrentChoices.Count < 3 && pool.Count > 0)
        {
            int idx = _rng.Next(pool.Count);
            CurrentChoices.Add(pool[idx]);
            pool.RemoveAt(idx);
        }
    }

    public void ApplyChoice(int index)
    {
        if (Phase != GamePhase.LevelUp) return;
        if (index < 0 || index >= CurrentChoices.Count) return;
        CurrentChoices[index].Apply(this);
        CurrentChoices.Clear();
        Phase = GamePhase.Playing;
        // Chain another level-up if enough XP is banked
        if (Xp >= XpNeeded)
        {
            Xp -= XpNeeded;
            Level++;
            XpNeeded = 5 + (Level - 1) * 4;
            BuildChoices();
            Phase = GamePhase.LevelUp;
        }
    }

    public string TimerText
    {
        get
        {
            int s = (int)Elapsed;
            return $"{s / 60:00}:{s % 60:00}";
        }
    }
}
