using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez;
using Nez.BitmapFonts;

namespace VeinSimulator.Scenes
{
    #region Enums and Data Types

    public enum PortType { Inlet, Outlet }

    public sealed class PortSpec
    {
        public double CenterAngleRad { get; set; }
        public double WidthAngleRad { get; set; }
        public PortType Type { get; set; }
    }

    public sealed class MachineConfig
    {
        public double SemiMajorA { get; set; } = 160;
        public double SemiMinorB { get; set; } = 120;
        public double RotorRadius { get; set; } = 85;
        public int VaneCount { get; set; } = 4;
        public double SlotWidth { get; set; } = 12;
        public double SlotInnerMargin { get; set; } = 10;
        public double SlotOuterMargin { get; set; } = 4;
        public double VaneThickness { get; set; } = 10;
        public double TipRadius { get; set; } = 5;
        public double VaneRootInset { get; set; } = 18;
        public double CrankRadius { get; set; } = 24;
        public double RodLength { get; set; } = 78;
        public double RotorRpm { get; set; } = 30;
        public double CrankPhaseBase { get; set; } = 0;
        public List<PortSpec> Ports { get; set; } = new();
    }

    public sealed class VaneState
    {
        public int Index;
        public double SlotPhase;
        public double WorldAngle;
        public double EllipseRadius;
        public double Extension;
        public Vector2 TipPoint;
        public Vector2 RootGuidePoint;
        public Vector2 PinPoint;
        public Vector2 JournalPoint;
    }

    public sealed class ChamberState
    {
        public int Index;
        public List<Vector2> BoundaryPoints = new();
        public double Area;
        public double PreviousArea;
        public bool IsExpanding;
        public PortType? ActivePortType;
        public Vector2 LabelPoint;
    }

    public sealed class MachineState
    {
        public double Time;
        public double ThetaRotor;
        public double ThetaCrank;
        public VaneState[] Vanes;
        public ChamberState[] Chambers;
    }

    #endregion

    #region Math Helpers

    public static class VeinMath
    {
        public const double TwoPi = 2.0 * Math.PI;

        public static double NormalizeAngle(double angle)
        {
            angle %= TwoPi;
            if (angle < 0) angle += TwoPi;
            return angle;
        }

        public static double DegToRad(double deg) => deg * Math.PI / 180.0;
        public static double RadToDeg(double rad) => rad * 180.0 / Math.PI;

        public static Vector2 Polar(double r, double angle) =>
            new((float)(r * Math.Cos(angle)), (float)(r * Math.Sin(angle)));

        public static double EllipseRadius(double phi, double a, double b)
        {
            double cp = Math.Cos(phi);
            double sp = Math.Sin(phi);
            return 1.0 / Math.Sqrt((cp * cp) / (a * a) + (sp * sp) / (b * b));
        }

        public static List<Vector2> SampleEllipseArc(double a, double b, double ang0, double ang1, int samples)
        {
            var pts = new List<Vector2>(samples);
            double delta = ang1 - ang0;
            if (Math.Abs(delta) < 1e-12) delta = TwoPi;
            for (int i = 0; i < samples; i++)
            {
                double t = ang0 + delta * i / (samples - 1);
                double r = EllipseRadius(t, a, b);
                pts.Add(Polar(r, t));
            }
            return pts;
        }

        public static List<Vector2> SampleCircleArc(double r, double ang0, double ang1, int samples)
        {
            var pts = new List<Vector2>(samples);
            double delta = ang1 - ang0;
            if (Math.Abs(delta) < 1e-12) delta = TwoPi;
            for (int i = 0; i < samples; i++)
            {
                double t = ang0 + delta * i / (samples - 1);
                pts.Add(Polar(r, t));
            }
            return pts;
        }

        public static double PolygonArea(List<Vector2> pts)
        {
            double sum = 0;
            int n = pts.Count;
            for (int i = 0; i < n; i++)
            {
                var a2 = pts[i];
                var b2 = pts[(i + 1) % n];
                sum += a2.X * b2.Y - a2.Y * b2.X;
            }
            return 0.5 * Math.Abs(sum);
        }

