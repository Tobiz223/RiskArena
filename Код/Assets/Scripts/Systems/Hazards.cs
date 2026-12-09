using System.Collections.Generic;
using UnityEngine;

public enum HazardShape { Circle, Sector, Box }

// Атака ворога з чесним телеграфом: спершу показується зона та заповнення (скільки лишилось),
// потім коротке активне вікно, коли зона завдає шкоди.
public class Hazard
{
    public HazardShape shape;
    public Vector2 center;
    public float radius;          // Circle / Sector
    public float angle;           // градуси, напрямок
    public float halfArc;         // Sector
    public float length, width;   // Box: від center уздовж angle
    public float telegraph, active;
    public float t;
    public float damage;
    public Enemy owner;
    public bool hitDone, nearDone, cancelled;
    public bool followOwner;      // Box для ривка боса: тримається за власником не треба — лишаємо статичним

    public SpriteRenderer outline, fill;

    public bool Active => !cancelled && t >= telegraph && t < telegraph + active;
    public bool Done => cancelled || t >= telegraph + active;
    public float TimeToActive => telegraph - t;

    public Vector2 Dir => new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

    // Відстань від точки до межі зони (від'ємна — всередині).
    public float Distance(Vector2 p)
    {
        Vector2 v = p - center;
        switch (shape)
        {
            case HazardShape.Circle:
                return v.magnitude - radius;
            case HazardShape.Sector:
            {
                float d = v.magnitude;
                float a = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
                float da = Mathf.Abs(Mathf.DeltaAngle(angle, a));
                if (da <= halfArc) return d - radius;
                float e1 = SegDist(p, center, center + Rot(angle + halfArc) * radius);
                float e2 = SegDist(p, center, center + Rot(angle - halfArc) * radius);
                return Mathf.Min(e1, e2);
            }
            default:
            {
                Vector2 dir = Dir;
                float x = Vector2.Dot(v, dir);
                float y = Vector2.Dot(v, new Vector2(-dir.y, dir.x));
                float qx = Mathf.Abs(x - length * 0.5f) - length * 0.5f;
                float qy = Mathf.Abs(y) - width * 0.5f;
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                return outside + inside;
            }
        }
    }

    static Vector2 Rot(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
        return (p - (a + ab * k)).magnitude;
    }
}

public class Hazards
{
    public readonly List<Hazard> list = new List<Hazard>();
    Transform root;

    public void SetRoot(Transform r) { root = r; }

    public Hazard Circle(Vector2 c, float r, float telegraph, float active, float dmg, Enemy owner)
    {
        var h = new Hazard { shape = HazardShape.Circle, center = c, radius = r, telegraph = telegraph, active = active, damage = dmg, owner = owner };
        h.outline = Gfx.Make("hz", Gfx.Circle, Color.clear, Gfx.OrderTelegraph, root);
        h.fill = Gfx.Make("hzf", Gfx.Circle, Color.clear, Gfx.OrderTelegraph + 1, root);
        h.outline.transform.position = c; h.fill.transform.position = c;
        h.outline.transform.localScale = Vector3.one * r * 2f;
        return Add(h);
    }

    public Hazard Sector(Vector2 c, float r, float angle, float halfArc, float telegraph, float active, float dmg, Enemy owner)
    {
        var h = new Hazard { shape = HazardShape.Sector, center = c, radius = r, angle = angle, halfArc = halfArc, telegraph = telegraph, active = active, damage = dmg, owner = owner };
        var spr = Gfx.Sector(halfArc * 2f);
        h.outline = Gfx.Make("hz", spr, Color.clear, Gfx.OrderTelegraph, root);
        h.fill = Gfx.Make("hzf", spr, Color.clear, Gfx.OrderTelegraph + 1, root);
        foreach (var sr in new[] { h.outline, h.fill })
        {
            sr.transform.position = c;
            sr.transform.rotation = Quaternion.Euler(0, 0, angle);
        }
        h.outline.transform.localScale = Vector3.one * r;
        return Add(h);
    }

