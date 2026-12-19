using UnityEngine;
using UnityEngine.UIElements;

namespace Eclipse.UI
{
    public enum MarkKind { Pending, Active, Done }

    /// <summary>Malá značka stavu kreslená tvarem (ne jen barvou): prázdný kruh, kruh s tečkou, kruh s fajfkou.</summary>
    public sealed class StatusMark : VisualElement
    {
        readonly MarkKind _kind;

        public StatusMark(MarkKind kind)
        {
            _kind = kind;
            AddToClassList("mark");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var r = contentRect;
            var c = new Vector2(r.width * 0.5f, r.height * 0.5f);
            float radius = Mathf.Min(r.width, r.height) * 0.5f - 2f;
            var accent = new Color32(0xE7, 0xB8, 0x66, 255);
            var ok = new Color32(0x6C, 0xC3, 0x8A, 255);
            var dim = new Color32(0x9A, 0xA4, 0xB2, 255);
            p.lineWidth = 2f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            switch (_kind)
            {
                case MarkKind.Pending:
                    p.strokeColor = dim;
                    p.BeginPath(); p.Arc(c, radius, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                    break;
                case MarkKind.Active:
                    p.strokeColor = accent;
                    p.BeginPath(); p.Arc(c, radius, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                    p.fillColor = accent;
                    p.BeginPath(); p.Arc(c, radius * 0.45f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                    break;
                default:
                    p.fillColor = ok;
                    p.BeginPath(); p.Arc(c, radius, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                    p.strokeColor = new Color32(0x0E, 0x11, 0x16, 255);
                    p.BeginPath();
                    p.MoveTo(new Vector2(c.x - radius * 0.45f, c.y + radius * 0.02f));
                    p.LineTo(new Vector2(c.x - radius * 0.1f, c.y + radius * 0.38f));
                    p.LineTo(new Vector2(c.x + radius * 0.5f, c.y - radius * 0.34f));
                    p.Stroke();
                    break;
            }
        }
    }

    /// <summary>Jemné praskliny skla přes obrazovku tabletu (kosmetika, nesmí zhoršit čitelnost).</summary>
    public sealed class CrackOverlay : VisualElement
    {
        public CrackOverlay()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0; style.top = 0; style.right = 0; style.bottom = 0;
            generateVisualContent += Draw;
        }

        // Pevná, ručně zadaná geometrie v normalizovaných souřadnicích (0..1), aby byl vzhled stálý.
        static readonly float[][] Lines =
        {
            new[] { 0.940f, 0.000f, 0.925f, 0.045f, 0.900f, 0.085f, 0.872f, 0.150f },
            new[] { 0.925f, 0.045f, 0.955f, 0.090f, 1.000f, 0.115f },
            new[] { 0.900f, 0.085f, 0.918f, 0.150f, 0.905f, 0.215f },
            new[] { 0.940f, 0.000f, 0.968f, 0.035f, 1.000f, 0.048f },
            new[] { 0.872f, 0.150f, 0.840f, 0.168f, 0.815f, 0.205f },
            new[] { 0.900f, 0.085f, 0.855f, 0.070f, 0.820f, 0.075f },
        };

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var r = contentRect;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            for (int pass = 0; pass < 2; pass++)
            {
                p.lineWidth = pass == 0 ? 3f : 1.2f;
                p.strokeColor = pass == 0 ? new Color(0f, 0f, 0f, 0.22f) : new Color(1f, 1f, 1f, 0.07f);
                foreach (var l in Lines)
                {
                    p.BeginPath();
                    p.MoveTo(new Vector2(r.width * l[0], r.height * l[1]));
                    for (int i = 2; i < l.Length; i += 2) p.LineTo(new Vector2(r.width * l[i], r.height * l[i + 1]));
                    p.Stroke();
                }
            }
        }
    }
}