        public static Vector2 PolygonCentroid(List<Vector2> pts)
        {
            float cx = 0, cy = 0;
            int n = pts.Count;
            if (n == 0) return Vector2.Zero;
            for (int i = 0; i < n; i++)
            {
                cx += pts[i].X;
                cy += pts[i].Y;
            }
            return new Vector2(cx / n, cy / n);
        }

        public static double MidAngle(double a0, double a1)
        {
            double diff = a1 - a0;
            if (diff < 0) diff += TwoPi;
            return NormalizeAngle(a0 + diff * 0.5);
        }

        public static bool AngleInArc(double angle, double arcCenter, double arcHalfWidth)
        {
            double diff = NormalizeAngle(angle - arcCenter + Math.PI) - Math.PI;
            return Math.Abs(diff) <= arcHalfWidth;
        }
    }

    #endregion

    #region Renderer Component

    public class VeinMachineRenderer : RenderableComponent
    {
        public override float Width => 2000;
        public override float Height => 2000;

        public MachineConfig Config;
        public MachineState State;
        public float Scale = 2.8f;
        public bool IsRunning = true;

        private static readonly Color StatorColor = new(60, 60, 80);
        private static readonly Color StatorOuterColor = new(40, 40, 60);
        private static readonly Color RotorColor = new(100, 120, 160);
        private static readonly Color VaneColor = new(180, 140, 60);
        private static readonly Color CrankColor = new(80, 80, 80);
        private static readonly Color JournalColor = new(200, 60, 60);
        private static readonly Color RodColor = new(120, 120, 120);
        private static readonly Color InletColor = new(60, 140, 220, 180);
        private static readonly Color OutletColor = new(220, 80, 60, 180);
        private static readonly Color TextColor = new(20, 20, 20);
        private static readonly Color LabelColor = new(60, 60, 100);

        private static readonly Color[] ChamberColors =
        {
            new(100, 200, 100, 60),
            new(100, 100, 220, 60),
            new(220, 200, 60, 60),
            new(200, 100, 200, 60),
        };

        private Vector2 ToScreen(Vector2 world)
        {
            return new Vector2(world.X * Scale, -world.Y * Scale);
        }

        public override void Render(Batcher batcher, Camera camera)
        {
            if (Config == null || State == null) return;

            var center = Entity.Transform.Position;

            DrawStatorOuterBody(batcher, center);
            DrawStatorEllipse(batcher, center);
            DrawPortArcs(batcher, center);
            DrawChamberFills(batcher, center);
            DrawRotor(batcher, center);
            DrawVaneSlots(batcher, center);
            DrawVanes(batcher, center);
            DrawCrankshaft(batcher, center);
            DrawJournalsAndRods(batcher, center);
            DrawComponentLabels(batcher, center);
            DrawChamberLabels(batcher, center);
            DrawInfoText(batcher, center);
            DrawControlsOverlay(batcher, center);
        }

        private void DrawStatorOuterBody(Batcher batcher, Vector2 center)
        {
            double outerOffset = 12;
            int segments = 64;
            for (int i = 0; i < segments; i++)
            {
                double a0 = VeinMath.TwoPi * i / segments;
                double a1 = VeinMath.TwoPi * (i + 1) / segments;
                double r0 = VeinMath.EllipseRadius(a0, Config.SemiMajorA + outerOffset, Config.SemiMinorB + outerOffset);
                double r1 = VeinMath.EllipseRadius(a1, Config.SemiMajorA + outerOffset, Config.SemiMinorB + outerOffset);
                var p0 = center + ToScreen(VeinMath.Polar(r0, a0));
                var p1 = center + ToScreen(VeinMath.Polar(r1, a1));
                batcher.DrawLine(p0, p1, StatorOuterColor, 4f);
            }
        }

