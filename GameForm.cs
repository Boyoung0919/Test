using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FortressGame
{
    // ─────────────────────────── Data types ───────────────────────────

    enum GameState { Ready, Playing, Paused, AllCleared }

    class Coin
    {
        public float X, Y;
        public int   Shares;
        public bool  Hit;
        public float BounceVX, BounceVY;
        public bool  Bouncing;
        public float Alpha = 1f;

        static readonly Color CoinOuter = Color.FromArgb(218, 165, 32);
        static readonly Color CoinInner = Color.FromArgb(255, 215, 0);
        static readonly Color CoinEdge  = Color.FromArgb(180, 140, 20);

        public int Radius =>
            Shares >= 10000 ? 38 :
            Shares >=   500 ? 30 :
            Shares >=   200 ? 26 :
            Shares >=   100 ? 22 :
            Shares >=    50 ? 18 : 14;

        public void Draw(Graphics g)
        {
            int   r = Radius;
            int   a = (int)(Alpha * 255);
            if (a <= 0) return;

            // Drop shadow
            using (var sb = new SolidBrush(Color.FromArgb(a / 4, 0, 0, 0)))
                g.FillEllipse(sb, X - r + 4, Y - r + 4, r * 2, r * 2);

            // Outer gradient
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(X - r, Y - r, r * 2, r * 2);
                using (var pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor    = Color.FromArgb(a, CoinInner);
                    pgb.SurroundColors = new[] { Color.FromArgb(a, CoinEdge) };
                    g.FillPath(pgb, path);
                }
            }
            // Inner ring
            int ir = (int)(r * 0.75f);
            using (var sb = new SolidBrush(Color.FromArgb(a, CoinOuter)))
                g.FillEllipse(sb, X - ir, Y - ir, ir * 2, ir * 2);

            // Center face
            int cr = (int)(r * 0.55f);
            using (var path2 = new GraphicsPath())
            {
                path2.AddEllipse(X - cr, Y - cr, cr * 2, cr * 2);
                using (var pgb2 = new PathGradientBrush(path2))
                {
                    pgb2.CenterColor    = Color.FromArgb(a, CoinInner);
                    pgb2.SurroundColors = new[] { Color.FromArgb(a, CoinOuter) };
                    g.FillPath(pgb2, path2);
                }
            }
            // Shine highlight
            using (var sb = new SolidBrush(Color.FromArgb((int)(a * 0.7f), 255, 255, 200)))
                g.FillEllipse(sb, X - r * 0.5f, Y - r * 0.75f, r * 0.6f, r * 0.35f);

            // Rim
            using (var pen = new Pen(Color.FromArgb(a, CoinEdge), 1.5f))
                g.DrawEllipse(pen, X - r, Y - r, r * 2, r * 2);

            // Label text
            string label    = Shares >= 10000 ? "1만주" : $"{Shares}주";
            float  fontSize = r >= 30 ? 8.5f : r >= 22 ? 7f : r >= 18 ? 6f : 5f;
            using (var font = new Font("맑은 고딕", fontSize, FontStyle.Bold))
            using (var sf   = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var tb   = new SolidBrush(Color.FromArgb(a, 100, 60, 0)))
                g.DrawString(label, font, tb, new RectangleF(X - r, Y - r, r * 2, r * 2), sf);
        }
    }

    class Projectile
    {
        public float X, Y, VX, VY;
        public bool  Active;
        public List<PointF> Trail = new List<PointF>();

        public void Update(float gravity, float dt)
        {
            VY += gravity * dt;
            X  += VX * dt;
            Y  += VY * dt;
            Trail.Add(new PointF(X, Y));
            if (Trail.Count > 30) Trail.RemoveAt(0);
        }

        public void Draw(Graphics g)
        {
            for (int i = 1; i < Trail.Count; i++)
            {
                int   alpha = (int)(255f * i / Trail.Count * 0.55f);
                float thick = 1f + 3f * i / Trail.Count;
                using (var pen = new Pen(Color.FromArgb(alpha, 255, 200, 80), thick))
                    g.DrawLine(pen, Trail[i - 1], Trail[i]);
            }
            using (var sb = new SolidBrush(Color.FromArgb(50, 50, 50)))
                g.FillEllipse(sb, X - 6, Y - 6, 12, 12);
            using (var sb = new SolidBrush(Color.Gray))
                g.FillEllipse(sb, X - 5, Y - 5, 10, 10);
            using (var sb = new SolidBrush(Color.White))
                g.FillEllipse(sb, X - 3, Y - 4, 3, 3);
        }
    }

    class Explosion
    {
        public float X, Y, Life, MaxLife, Radius;
        public bool  Done => Life <= 0;

        public Explosion(float x, float y, float maxLife = 0.55f, float radius = 40)
        { X = x; Y = y; Life = MaxLife = maxLife; Radius = radius; }

        public void Update(float dt) { Life -= dt; }

        public void Draw(Graphics g)
        {
            if (Done) return;
            float t = Life / MaxLife;
            float r = Radius * (1f - t * 0.3f);
            int   a = (int)(t * 230);

            using (var path = new GraphicsPath())
            {
                path.AddEllipse(X - r, Y - r, r * 2, r * 2);
                using (var pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor    = Color.FromArgb(a, 255, 240, 100);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, 255, 100, 0) };
                    g.FillPath(pgb, path);
                }
            }
            float r2 = r * 0.5f;
            using (var path2 = new GraphicsPath())
            {
                path2.AddEllipse(X - r2, Y - r2, r2 * 2, r2 * 2);
                using (var pgb2 = new PathGradientBrush(path2))
                {
                    pgb2.CenterColor    = Color.FromArgb(a, 255, 255, 255);
                    pgb2.SurroundColors = new[] { Color.FromArgb(0, 255, 200, 0) };
                    g.FillPath(pgb2, path2);
                }
            }
        }
    }

    class Particle
    {
        public float X, Y, VX, VY, Life, MaxLife, Size;
        public Color Col;
        public bool  Done => Life <= 0;

        public void Update(float gravity, float dt)
        {
            VY   += gravity * dt * 0.5f;
            X    += VX * dt;
            Y    += VY * dt;
            Life -= dt;
        }

        public void Draw(Graphics g)
        {
            if (Done) return;
            int a = (int)(Life / MaxLife * 255);
            using (var b = new SolidBrush(Color.FromArgb(a, Col)))
                g.FillEllipse(b, X - Size / 2, Y - Size / 2, Size, Size);
        }
    }

    // ─────────────────────────── Main Form ───────────────────────────

    public class GameForm : Form
    {
        // Layout
        const int PANEL_H     = 55;
        const int STATUS_H    = 36;
        const int GROUND_FRAC = 72;   // ground at ~72% of game height

        // Physics
        const float GRAVITY   = 380f;
        const float DT        = 1f / 60f;
        const float MOVE_SPD  = 140f;
        const float ANGLE_SPD = 72f;
        const float MAX_POWER = 900f;

        // Game area dimensions (updated on resize)
        int GameW, GameH, GroundY;

        // Player
        float  tankX, tankY;
        float  cannonAngle = -45f;   // negative = upward
        float  power       = 550f;
        bool   facingRight = true;

        // Game objects
        List<Coin>      coins      = new List<Coin>();
        List<Explosion> explosions = new List<Explosion>();
        List<Particle>  particles  = new List<Particle>();
        Projectile      bullet     = new Projectile();

        // Input state
        bool keyLeft, keyRight, keyUp, keyDown;
        bool keyA,    keyD,     keyW,  keyS;
        bool spaceHeld;
        float chargeTime;

        // Game state
        GameState state     = GameState.Ready;
        int  score          = 0;
        int  totalCoins     = 0;
        int  hitCoins       = 0;
        int  shotsFired     = 0;
        string lastHitLabel = "";
        float  lastHitTimer = 0f;

        // Terrain
        int[] terrain;

        // UI
        Panel    panelCtrl;
        Button   btnStart;
        Label    lblPower;
        TrackBar tbPower;
        Timer    gameTimer;
        Timer    drawTimer;

        // Off-screen surface
        Bitmap   surface;
        Graphics surfaceG;

        Random rng = new Random();

        // Coin definitions (shares, label)
        static readonly int[] CoinShares = { 10, 50, 100, 200, 500, 10000 };

        // ─────────────────────────── Constructor ───────────────────────────

        public GameForm()
        {
            Text           = "RSU 포트리스 — 황금 동전을 맞춰라!";
            ClientSize     = new Size(960, 640);
            MinimumSize    = new Size(800, 520);
            BackColor      = Color.FromArgb(30, 50, 80);
            DoubleBuffered = true;
            KeyPreview     = true;

            BuildUI();

            this.Resize += (s, e) => OnResized();
            this.Paint  += OnPaint;

            gameTimer = new Timer { Interval = (int)(DT * 1000) };
            gameTimer.Tick += GameTick;

            drawTimer = new Timer { Interval = 16 };
            drawTimer.Tick += (s, e) => Invalidate();
            drawTimer.Start();

            OnResized();
        }

        // ─────────────────────────── UI Builder ───────────────────────────

        void BuildUI()
        {
            panelCtrl = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = PANEL_H,
                BackColor = Color.FromArgb(20, 30, 50),
            };

            btnStart = new Button
            {
                Text      = "Game Start / Reset",
                Width     = 160,
                Height    = 35,
                Left      = 10,
                Top       = 10,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(50, 110, 190),
                ForeColor = Color.White,
                Font      = new Font("맑은 고딕", 10f, FontStyle.Bold),
            };
            btnStart.FlatAppearance.BorderColor = Color.FromArgb(100, 160, 255);
            btnStart.Click += (s, e) => StartGame();

            lblPower = new Label
            {
                Text      = "파워: 550",
                ForeColor = Color.White,
                Font      = new Font("맑은 고딕", 9f, FontStyle.Bold),
                AutoSize  = true,
                Left      = 185,
                Top       = 19,
            };

            tbPower = new TrackBar
            {
                Minimum       = 200,
                Maximum       = (int)MAX_POWER,
                Value         = (int)power,
                Width         = 200,
                Left          = 285,
                Top           = 13,
                TickFrequency = 100,
            };
            tbPower.ValueChanged += (s, e) =>
            {
                power = tbPower.Value;
                lblPower.Text = $"파워: {(int)power}";
            };

            var lblHelp = new Label
            {
                Text      = "← →/A D: 이동    ↑↓/W S: 조준    Space(꾹): 충전 발사    P: 일시정지",
                ForeColor = Color.FromArgb(160, 200, 255),
                Font      = new Font("맑은 고딕", 8.5f),
                AutoSize  = true,
                Left      = 510,
                Top       = 19,
            };

            panelCtrl.Controls.AddRange(new Control[] { btnStart, lblPower, tbPower, lblHelp });
            Controls.Add(panelCtrl);
        }

        // ─────────────────────────── Resize ───────────────────────────

        void OnResized()
        {
            GameW   = ClientSize.Width;
            GameH   = ClientSize.Height - PANEL_H - STATUS_H;
            GroundY = (int)(GameH * GROUND_FRAC / 100f);

            surface?.Dispose();
            surfaceG?.Dispose();
            int sw = Math.Max(1, GameW);
            int sh = Math.Max(1, GameH + STATUS_H);
            surface  = new Bitmap(sw, sh);
            surfaceG = Graphics.FromImage(surface);
            surfaceG.SmoothingMode = SmoothingMode.AntiAlias;

            GenerateTerrain();
            if (state != GameState.Ready) ClampTank();
        }

        // ─────────────────────────── Terrain ───────────────────────────

        void GenerateTerrain()
        {
            int w = Math.Max(1, GameW);
            terrain = new int[w];
            for (int x = 0; x < w; x++)
            {
                double h = GroundY
                    + Math.Sin(x * 0.018) * 22
                    + Math.Sin(x * 0.007) * 35
                    + Math.Sin(x * 0.031) * 12;
                terrain[x] = (int)Math.Round(h);
            }
        }

        int TerrainAt(float x)
        {
            int ix = (int)Math.Round(x);
            if (ix < 0) ix = 0;
            if (ix >= terrain.Length) ix = terrain.Length - 1;
            return terrain[ix];
        }

        // ─────────────────────────── Game Init ───────────────────────────

        void StartGame()
        {
            state        = GameState.Playing;
            score        = 0;
            hitCoins     = 0;
            shotsFired   = 0;
            lastHitLabel = "";
            lastHitTimer = 0f;
            chargeTime   = 0f;
            spaceHeld    = false;
            bullet       = new Projectile();
            explosions.Clear();
            particles.Clear();

            GenerateTerrain();

            tankX       = GameW * 0.12f;
            tankY       = TerrainAt(tankX);
            cannonAngle = -45f;
            facingRight = true;

            SpawnCoins();
            totalCoins = coins.Count;

            gameTimer.Stop();
            gameTimer.Start();
        }

        void SpawnCoins()
        {
            coins.Clear();
            int   gw    = Math.Max(GameW, 400);
            float start = gw * 0.28f;
            float span  = gw * 0.67f;

            // Shuffle positions
            var positions = new float[CoinShares.Length];
            for (int i = 0; i < CoinShares.Length; i++)
                positions[i] = start + span * i / (CoinShares.Length - 1);
            for (int i = positions.Length - 1; i > 0; i--)
            {
                int   j  = rng.Next(i + 1);
                float tmp = positions[i];
                positions[i] = positions[j];
                positions[j] = tmp;
            }

            for (int i = 0; i < CoinShares.Length; i++)
            {
                float cx = Math.Max(80, Math.Min(GameW - 80, positions[i]));
                float gy = TerrainAt(cx);
                int   sh = CoinShares[i];
                int   r  = sh >= 10000 ? 38 : sh >= 500 ? 30 : sh >= 200 ? 26 : sh >= 100 ? 22 : sh >= 50 ? 18 : 14;
                float cy = gy - r - rng.Next(0, 70);
                coins.Add(new Coin { X = cx, Y = cy, Shares = sh });
            }
        }

        void ClampTank()
        {
            tankX = Math.Max(30, Math.Min(GameW - 30, tankX));
            tankY = TerrainAt(tankX);
        }

        // ─────────────────────────── Game Tick ───────────────────────────

        void GameTick(object sender, EventArgs e)
        {
            if (state != GameState.Playing) return;

            bool movLeft  = keyLeft  || keyA;
            bool movRight = keyRight || keyD;
            bool angUp    = keyUp    || keyW;
            bool angDown  = keyDown  || keyS;

            // Tank movement
            if (movLeft)  { tankX -= MOVE_SPD * DT; facingRight = false; }
            if (movRight) { tankX += MOVE_SPD * DT; facingRight = true;  }
            ClampTank();

            // Cannon angle
            if (angUp)   cannonAngle -= ANGLE_SPD * DT;
            if (angDown) cannonAngle += ANGLE_SPD * DT;
            cannonAngle = Math.Max(-85f, Math.Min(10f, cannonAngle));

            // Charge accumulation
            if (spaceHeld && !bullet.Active)
                chargeTime += DT;

            // Bullet physics
            if (bullet.Active)
            {
                bullet.Update(GRAVITY, DT);

                bool outOfBounds = bullet.X < -60 || bullet.X > GameW + 60 || bullet.Y > GameH + 100;
                bool hitTerrain  = bullet.Y >= TerrainAt(bullet.X);

                if (outOfBounds || hitTerrain)
                {
                    if (hitTerrain) SpawnExplosion(bullet.X, bullet.Y, 40);
                    bullet.Active = false;
                }

                // Coin collision check
                if (bullet.Active)
                {
                    foreach (var coin in coins)
                    {
                        if (coin.Hit) continue;
                        float dx   = bullet.X - coin.X;
                        float dy   = bullet.Y - coin.Y;
                        float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (dist <= coin.Radius + 8)
                        {
                            coin.Hit      = true;
                            coin.BounceVY = -300f;
                            coin.BounceVX = (float)(rng.NextDouble() * 200 - 100);
                            coin.Bouncing = true;
                            score        += coin.Shares;
                            hitCoins++;
                            lastHitLabel  = $"+{coin.Shares:N0}주 RSU 획득!";
                            lastHitTimer  = 2.5f;
                            SpawnExplosion(bullet.X, bullet.Y, 55);
                            SpawnCoinParticles(coin.X, coin.Y);
                            bullet.Active = false;
                            break;
                        }
                    }
                }
            }

            // Coin bounce animation + fade
            foreach (var coin in coins)
            {
                if (!coin.Bouncing) continue;
                coin.BounceVY += GRAVITY * DT * 0.6f;
                coin.X        += coin.BounceVX * DT;
                coin.Y        += coin.BounceVY * DT;
                float gy       = TerrainAt(coin.X);
                if (coin.Y >= gy - coin.Radius)
                {
                    coin.Y         = gy - coin.Radius;
                    coin.BounceVY *= -0.4f;
                    coin.BounceVX *= 0.7f;
                    if (Math.Abs(coin.BounceVY) < 20f) coin.Bouncing = false;
                }
                if (coin.Hit) coin.Alpha = Math.Max(0f, coin.Alpha - DT * 0.8f);
            }

            // Effects
            explosions.ForEach(ex => ex.Update(DT));
            explosions.RemoveAll(ex => ex.Done);
            particles.ForEach(p => p.Update(GRAVITY, DT));
            particles.RemoveAll(p => p.Done);

            if (lastHitTimer > 0) lastHitTimer -= DT;

            // Win condition
            if (hitCoins >= totalCoins && totalCoins > 0)
            {
                state = GameState.AllCleared;
                gameTimer.Stop();
            }
        }

        // ─────────────────────────── Fire ───────────────────────────

        void FireCannon()
        {
            if (bullet.Active) return;
            shotsFired++;

            float aimDeg = facingRight ? cannonAngle : 180f - cannonAngle;
            float rad    = aimDeg * (float)Math.PI / 180f;
            float spd    = Math.Min(power + chargeTime * 120f, MAX_POWER * 1.3f);

            const float barrelLen = 32f;
            float bx = tankX + (float)Math.Cos(rad) * barrelLen;
            float by = tankY - 17 + (float)Math.Sin(rad) * barrelLen;

            bullet = new Projectile
            {
                X  = bx, Y  = by,
                VX = (float)Math.Cos(rad) * spd,
                VY = (float)Math.Sin(rad) * spd,
                Active = true,
            };
            chargeTime = 0f;
        }

        // ─────────────────────────── Effects ───────────────────────────

        void SpawnExplosion(float x, float y, float r)
        {
            explosions.Add(new Explosion(x, y, 0.55f, r));
            for (int i = 0; i < 14; i++)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2);
                float spd = 80f + (float)(rng.NextDouble() * 160f);
                float life = 0.4f + (float)(rng.NextDouble() * 0.5f);
                particles.Add(new Particle
                {
                    X = x, Y = y,
                    VX = (float)Math.Cos(ang) * spd,
                    VY = (float)Math.Sin(ang) * spd - 60f,
                    Life    = life,
                    MaxLife = life,
                    Col  = Color.FromArgb(rng.Next(180, 255), rng.Next(80, 200), 20),
                    Size = 3f + (float)(rng.NextDouble() * 5f),
                });
            }
        }

        void SpawnCoinParticles(float cx, float cy)
        {
            for (int i = 0; i < 22; i++)
            {
                float ang  = (float)(rng.NextDouble() * Math.PI * 2);
                float spd  = 50f + (float)(rng.NextDouble() * 200f);
                float life = 0.6f + (float)(rng.NextDouble() * 0.8f);
                particles.Add(new Particle
                {
                    X = cx, Y = cy,
                    VX = (float)Math.Cos(ang) * spd,
                    VY = (float)Math.Sin(ang) * spd - 100f,
                    Life    = life,
                    MaxLife = life,
                    Col  = rng.Next(2) == 0 ? Color.Gold : Color.FromArgb(255, 215, 0),
                    Size = 4f + (float)(rng.NextDouble() * 6f),
                });
            }
        }

        // ─────────────────────────── Input ───────────────────────────

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left:  keyLeft  = true; break;
                case Keys.Right: keyRight = true; break;
                case Keys.Up:    keyUp    = true; break;
                case Keys.Down:  keyDown  = true; break;
                case Keys.A:     keyA     = true; break;
                case Keys.D:     keyD     = true; break;
                case Keys.W:     keyW     = true; break;
                case Keys.S:     keyS     = true; break;
                case Keys.Space:
                    if (!spaceHeld && state == GameState.Playing && !bullet.Active)
                        spaceHeld = true;
                    break;
                case Keys.P:
                    if (state == GameState.Playing)
                    {
                        state = GameState.Paused;
                        gameTimer.Stop();
                    }
                    else if (state == GameState.Paused)
                    {
                        state = GameState.Playing;
                        gameTimer.Start();
                    }
                    break;
            }
            e.Handled = true;
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left:  keyLeft  = false; break;
                case Keys.Right: keyRight = false; break;
                case Keys.Up:    keyUp    = false; break;
                case Keys.Down:  keyDown  = false; break;
                case Keys.A:     keyA     = false; break;
                case Keys.D:     keyD     = false; break;
                case Keys.W:     keyW     = false; break;
                case Keys.S:     keyS     = false; break;
                case Keys.Space:
                    if (spaceHeld && state == GameState.Playing)
                    {
                        FireCannon();
                        spaceHeld = false;
                    }
                    break;
            }
            e.Handled = true;
            base.OnKeyUp(e);
        }

        // ─────────────────────────── Rendering ───────────────────────────

        void OnPaint(object sender, PaintEventArgs e)
        {
            if (surface == null) return;
            DrawFrame(surfaceG);
            e.Graphics.DrawImage(surface, 0, 0);
        }

        void DrawFrame(Graphics g)
        {
            g.Clear(Color.FromArgb(30, 50, 80));
            DrawStatusBar(g);

            // Translate down past status bar for the game area
            g.TranslateTransform(0, STATUS_H);
            DrawSky(g);
            DrawTerrain(g);
            DrawCoins(g);
            DrawTank(g);
            if (bullet.Active) bullet.Draw(g);
            explosions.ForEach(ex => ex.Draw(g));
            particles.ForEach(p  => p.Draw(g));
            DrawChargeMeter(g);
            DrawHitLabel(g);
            DrawOverlays(g);
            g.ResetTransform();
        }

        // ─── Status bar (above game area) ───

        void DrawStatusBar(Graphics g)
        {
            using (var sb = new SolidBrush(Color.FromArgb(15, 25, 45)))
                g.FillRectangle(sb, 0, 0, GameW, STATUS_H);

            using (var font = new Font("맑은 고딕", 11f, FontStyle.Bold))
            using (var sf   = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                var rect = new RectangleF(0, 0, 0, STATUS_H);

                rect.X = 10; rect.Width = 270;
                using (var b = new SolidBrush(Color.Gold))
                    g.DrawString($"RSU 획득: {score:N0}주", font, b, rect, sf);

                rect.X = 290; rect.Width = 200;
                using (var b = new SolidBrush(Color.FromArgb(100, 220, 255)))
                    g.DrawString($"코인: {hitCoins} / {totalCoins}", font, b, rect, sf);

                rect.X = 490; rect.Width = 160;
                using (var b = new SolidBrush(Color.FromArgb(200, 200, 200)))
                    g.DrawString($"발사: {shotsFired}회", font, b, rect, sf);

                rect.X = 660; rect.Width = 300;
                using (var b = new SolidBrush(Color.FromArgb(180, 255, 180)))
                    g.DrawString($"각도: {(int)cannonAngle}°   파워: {(int)power}", font, b, rect, sf);
            }
            using (var pen = new Pen(Color.FromArgb(60, 100, 160), 1))
                g.DrawLine(pen, 0, STATUS_H - 1, GameW, STATUS_H - 1);
        }

        // ─── Sky ───

        void DrawSky(Graphics g)
        {
            using (var brush = new LinearGradientBrush(
                new Point(0, 0), new Point(0, GameH),
                Color.FromArgb(15, 40, 90), Color.FromArgb(50, 100, 160)))
                g.FillRectangle(brush, 0, 0, GameW, GameH);

            var starRng = new Random(42);
            for (int i = 0; i < 60; i++)
            {
                float sx = starRng.Next(0, GameW);
                float sy = starRng.Next(0, GroundY - 40);
                int   a  = starRng.Next(80, 200);
                float sz = (float)(starRng.NextDouble() * 2 + 0.5f);
                using (var b = new SolidBrush(Color.FromArgb(a, 220, 230, 255)))
                    g.FillEllipse(b, sx, sy, sz, sz);
            }
        }

        // ─── Terrain ───

        void DrawTerrain(Graphics g)
        {
            if (terrain == null || terrain.Length < 2) return;

            var pts = new PointF[terrain.Length + 2];
            pts[0] = new PointF(0, GameH);
            for (int x = 0; x < terrain.Length; x++)
                pts[x + 1] = new PointF(x, terrain[x]);
            pts[pts.Length - 1] = new PointF(terrain.Length - 1, GameH);

            using (var path = new GraphicsPath())
            {
                path.AddPolygon(pts);
                using (var brush = new LinearGradientBrush(
                    new Point(0, GroundY - 20), new Point(0, GameH),
                    Color.FromArgb(60, 100, 50), Color.FromArgb(25, 55, 18)))
                    g.FillPath(brush, path);
            }
            // Grass line
            for (int x = 1; x < terrain.Length; x++)
            {
                using (var pen = new Pen(Color.FromArgb(85, 168, 65), 2))
                    g.DrawLine(pen, x - 1, terrain[x - 1], x, terrain[x]);
            }
        }

        // ─── Coins ───

        void DrawCoins(Graphics g)
        {
            foreach (var coin in coins)
            {
                if (coin.Alpha <= 0) continue;
                coin.Draw(g);
                // Glow ring for large coins
                if (!coin.Hit && coin.Radius >= 26)
                {
                    int gr = coin.Radius + 8;
                    using (var pen = new Pen(Color.FromArgb(55, 255, 215, 0), 2))
                        g.DrawEllipse(pen, coin.X - gr, coin.Y - gr, gr * 2, gr * 2);
                }
            }
        }

        // ─── Tank ───

        void DrawTank(Graphics g)
        {
            float tx = tankX;
            float ty = tankY;

            // Track shadow
            using (var sb = new SolidBrush(Color.FromArgb(55, 0, 0, 0)))
                g.FillEllipse(sb, tx - 26, ty - 5, 52, 10);

            // Track body
            using (var sb = new SolidBrush(Color.FromArgb(65, 52, 32)))
                g.FillRoundRect(sb, tx - 24, ty - 5, 48, 10, 4);
            using (var pen = new Pen(Color.FromArgb(90, 70, 40), 1f))
                g.DrawRoundRect(pen, tx - 24, ty - 5, 48, 10, 4);

            // Wheels
            for (int wx = -18; wx <= 18; wx += 9)
            {
                using (var sb = new SolidBrush(Color.FromArgb(50, 40, 25)))
                    g.FillEllipse(sb, tx + wx - 5, ty - 5, 10, 10);
                using (var p2 = new Pen(Color.FromArgb(85, 65, 35), 1))
                    g.DrawEllipse(p2, tx + wx - 5, ty - 5, 10, 10);
            }

            // Hull
            using (var sb = new SolidBrush(Color.FromArgb(72, 112, 58)))
                g.FillRoundRect(sb, tx - 20, ty - 18, 40, 14, 5);
            using (var pen = new Pen(Color.FromArgb(50, 80, 35), 1.5f))
                g.DrawRoundRect(pen, tx - 20, ty - 18, 40, 14, 5);

            // Turret
            using (var sb = new SolidBrush(Color.FromArgb(88, 135, 68)))
                g.FillEllipse(sb, tx - 14, ty - 26, 28, 18);
            using (var pen = new Pen(Color.FromArgb(50, 90, 40), 1.5f))
                g.DrawEllipse(pen, tx - 14, ty - 26, 28, 18);

            // Barrel
            float aimDeg = facingRight ? cannonAngle : 180f - cannonAngle;
            float rad    = aimDeg * (float)Math.PI / 180f;
            float blen   = 32f;
            float bx     = tx + (float)Math.Cos(rad) * blen;
            float by     = ty - 17 + (float)Math.Sin(rad) * blen;

            using (var pen = new Pen(Color.FromArgb(55, 85, 40), 7))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                g.DrawLine(pen, tx, ty - 17, bx, by);
            }
            using (var pen = new Pen(Color.FromArgb(82, 122, 55), 5))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                g.DrawLine(pen, tx, ty - 17, bx, by);
            }

            // Charging glow at barrel tip
            if (spaceHeld && !bullet.Active)
            {
                float charge = Math.Min(chargeTime / 1.5f, 1f);
                int   ca     = (int)(charge * 200) + 55;
                Color cc     = charge < 0.5f
                    ? Color.FromArgb(ca, 80, 200, 80)
                    : Color.FromArgb(ca, 220, 80, 80);
                using (var sb = new SolidBrush(cc))
                    g.FillEllipse(sb, bx - 7, by - 7, 14, 14);
            }
        }

        // ─── Charge meter ───

        void DrawChargeMeter(Graphics g)
        {
            if (!spaceHeld || bullet.Active || state != GameState.Playing) return;
            float charge = Math.Min(chargeTime / 1.5f, 1f);
            float mW = 120, mH = 14;
            float mx = tankX - mW / 2f;
            float my = tankY - 52;

            using (var sb = new SolidBrush(Color.FromArgb(130, 0, 0, 0)))
                g.FillRoundRect(sb, mx - 2, my - 2, mW + 4, mH + 4, 4);

            Color barColor = charge < 0.5f
                ? Color.FromArgb(60, 220, 60)
                : charge < 0.8f
                    ? Color.FromArgb(230, 180, 40)
                    : Color.FromArgb(220, 60, 60);
            using (var sb = new SolidBrush(barColor))
                g.FillRoundRect(sb, mx, my, mW * charge, mH, 3);

            using (var pen = new Pen(Color.FromArgb(180, 255, 255, 255), 1))
                g.DrawRoundRect(pen, mx, my, mW, mH, 3);

            using (var font = new Font("맑은 고딕", 7.5f, FontStyle.Bold))
            using (var sf   = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var b    = new SolidBrush(Color.White))
                g.DrawString("CHARGE", font, b, new RectangleF(mx, my, mW, mH), sf);
        }

        // ─── Hit floating label ───

        void DrawHitLabel(Graphics g)
        {
            if (lastHitTimer <= 0 || string.IsNullOrEmpty(lastHitLabel)) return;
            float elapsed = 2.5f - lastHitTimer;
            float t  = lastHitTimer / 2.5f;
            int   a  = (int)(t * 230);
            float fy = tankY - 80 - elapsed * 30f;

            using (var font = new Font("맑은 고딕", 14f, FontStyle.Bold))
            using (var sf   = new StringFormat { Alignment = StringAlignment.Center })
            {
                using (var sb = new SolidBrush(Color.FromArgb(a / 2, 0, 0, 0)))
                    g.DrawString(lastHitLabel, font, sb, tankX + 2, fy + 2, sf);
                using (var sb = new SolidBrush(Color.FromArgb(a, Color.Gold)))
                    g.DrawString(lastHitLabel, font, sb, tankX, fy, sf);
            }
        }

        // ─── Overlays (Ready / Pause / AllClear) ───

        void DrawOverlays(Graphics g)
        {
            if (state == GameState.Ready)
            {
                DrawOverlayBox(g,
                    "RSU 포트리스",
                    "[ Game Start / Reset ] 버튼을 눌러 시작하세요.\n\n황금 동전(RSU 주식)을 대포로 모두 맞춰라!\n Space를 꾹 누르면 충전, 떼면 발사합니다.",
                    Color.Gold, Color.White);
                return;
            }
            if (state == GameState.Paused)
            {
                DrawOverlayBox(g,
                    "⏸  일시정지",
                    "P 키를 다시 누르면 계속합니다.",
                    Color.FromArgb(200, 100, 180, 255), Color.White);
                return;
            }
            if (state == GameState.AllCleared)
            {
                DrawOverlayBox(g,
                    "★ ALL CLEAR! ★",
                    $"총 획득 RSU:  {score:N0}주\n총 발사 횟수:  {shotsFired}회\n\n[ Game Start / Reset ] 으로 다시 플레이하세요.",
                    Color.Gold, Color.FromArgb(255, 220, 255, 180));
            }
        }

        void DrawOverlayBox(Graphics g, string title, string body, Color titleColor, Color bodyColor)
        {
            int bw = 480, bh = 240;
            int bx = (GameW - bw) / 2;
            int by = (GameH - bh) / 2;

            using (var sb = new SolidBrush(Color.FromArgb(210, 10, 20, 40)))
                g.FillRoundRect(sb, bx, by, bw, bh, 18);
            using (var pen = new Pen(Color.FromArgb(160, 100, 150, 255), 2))
                g.DrawRoundRect(pen, bx, by, bw, bh, 18);

            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                using (var font = new Font("맑은 고딕", 22f, FontStyle.Bold))
                using (var b    = new SolidBrush(titleColor))
                    g.DrawString(title, font, b, new RectangleF(bx, by + 18, bw, 60), sf);

                using (var font = new Font("맑은 고딕", 12f))
                using (var b    = new SolidBrush(bodyColor))
                    g.DrawString(body, font, b, new RectangleF(bx + 24, by + 88, bw - 48, bh - 110), sf);
            }
        }
    }

    // ─────────────────────────── Graphics Helpers ───────────────────────────

    static class GraphicsEx
    {
        public static void FillRoundRect(this Graphics g, Brush brush, float x, float y, float w, float h, float r)
        {
            using (var path = RoundRectPath(x, y, w, h, r))
                g.FillPath(brush, path);
        }

        public static void DrawRoundRect(this Graphics g, Pen pen, float x, float y, float w, float h, float r)
        {
            using (var path = RoundRectPath(x, y, w, h, r))
                g.DrawPath(pen, path);
        }

        static GraphicsPath RoundRectPath(float x, float y, float w, float h, float r)
        {
            r = Math.Min(r, Math.Min(w / 2f, h / 2f));
            if (r < 0) r = 0;
            var path = new GraphicsPath();
            if (r == 0)
            {
                path.AddRectangle(new RectangleF(x, y, w, h));
                return path;
            }
            float d = r * 2;
            path.AddArc(x,         y,         d, d, 180, 90);
            path.AddArc(x + w - d, y,         d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d,   0, 90);
            path.AddArc(x,         y + h - d, d, d,  90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
