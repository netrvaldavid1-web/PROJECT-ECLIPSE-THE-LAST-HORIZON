using System;
using System.Collections.Generic;
using System.Globalization;

namespace Eclipse.Narrative
{
    /// <summary>Podmínka v datech příběhu. type: "flag" | "item" | "always".</summary>
    [Serializable]
    public sealed class Condition
    {
        public string type = "flag";
        public string key;
        /// <summary>"set" (existuje), "unset", "==", "!=", ">=", "<=", ">" , "<"</summary>
        public string op = "set";
        public string value;
    }

    /// <summary>Efekt v datech příběhu. op: "set" | "add" | "remove" | "give" | "take".
    /// give/take: key = id předmětu, value = počet (výchozí 1).</summary>
    [Serializable]
    public sealed class Effect
    {
        public string op = "set";
        public string key;
        public string value;
    }

    /// <summary>Svět, se kterým podmínky a efekty pracují (příznaky + inventář).</summary>
    public interface INarrativeContext
    {
        WorldFlags Flags { get; }
        int ItemCount(string itemId);
        bool GiveItem(string itemId, int amount);
        bool TakeItem(string itemId, int amount);
    }

    /// <summary>Kontext, který může efekt místo provedení přeposlat (klient → server).</summary>
    public interface IEffectInterceptor
    {
        bool Intercept(Effect e);
    }

    public static class NarrativeLogic
    {
        public static bool Check(Condition c, INarrativeContext ctx)
        {
            if (c == null) return true;
            switch (c.type)
            {
                case "always": return true;
                case "item":
                {
                    int n = ctx.ItemCount(c.key);
                    switch (c.op)
                    {
                        case null:
                        case "set": return n >= ParseInt(c.value, 1);
                        case "unset": return n == 0;
                        default: return Compare(n, c.op, ParseInt(c.value, 1));
                    }
                }
                case "flag":
                {
                    var f = ctx.Flags;
                    switch (c.op)
                    {
                        case null:
                        case "set": return f.Has(c.key);
                        case "unset": return !f.Has(c.key);
                        case "==": return f.Get(c.key) == c.value;
                        case "!=": return f.Get(c.key) != c.value;
                        default: return Compare(f.GetInt(c.key), c.op, ParseInt(c.value, 0));
                    }
                }
                default: throw new ArgumentException($"Neznámý typ podmínky '{c.type}'");
            }
        }

        public static bool CheckAll(IEnumerable<Condition> conditions, INarrativeContext ctx)
        {
            if (conditions == null) return true;
            foreach (var c in conditions) if (!Check(c, ctx)) return false;
            return true;
        }

        public static void Apply(Effect e, INarrativeContext ctx)
        {
            if (e == null) return;
            if (ctx is IEffectInterceptor i && i.Intercept(e)) return;
            switch (e.op)
            {
                case null:
                case "set": ctx.Flags.Set(e.key, e.value ?? "1"); break;
                case "add": ctx.Flags.Add(e.key, ParseInt(e.value, 1)); break;
                case "remove": ctx.Flags.Remove(e.key); break;
                case "give": ctx.GiveItem(e.key, ParseInt(e.value, 1)); break;
                case "take": ctx.TakeItem(e.key, ParseInt(e.value, 1)); break;
                default: throw new ArgumentException($"Neznámý efekt '{e.op}'");
            }
        }

        public static void ApplyAll(IEnumerable<Effect> effects, INarrativeContext ctx)
        {
            if (effects == null) return;
            foreach (var e in effects) Apply(e, ctx);
        }

        static bool Compare(int a, string op, int b) => op switch
        {
            "==" => a == b, "!=" => a != b, ">=" => a >= b, "<=" => a <= b, ">" => a > b, "<" => a < b,
            _ => throw new ArgumentException($"Neznámý operátor '{op}'"),
        };

        static int ParseInt(string s, int fallback)
            => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;
    }
}