        private void DrawStatorEllipse(Batcher batcher, Vector2 center)
        {
            int segments = 64;
            for (int i = 0; i < segments; i++)
            {
                double a0 = VeinMath.TwoPi * i / segments;
                double a1 = VeinMath.TwoPi * (i + 1) / segments;
                double r0 = VeinMath.EllipseRadius(a0, Config.SemiMajorA, Config.SemiMinorB);
                double r1 = VeinMath.EllipseRadius(a1, Config.SemiMajorA, Config.SemiMinorB);
                var p0 = center + ToScreen(VeinMath.Polar(r0, a0));
                var p1 = center + ToScreen(VeinMath.Polar(r1, a1));
                batcher.DrawLine(p0, p1, StatorColor, 3f);
            }
        }

        private void DrawPortArcs(Batcher batcher, Vector2 center)
        {
            foreach (var port in Config.Ports)
            {
                var color = port.Type == PortType.Inlet ? InletColor : OutletColor;
                double halfW = port.WidthAngleRad / 2.0;
                double start = port.CenterAngleRad - halfW;
                double end = port.CenterAngleRad + halfW;
                int segs = 12;
                for (int i = 0; i < segs; i++)
                {
                    double t0 = start + (end - start) * i / segs;
                    double t1 = start + (end - start) * (i + 1) / segs;
                    double re0 = VeinMath.EllipseRadius(t0, Config.SemiMajorA, Config.SemiMinorB);
                    double re1 = VeinMath.EllipseRadius(t1, Config.SemiMajorA, Config.SemiMinorB);
                    var p0 = center + ToScreen(VeinMath.Polar(re0, t0));
                    var p1 = center + ToScreen(VeinMath.Polar(re1, t1));
                    batcher.DrawLine(p0, p1, color, 8f);
                }

                double midR = VeinMath.EllipseRadius(port.CenterAngleRad, Config.SemiMajorA, Config.SemiMinorB);
                var labelWorld = VeinMath.Polar(midR + 18, port.CenterAngleRad);
                var labelPos = center + ToScreen(labelWorld);
                string label = port.Type == PortType.Inlet ? "Inlet" : "Outlet";
                var font = Graphics.Instance.BitmapFont;
                batcher.DrawString(font, label, labelPos - new Vector2(14, 6), port.Type == PortType.Inlet ? new Color(30, 80, 180) : new Color(180, 40, 30));
            }
        }

        private void DrawChamberFills(Batcher batcher, Vector2 center)
        {
            if (State.Chambers == null) return;
            var pixTex = Graphics.Instance.PixelTexture;
            for (int c = 0; c < State.Chambers.Length; c++)
            {
                var ch = State.Chambers[c];
                if (ch.BoundaryPoints.Count < 3) continue;

                var color = ChamberColors[c % ChamberColors.Length];
                var centroid = center + ToScreen(VeinMath.PolygonCentroid(ch.BoundaryPoints));

                for (int i = 0; i < ch.BoundaryPoints.Count; i++)
                {
                    var p0 = center + ToScreen(ch.BoundaryPoints[i]);
                    var p1 = center + ToScreen(ch.BoundaryPoints[(i + 1) % ch.BoundaryPoints.Count]);
                    DrawTriangle(batcher, pixTex, centroid, p0, p1, color);
                }
            }
        }

        private static void DrawTriangle(Batcher batcher, Nez.Textures.Sprite tex, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            batcher.DrawLine(a, b, color, 1f);
            batcher.DrawLine(b, c, color, 1f);
            batcher.DrawLine(c, a, color, 1f);

            int steps = 8;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / (steps + 1);
                var ab = Vector2.Lerp(a, b, t);
                var ac = Vector2.Lerp(a, c, t);
                batcher.DrawLine(ab, ac, color, 2f);
            }
        }

        private void DrawRotor(Batcher batcher, Vector2 center)
        {
            float screenR = (float)(Config.RotorRadius * Scale);
            batcher.DrawCircle(center, screenR, RotorColor, 2f, 48);
        }