    public Hazard Box(Vector2 start, float angle, float length, float width, float telegraph, float active, float dmg, Enemy owner)
    {
        var h = new Hazard { shape = HazardShape.Box, center = start, angle = angle, length = length, width = width, telegraph = telegraph, active = active, damage = dmg, owner = owner };
        h.outline = Gfx.Make("hz", Gfx.Square, Color.clear, Gfx.OrderTelegraph, root);
        h.fill = Gfx.Make("hzf", Gfx.Square, Color.clear, Gfx.OrderTelegraph + 1, root);
        h.outline.transform.position = start + h.Dir * length * 0.5f;
        h.outline.transform.rotation = Quaternion.Euler(0, 0, angle);
        h.outline.transform.localScale = new Vector3(length, width, 1);
        h.fill.transform.rotation = Quaternion.Euler(0, 0, angle);
        return Add(h);
    }

    Hazard Add(Hazard h)
    {
        list.Add(h);
        UpdateVisual(h);
        return h;
    }

    public void Tick(float dt, Player player, RiskSystem risk)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var h = list[i];
            if (h.owner != null && h.owner.Dead && h.t < h.telegraph) h.cancelled = true;
            h.t += dt;
            if (h.Active && player != null && !player.Dead) Evaluate(h, player, risk);
            if (h.Done)
            {
                if (h.outline) Object.Destroy(h.outline.gameObject);
                if (h.fill) Object.Destroy(h.fill.gameObject);
                list.RemoveAt(i);
                continue;
            }
            UpdateVisual(h);
        }
    }

    void Evaluate(Hazard h, Player p, RiskSystem risk)
    {
        if (h.hitDone) return;
        float d = h.Distance(p.Pos) - Cfg.PlayerRadius;
        if (d < 0f)
        {
            h.hitDone = true;
            if (p.DashInvuln) { if (!h.nearDone) { h.nearDone = true; risk.NearMiss(true, 1f, p.Pos); } }
            else
            {
                Vector2 from = h.shape == HazardShape.Box ? h.Dir : (p.Pos - h.center).normalized;
                p.TakeDamage(h.damage, from);
            }
        }
        else if (!h.nearDone && p.RecentlyDashed && d < risk.GrazeMargin)
        {
            h.nearDone = true;
            risk.NearMiss(false, 1f - d / risk.GrazeMargin, p.Pos);
        }
    }

    void UpdateVisual(Hazard h)
    {
        float prog = h.telegraph > 0 ? Mathf.Clamp01(h.t / h.telegraph) : 1f;
        bool act = h.t >= h.telegraph;
        var c = Pal.Danger;
        // Контур: постійна напівпрозора зона. Заповнення: росте до повного розміру рівно до моменту удару.
        h.outline.color = new Color(c.r, c.g, c.b, act ? 0.55f : 0.16f + 0.06f * Mathf.Sin(h.t * 25f));
        h.fill.color = new Color(c.r, c.g, c.b, act ? 0.75f : 0.28f);
        switch (h.shape)
        {
            case HazardShape.Circle:
                h.fill.transform.localScale = Vector3.one * h.radius * 2f * (act ? 1f : prog);
                break;
            case HazardShape.Sector:
                h.fill.transform.localScale = Vector3.one * h.radius * (act ? 1f : prog);
                break;
            case HazardShape.Box:
                float L = h.length * (act ? 1f : prog);
                h.fill.transform.position = h.center + h.Dir * L * 0.5f;
                h.fill.transform.localScale = new Vector3(L, h.width, 1);
                break;
        }
    }

    public void Clear()
    {
        foreach (var h in list)
        {
            if (h.outline) Object.Destroy(h.outline.gameObject);
            if (h.fill) Object.Destroy(h.fill.gameObject);
        }
        list.Clear();
    }
}
