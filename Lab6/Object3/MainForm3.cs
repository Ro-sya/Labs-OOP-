using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Object3
{
    public partial class MainForm3 : Form
    {
        private const int WM_USER = 0x0400;
        private const int MSG_DRAW = WM_USER + 2;
        private const int MSG_DRAW_DONE = WM_USER + 3;

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        private List<Point> points = new List<Point>();

        public MainForm3()
        {
            Text = "Object3 — Ãðàô³ê y = f(x)";
            Size = new Size(500, 400);
            BackColor = Color.White;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        private void MainForm3_Load(object sender, EventArgs e)
        {
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == MSG_DRAW)
            {
                LoadPointsFromClipboard();
                Invalidate();
                PostMessage(m.WParam, MSG_DRAW_DONE, Handle, IntPtr.Zero);
                return;
            }

            base.WndProc(ref m);
        }

        private void LoadPointsFromClipboard()
        {
            points.Clear();
            if (!Clipboard.ContainsText()) return;

            string text = Clipboard.GetText();
            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                string[] parts = line.Split(new[] { '\t', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
                {
                    points.Add(new Point(x, y));
                }
            }

            points.Sort((a, b) => a.X.CompareTo(b.X));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            int pad = 45;
            int w = ClientSize.Width - pad * 2;
            int h = ClientSize.Height - pad * 2;
            if (w <= 20 || h <= 20 || points.Count == 0) return;

            int minX = points[0].X;
            int maxX = points[0].X;
            int minY = points[0].Y;
            int maxY = points[0].Y;

            foreach (Point p in points)
            {
                if (p.X < minX) minX = p.X;
                if (p.X > maxX) maxX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.Y > maxY) maxY = p.Y;
            }

            if (minX == maxX) { minX -= 1; maxX += 1; }
            if (minY == maxY) { minY -= 1; maxY += 1; }

            float ToScreenX(int x) => pad + (float)(x - minX) / (maxX - minX) * w;
            float ToScreenY(int y) => pad + h - (float)(y - minY) / (maxY - minY) * h;

            float axisX = (minX <= 0 && maxX >= 0) ? ToScreenX(0) : pad;
            float axisY = (minY <= 0 && maxY >= 0) ? ToScreenY(0) : pad + h;

            g.DrawLine(Pens.Black, pad, axisY, pad + w, axisY);
            g.DrawLine(Pens.Black, axisX, pad, axisX, pad + h);

            g.DrawString("X", Font, Brushes.Black, pad + w + 5, axisY - 8);
            g.DrawString("Y", Font, Brushes.Black, axisX + 5, pad - 15);

            g.DrawString(minX.ToString(), Font, Brushes.Gray, ToScreenX(minX), axisY + 4);
            g.DrawString(maxX.ToString(), Font, Brushes.Gray, ToScreenX(maxX), axisY + 4);
            g.DrawString(minY.ToString(), Font, Brushes.Gray, axisX + 4, ToScreenY(minY) - 10);
            g.DrawString(maxY.ToString(), Font, Brushes.Gray, axisX + 4, ToScreenY(maxY) - 10);

            if (points.Count > 1)
            {
                PointF[] screenPts = new PointF[points.Count];
                for (int i = 0; i < points.Count; i++)
                    screenPts[i] = new PointF(ToScreenX(points[i].X), ToScreenY(points[i].Y));

                using (Pen pGraph = new Pen(Color.Blue, 2))
                {
                    g.DrawLines(pGraph, screenPts);
                }
            }

            foreach (Point p in points)
            {
                float sx = ToScreenX(p.X);
                float sy = ToScreenY(p.Y);
                g.FillEllipse(Brushes.Red, sx - 3, sy - 3, 6, 6);
                g.DrawString($"({p.X},{p.Y})", Font, Brushes.DarkBlue, sx + 4, sy - 12);
            }
        }
    }
}