        private void DrawVaneSlots(Batcher batcher, Vector2 center)
        {
            if (State.Vanes == null) return;
            float halfSlot = (float)(Config.SlotWidth * 0.5);
            foreach (var v in State.Vanes)
            {
                double phi = v.WorldAngle;
                double cosP = Math.Cos(phi);
                double sinP = Math.Sin(phi);
                double perpX = -sinP;
                double perpY = cosP;

                double innerR = Config.SlotInnerMargin;
                double outerR = Config.RotorRadius - Config.SlotOuterMargin;

                var p1 = new Vector2((float)(innerR * cosP + halfSlot * perpX), (float)(innerR * sinP + halfSlot * perpY));
                var p2 = new Vector2((float)(outerR * cosP + halfSlot * perpX), (float)(outerR * sinP + halfSlot * perpY));
                var p3 = new Vector2((float)(outerR * cosP - halfSlot * perpX), (float)(outerR * sinP - halfSlot * perpY));
                var p4 = new Vector2((float)(innerR * cosP - halfSlot * perpX), (float)(innerR * sinP - halfSlot * perpY));

                var s1 = center + ToScreen(p1);
                var s2 = center + ToScreen(p2);
                var s3 = center + ToScreen(p3);
                var s4 = center + ToScreen(p4);

                batcher.DrawLine(s1, s2, new Color(70, 70, 90), 1f);
                batcher.DrawLine(s2, s3, new Color(70, 70, 90), 1f);
                batcher.DrawLine(s3, s4, new Color(70, 70, 90), 1f);
                batcher.DrawLine(s4, s1, new Color(70, 70, 90), 1f);
            }
        }

        private void DrawVanes(Batcher batcher, Vector2 center)
        {
            if (State.Vanes == null) return;
            float halfVane = (float)(Config.VaneThickness * 0.5);
            foreach (var v in State.Vanes)
            {
                double phi = v.WorldAngle;
                double cosP = Math.Cos(phi);
                double sinP = Math.Sin(phi);
                double perpX = -sinP;
                double perpY = cosP;

                double innerR = Config.RotorRadius - Config.VaneRootInset;
                double outerR = v.EllipseRadius;

                var p1 = new Vector2((float)(innerR * cosP + halfVane * perpX), (float)(innerR * sinP + halfVane * perpY));
                var p2 = new Vector2((float)(outerR * cosP + halfVane * perpX), (float)(outerR * sinP + halfVane * perpY));
                var p3 = new Vector2((float)(outerR * cosP - halfVane * perpX), (float)(outerR * sinP - halfVane * perpY));
                var p4 = new Vector2((float)(innerR * cosP - halfVane * perpX), (float)(innerR * sinP - halfVane * perpY));

                var s1 = center + ToScreen(p1);
                var s2 = center + ToScreen(p2);
                var s3 = center + ToScreen(p3);
                var s4 = center + ToScreen(p4);

                batcher.DrawLine(s1, s2, VaneColor, 3f);
                batcher.DrawLine(s2, s3, VaneColor, 3f);
                batcher.DrawLine(s3, s4, VaneColor, 3f);
                batcher.DrawLine(s4, s1, VaneColor, 3f);

                int fillSteps = 4;
                for (int i = 0; i <= fillSteps; i++)
                {
                    float t = (float)i / fillSteps;
                    var left = Vector2.Lerp(s1, s2, t);
                    var right = Vector2.Lerp(s4, s3, t);
                    batcher.DrawLine(left, right, new Color(VaneColor, 120), 2f);
                }

                float tipScreenR = (float)(Config.TipRadius * Scale);
                var tipScreen = center + ToScreen(v.TipPoint);
                batcher.DrawCircle(tipScreen, tipScreenR, VaneColor, 2f, 12);

                var pinScreen = center + ToScreen(v.PinPoint);
                batcher.DrawCircle(pinScreen, 4f, new Color(60, 60, 60), 2f, 8);
            }
        }

