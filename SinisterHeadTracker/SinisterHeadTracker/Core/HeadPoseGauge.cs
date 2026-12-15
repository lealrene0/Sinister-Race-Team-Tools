using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Painel visual da NOSSA interface pro modo OpenTrack: mostra pra onde a
    /// cabeça está virada (visão de cima), com as cores da equipe, no lugar da
    /// janela do opentrack. Ângulos na convenção FreeTrack: yaw positivo =
    /// olhar pra esquerda, pitch positivo = pra cima.
    /// </summary>
    public sealed class HeadPoseGauge : Control
    {
        public enum GaugeState { Stopped, Waiting, Live }

        private static readonly Color Brand = Color.FromArgb(229, 9, 20);
        private static readonly Color Bg = Color.FromArgb(18, 18, 18);
        private static readonly Color Ring = Color.FromArgb(60, 60, 60);
        private static readonly Color Dim = Color.FromArgb(140, 140, 140);
        private static readonly Color LiveColor = Color.FromArgb(46, 204, 113);
        private static readonly Color WaitColor = Color.FromArgb(241, 196, 15);

        private float _yaw, _pitch, _roll;

        public GaugeState State { get; private set; } = GaugeState.Stopped;
        public string StatusText { get; private set; } = "PARADO";
        public bool PitchLocked { get; set; } = true;
        public bool RollLocked { get; set; } = true;

        /// <summary>Logo da equipe desenhado no centro do radar (no lugar do "capacete").</summary>
        public Image? CenterLogo { get; set; }

        public HeadPoseGauge()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Bg;
            ForeColor = Color.White;
        }

        public void SetPose(float yawDeg, float pitchDeg, float rollDeg)
        {
            _yaw = yawDeg;
            _pitch = pitchDeg;
            _roll = rollDeg;
            Invalidate();
        }

        public void SetStatus(GaugeState state, string text)
        {
            if (State == state && StatusText == text) return;
            State = state;
            StatusText = text;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            int w = ClientSize.Width, h = ClientSize.Height;
            if (w < 50 || h < 50) return;

            // ---- status ----
            Color statusColor = State == GaugeState.Live ? LiveColor : State == GaugeState.Waiting ? WaitColor : Dim;
            using (var f = new Font("Segoe UI", 11, FontStyle.Bold))
            using (var b = new SolidBrush(statusColor))
            {
                g.FillEllipse(b, 20, 22, 12, 12);
                g.DrawString(StatusText, f, b, 38, 17);
            }
            using (var f = new Font("Segoe UI", 9, FontStyle.Regular))
            using (var b = new SolidBrush(Dim))
            {
                const string engine = "MOTOR: OpenTrack NeuralNet";
                SizeF sz = g.MeasureString(engine, f);
                g.DrawString(engine, f, b, w - sz.Width - 20, 20);
            }

            // ---- radar (visão de cima) ----
            int textBlock = 110;
            int radius = Math.Max(40, Math.Min(w - 80, h - 60 - textBlock) / 2);
            float cx = w / 2f;
            float cy = 60 + radius;

            using (var ringPen = new Pen(Ring, 2))
            {
                g.DrawEllipse(ringPen, cx - radius, cy - radius, radius * 2, radius * 2);
                g.DrawEllipse(ringPen, cx - radius * 0.66f, cy - radius * 0.66f, radius * 1.32f, radius * 1.32f);
            }

            // marcas a cada 15° na metade da frente (-90..+90)
            using (var tick = new Pen(Ring, 2))
            using (var lbl = new Font("Segoe UI", 8))
            using (var lblBrush = new SolidBrush(Dim))
            {
                for (int a = -90; a <= 90; a += 15)
                {
                    double rad = a * Math.PI / 180.0;
                    float sx = (float)Math.Sin(rad), sy = (float)-Math.Cos(rad);
                    float inner = a % 45 == 0 ? radius - 14 : radius - 8;
                    g.DrawLine(tick, cx + sx * inner, cy + sy * inner, cx + sx * radius, cy + sy * radius);
                    if (a % 45 == 0)
                    {
                        string t = Math.Abs(a) + "°";
                        SizeF ts = g.MeasureString(t, lbl);
                        g.DrawString(t, lbl, lblBrush, cx + sx * (radius + 14) - ts.Width / 2, cy + sy * (radius + 14) - ts.Height / 2);
                    }
                }
            }

            // ponteiro: olhar pra esquerda (yaw FreeTrack positivo) gira pra esquerda
            double needle = -_yaw * Math.PI / 180.0;
            float nx = (float)Math.Sin(needle), ny = (float)-Math.Cos(needle);

            using (var cone = new SolidBrush(Color.FromArgb(50, Brand)))
            {
                float startAngle = (float)(-90 - _yaw - 20); // GDI: 0° = direita, horário
                g.FillPie(cone, cx - radius * 0.95f, cy - radius * 0.95f, radius * 1.9f, radius * 1.9f, startAngle, 40);
            }
            using (var needlePen = new Pen(Brand, 5) { EndCap = LineCap.Round, StartCap = LineCap.Round })
                g.DrawLine(needlePen, cx, cy, cx + nx * radius * 0.9f, cy + ny * radius * 0.9f);

            // centro: logo da equipe (ou um "capacete" se não tiver logo)
            float hr = Math.Max(16, radius * 0.22f);
            using (var helmet = new SolidBrush(Color.Black))
                g.FillEllipse(helmet, cx - hr, cy - hr, hr * 2, hr * 2);
            if (CenterLogo != null)
            {
                // logo mantendo a proporção, dentro do círculo
                float lh = hr * 1.8f;
                float lw = lh * CenterLogo.Width / CenterLogo.Height;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(CenterLogo, cx - lw / 2, cy - lh / 2, lw, lh);
            }
            using (var helmetPen = new Pen(Brand, 3))
                g.DrawEllipse(helmetPen, cx - hr, cy - hr, hr * 2, hr * 2);

            // ---- números ----
            float ty = cy + radius + 28;
            string dir = Math.Abs(_yaw) < 0.5f ? "CENTRO" : (_yaw > 0 ? "◀ ESQUERDA" : "DIREITA ▶");
            string yawText = $"{Math.Abs(_yaw):0.0}°  {dir}";
            using (var big = new Font("Consolas", 20, FontStyle.Bold))
            using (var brandBrush = new SolidBrush(Brand))
            {
                SizeF s = g.MeasureString(yawText, big);
                g.DrawString(yawText, big, brandBrush, cx - s.Width / 2, ty);
                ty += s.Height + 4;
            }

            string pitchText = PitchLocked ? "PITCH: TRAVADO" : $"PITCH: {_pitch:+0.0;-0.0;0.0}°";
            string rollText = RollLocked ? "ROLL: TRAVADO" : $"ROLL: {_roll:+0.0;-0.0;0.0}°";
            string small = $"{pitchText}   |   {rollText}   |   POSIÇÃO: TRAVADA";
            using (var f = new Font("Consolas", 10, FontStyle.Bold))
            using (var b = new SolidBrush(Dim))
            {
                SizeF s = g.MeasureString(small, f);
                g.DrawString(small, f, b, cx - s.Width / 2, ty);
            }
        }
    }
}
