using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace lab4_3D
{
    public partial class Form1 : Form
    {
        private PointF[] approxPoints = new PointF[5];
        private PointF[] interpolPoints = new PointF[5];

        private int grabbedPointIndex = -1;
        private int grabbedCurveId = -1;
        private const float GrabRadius = 10f;

        public Form1()
        {
            InitializeComponents();
            this.DoubleBuffered = true;
            InitPoints();

            this.MouseDown += OnMouseDown;
            this.MouseMove += OnMouseMove;
            this.MouseUp += OnMouseUp;
        }

        private void InitializeComponents()
        {
            this.ClientSize = new Size(900, 700);
            this.Text = "lab4";
            this.BackColor = Color.White;
            this.StartPosition = FormStartPosition.CenterScreen;
        }

        private void InitPoints()
        {
            approxPoints[0] = new PointF(120, 180);
            approxPoints[1] = new PointF(220, 60);
            approxPoints[2] = new PointF(350, 200);
            approxPoints[3] = new PointF(500, 50);
            approxPoints[4] = new PointF(780, 220);

            interpolPoints[0] = new PointF(120, 420);
            interpolPoints[1] = new PointF(280, 320);
            interpolPoints[2] = new PointF(450, 380);
            interpolPoints[3] = new PointF(620, 330);
            interpolPoints[4] = new PointF(780, 460);
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            for (int i = 0; i < approxPoints.Length; i++)
                if (Distance(e.Location, approxPoints[i]) < GrabRadius)
                { grabbedPointIndex = i; grabbedCurveId = 1; return; }

            for (int i = 0; i < interpolPoints.Length; i++)
                if (Distance(e.Location, interpolPoints[i]) < GrabRadius)
                { grabbedPointIndex = i; grabbedCurveId = 2; return; }
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (grabbedPointIndex == -1) return;
            if (grabbedCurveId == 1)
                approxPoints[grabbedPointIndex] = e.Location;
            else if (grabbedCurveId == 2)
                interpolPoints[grabbedPointIndex] = e.Location;
            Invalidate();
        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            grabbedPointIndex = -1;
            grabbedCurveId = -1;
        }

        private float Distance(PointF a, PointF b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawCurveSet(g, approxPoints, Pens.Blue, Pens.DodgerBlue, isApproximation: true);
            DrawCurveSet(g, interpolPoints, Pens.DarkGreen, Pens.LimeGreen, isApproximation: false);

            DrawControlPoints(g, approxPoints, Color.Red);
            DrawControlPoints(g, interpolPoints, Color.Magenta);
        }

        private void DrawCurveSet(Graphics g, PointF[] pts, Pen strictPen, Pen smoothPen, bool isApproximation)
        {
            if (pts.Length < 2) return;

            using (Pen p = new Pen(strictPen.Color, 2f))
                g.DrawLines(p, pts);

            using (Pen pSmooth = new Pen(smoothPen.Color, 2.5f))
            {
                if (isApproximation)
                    DrawClampedBSpline(g, pts, pSmooth);
                else
                    DrawInterpolationCurve(g, pts, pSmooth);
            }
        }

        private void DrawClampedBSpline(Graphics g, PointF[] P, Pen pen)
        {
            int n = P.Length;
            if (n < 4) return;

            float[] knots = new float[n + 4];
            for (int i = 0; i <= 3; i++) knots[i] = 0f;
            for (int i = 4; i < n; i++) knots[i] = i - 3;
            for (int i = n; i < n + 4; i++) knots[i] = n - 3;

            float step = 0.01f;
            PointF prev = EvaluateBSpline(P, knots, 3, 0f);

            for (float u = step; u <= n - 3 + step; u += step)
            {
                float t = Math.Min(u, n - 3);
                PointF curr = EvaluateBSpline(P, knots, 3, t);
                g.DrawLine(pen, prev, curr);
                prev = curr;
            }
        }

        private PointF EvaluateBSpline(PointF[] P, float[] knots, int degree, float u)
        {
            int m = knots.Length - 1;

            int span = degree;
            while (span < m && !(u >= knots[span] && u < knots[span + 1]))
                span++;

            if (span > m - degree - 1)
                span = m - degree - 1;

            PointF[] d = new PointF[degree + 1];
            for (int j = 0; j <= degree; j++)
                d[j] = P[span - degree + j];

            for (int r = 1; r <= degree; r++)
            {
                for (int j = degree; j >= r; j--)
                {
                    int i = span - degree + j;
                    float alpha = (u - knots[i]) / (knots[i + degree - r + 1] - knots[i]);
                    d[j].X = (1 - alpha) * d[j - 1].X + alpha * d[j].X;
                    d[j].Y = (1 - alpha) * d[j - 1].Y + alpha * d[j].Y;
                }
            }
            return d[degree];
        }

        private void DrawInterpolationCurve(Graphics g, PointF[] pts, Pen pen)
        {
            if (pts.Length < 2) return;
            if (pts.Length == 2)
            {
                g.DrawLine(pen, pts[0], pts[1]);
                return;
            }

            PointF[] spline = ComputeCatmullRom(pts, 30);
            if (spline.Length > 1)
                g.DrawLines(pen, spline);
        }

        private PointF[] ComputeCatmullRom(PointF[] pts, int stepsPerSegment)
        {
            if (pts.Length < 2) return new PointF[0];
            if (pts.Length == 2) return new PointF[] { pts[0], pts[1] };

            List<PointF> result = new List<PointF>();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                PointF p0 = pts[Math.Max(i - 1, 0)];
                PointF p1 = pts[i];
                PointF p2 = pts[i + 1];
                PointF p3 = pts[Math.Min(i + 2, pts.Length - 1)];

                for (int step = 0; step <= stepsPerSegment; step++)
                {
                    float t = step / (float)stepsPerSegment;
                    PointF point = CatmullRomPoint(p0, p1, p2, p3, t);
                    if (!(step == 0 && i > 0))
                        result.Add(point);
                    else
                        result[result.Count - 1] = point;
                }
            }
            return result.ToArray();
        }

        private PointF CatmullRomPoint(PointF p0, PointF p1, PointF p2, PointF p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;

            float x = 0.5f * ((2 * p1.X) +
                (-p0.X + p2.X) * t +
                (2 * p0.X - 5 * p1.X + 4 * p2.X - p3.X) * t2 +
                (-p0.X + 3 * p1.X - 3 * p2.X + p3.X) * t3);

            float y = 0.5f * ((2 * p1.Y) +
                (-p0.Y + p2.Y) * t +
                (2 * p0.Y - 5 * p1.Y + 4 * p2.Y - p3.Y) * t2 +
                (-p0.Y + 3 * p1.Y - 3 * p2.Y + p3.Y) * t3);

            return new PointF(x, y);
        }

        private void DrawControlPoints(Graphics g, PointF[] pts, Color color)
        {
            const float r = 5f;
            using (SolidBrush brush = new SolidBrush(color))
            using (Pen pen = new Pen(Color.Black, 1))
            {
                foreach (PointF p in pts)
                {
                    g.FillEllipse(brush, p.X - r, p.Y - r, 2 * r, 2 * r);
                    g.DrawEllipse(pen, p.X - r, p.Y - r, 2 * r, 2 * r);
                }
            }
        }
    }
}