        private void DrawCrankshaft(Batcher batcher, Vector2 center)
        {
            batcher.DrawCircle(center, 6f, CrankColor, 3f, 12);
            batcher.DrawCircle(center, (float)(Config.CrankRadius * Scale * 0.15), CrankColor, 1f, 16);
        }

        private void DrawJournalsAndRods(Batcher batcher, Vector2 center)
        {
            if (State.Vanes == null) return;
            foreach (var v in State.Vanes)
            {
                var journalScreen = center + ToScreen(v.JournalPoint);
                var pinScreen = center + ToScreen(v.PinPoint);

                batcher.DrawLine(journalScreen, pinScreen, RodColor, 2f);
                batcher.DrawCircle(journalScreen, 5f, JournalColor, 2f, 8);
            }
        }

        private void DrawComponentLabels(Batcher batcher, Vector2 center)
        {
            if (State.Vanes == null) return;
            var font = Graphics.Instance.BitmapFont;

            double statorLabelAngle = VeinMath.DegToRad(135);
            double statorR = VeinMath.EllipseRadius(statorLabelAngle, Config.SemiMajorA, Config.SemiMinorB) + 22;
            var statorLabelPos = center + ToScreen(VeinMath.Polar(statorR, statorLabelAngle));
            batcher.DrawString(font, "Stator", statorLabelPos - new Vector2(16, 6), LabelColor);

            double rotorLabelAngle = VeinMath.DegToRad(225);
            double rotorR = Config.RotorRadius * 0.55;
            var rotorLabelPos = center + ToScreen(VeinMath.Polar(rotorR, rotorLabelAngle));
            batcher.DrawString(font, "Rotor", rotorLabelPos - new Vector2(14, 6), LabelColor);

            batcher.DrawString(font, "Crankshaft", center + new Vector2(10, 8), LabelColor);

            for (int i = 0; i < State.Vanes.Length; i++)
            {
                var v = State.Vanes[i];

                double labelR = v.EllipseRadius + 14;
                var vaneLabelPos = center + ToScreen(VeinMath.Polar(labelR, v.WorldAngle));
                batcher.DrawString(font, $"V{i + 1}", vaneLabelPos - new Vector2(6, 6), LabelColor);

                var journalScreen = center + ToScreen(v.JournalPoint);
                batcher.DrawString(font, $"J{i + 1}", journalScreen + new Vector2(7, -4), LabelColor);
            }
        }

        private void DrawChamberLabels(Batcher batcher, Vector2 center)
        {
            if (State.Chambers == null) return;
            var font = Graphics.Instance.BitmapFont;
            for (int i = 0; i < State.Chambers.Length; i++)
            {
                var ch = State.Chambers[i];
                var labelScreen = center + ToScreen(ch.LabelPoint);
                string arrow = ch.IsExpanding ? "\u2191A" : "\u2193A";
                string text = $"C{i + 1}: {ch.Area:F0} {arrow}";
                if (ch.ActivePortType.HasValue)
                    text += ch.ActivePortType == PortType.Inlet ? " [Inlet]" : " [Outlet]";

                batcher.DrawString(font, text, labelScreen - new Vector2(30, 6), TextColor);
            }
        }

        private void DrawInfoText(Batcher batcher, Vector2 center)
        {
            var font = Graphics.Instance.BitmapFont;
            float topY = center.Y - (float)(Config.SemiMinorB * Scale) - 60;
            batcher.DrawString(font, "Elliptical Rotary Machine - Concept Animation", new Vector2(center.X - 180, topY), TextColor);

            float bottomY = center.Y + (float)(Config.SemiMinorB * Scale) + 30;
            batcher.DrawString(font, "Counter-rotating 1:1 via external gears", new Vector2(center.X - 140, bottomY), new Color(80, 80, 80));
            batcher.DrawString(font, $"Rotor: {VeinMath.RadToDeg(State.ThetaRotor):F1} deg   Crank: {VeinMath.RadToDeg(State.ThetaCrank):F1} deg", new Vector2(center.X - 140, bottomY + 18), new Color(80, 80, 80));
        }

        private void DrawControlsOverlay(Batcher batcher, Vector2 center)
        {
            var font = Graphics.Instance.BitmapFont;
            var hintColor = new Color(100, 100, 120);
            float rightX = center.X + (float)(Config.SemiMajorA * Scale) + 30;
            float topY = center.Y - (float)(Config.SemiMinorB * Scale);

            string status = IsRunning ? "RUNNING" : "PAUSED";
            var statusColor = IsRunning ? new Color(40, 140, 40) : new Color(180, 60, 40);
            batcher.DrawString(font, status, new Vector2(rightX, topY), statusColor);

            batcher.DrawString(font, "[Space] Start / Stop", new Vector2(rightX, topY + 24), hintColor);
            batcher.DrawString(font, "[R] Reset", new Vector2(rightX, topY + 42), hintColor);
            batcher.DrawString(font, "[Esc] Back", new Vector2(rightX, topY + 60), hintColor);

            if (!IsRunning)
            {
                batcher.DrawString(font, "-- PAUSED --", new Vector2(center.X - 36, center.Y - (float)(Config.SemiMinorB * Scale) - 36), new Color(180, 60, 40));
            }
        }
    }

    #endregion

    #region Scene

    public class VeinAnimationScene : Scene
    {
        private readonly Action _onBack;
        private MachineConfig _config;
        private MachineState _state;
        private VeinMachineRenderer _renderer;
        private double _omegaRotor;
        private bool _isRunning = true;
        private KeyboardState _previousKeyboardState;

        public VeinAnimationScene(Action onBack = null)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();
            SetDesignResolution(Screen.Width, Screen.Height, SceneResolutionPolicy.None);
            ClearColor = new Color(240, 240, 245);

            _config = CreateDefaultConfig();
            _omegaRotor = _config.RotorRpm * VeinMath.TwoPi / 60.0;

            _state = new MachineState
            {
                Vanes = new VaneState[_config.VaneCount],
                Chambers = new ChamberState[_config.VaneCount],
            };
            for (int i = 0; i < _config.VaneCount; i++)
            {
                _state.Vanes[i] = new VaneState { Index = i, SlotPhase = i * VeinMath.TwoPi / _config.VaneCount };
                _state.Chambers[i] = new ChamberState { Index = i };
            }

            var center = new Vector2(Screen.Width / 2f, Screen.Height / 2f);
            var entity = CreateEntity("vein-machine", center);
            _renderer = entity.AddComponent(new VeinMachineRenderer
            {
                Config = _config,
                State = _state,
                Scale = 2.8f,
                IsRunning = _isRunning,
            });
            _renderer.LocalOffset = Vector2.Zero;
        }

        public override void Update()
        {
            base.Update();
            HandleInput();

            if (!_isRunning)
                return;

            float dt = Time.DeltaTime;
            _state.Time += dt;
            _state.ThetaRotor = VeinMath.NormalizeAngle(_state.ThetaRotor + _omegaRotor * dt);
            _state.ThetaCrank = VeinMath.NormalizeAngle(-_state.ThetaRotor + _config.CrankPhaseBase);

            UpdateVanes();
            UpdateChambers();
        }

        private void HandleInput()
        {
            var keyboard = Keyboard.GetState();

            if (keyboard.IsKeyDown(Keys.Space) && !_previousKeyboardState.IsKeyDown(Keys.Space))
            {
                _isRunning = !_isRunning;
                _renderer.IsRunning = _isRunning;
            }

            if (keyboard.IsKeyDown(Keys.R) && !_previousKeyboardState.IsKeyDown(Keys.R))
            {
                _state.Time = 0;
                _state.ThetaRotor = 0;
                _state.ThetaCrank = VeinMath.NormalizeAngle(_config.CrankPhaseBase);
                UpdateVanes();
                UpdateChambers();
            }

            if (keyboard.IsKeyDown(Keys.Escape) && !_previousKeyboardState.IsKeyDown(Keys.Escape))
            {
                _onBack?.Invoke();
            }

            _previousKeyboardState = keyboard;
        }

        private void UpdateVanes()
        {
            for (int i = 0; i < _config.VaneCount; i++)
            {
                var v = _state.Vanes[i];
                v.WorldAngle = VeinMath.NormalizeAngle(_state.ThetaRotor + v.SlotPhase);
                v.EllipseRadius = VeinMath.EllipseRadius(v.WorldAngle, _config.SemiMajorA, _config.SemiMinorB);
                v.Extension = v.EllipseRadius - _config.RotorRadius;
                v.TipPoint = VeinMath.Polar(v.EllipseRadius, v.WorldAngle);
                v.RootGuidePoint = VeinMath.Polar(_config.RotorRadius, v.WorldAngle);

                double pinR = _config.RotorRadius + v.Extension * 0.35;
                v.PinPoint = VeinMath.Polar(pinR, v.WorldAngle);

                double journalAngle = _state.ThetaCrank + v.SlotPhase;
                v.JournalPoint = VeinMath.Polar(_config.CrankRadius, journalAngle);
            }
        }

        private void UpdateChambers()
        {
            int n = _config.VaneCount;
            int nRotorArc = 16;
            int nStatorArc = 24;

            for (int i = 0; i < n; i++)
            {
                var ch = _state.Chambers[i];
                int next = (i + 1) % n;
                double phi0 = _state.Vanes[i].WorldAngle;
                double phi1 = _state.Vanes[next].WorldAngle;

                double diff = phi1 - phi0;
                if (diff <= 0) diff += VeinMath.TwoPi;
                double phiEnd = phi0 + diff;

                var pts = new List<Vector2>();

                pts.AddRange(VeinMath.SampleCircleArc(_config.RotorRadius, phi0, phiEnd, nRotorArc));

                var statorPts = VeinMath.SampleEllipseArc(_config.SemiMajorA, _config.SemiMinorB, phiEnd, phi0, nStatorArc);
                pts.AddRange(statorPts);

                double prevArea = ch.Area;
                ch.BoundaryPoints = pts;
                ch.Area = VeinMath.PolygonArea(pts);
                ch.PreviousArea = prevArea;
                ch.IsExpanding = ch.Area > prevArea + 0.01;

                double midAngle = VeinMath.MidAngle(phi0, phiEnd > VeinMath.TwoPi ? phiEnd - VeinMath.TwoPi : phi1);
                double midR = (_config.RotorRadius + VeinMath.EllipseRadius(midAngle, _config.SemiMajorA, _config.SemiMinorB)) * 0.5;
                ch.LabelPoint = VeinMath.Polar(midR, midAngle);

                ch.ActivePortType = null;
                foreach (var port in _config.Ports)
                {
                    if (VeinMath.AngleInArc(midAngle, port.CenterAngleRad, port.WidthAngleRad / 2.0))
                    {
                        ch.ActivePortType = port.Type;
                        break;
                    }
                }
            }
        }

        private static MachineConfig CreateDefaultConfig()
        {
            var config = new MachineConfig();
            double portWidthRad = VeinMath.DegToRad(24);
            config.Ports = new List<PortSpec>
            {
                new() { CenterAngleRad = VeinMath.DegToRad(10), WidthAngleRad = portWidthRad, Type = PortType.Inlet },
                new() { CenterAngleRad = VeinMath.DegToRad(170), WidthAngleRad = portWidthRad, Type = PortType.Outlet },
                new() { CenterAngleRad = VeinMath.DegToRad(190), WidthAngleRad = portWidthRad, Type = PortType.Inlet },
                new() { CenterAngleRad = VeinMath.DegToRad(350), WidthAngleRad = portWidthRad, Type = PortType.Outlet },
            };
            return config;
        }
    }

    #endregion
}
