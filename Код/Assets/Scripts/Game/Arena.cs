using System.Collections.Generic;
using UnityEngine;

public class Wall : MonoBehaviour
{
    public bool blocksProjectiles = true;
}

public class ArenaInfo
{
    public string name;
    public bool circle;
    public float radius;
    public Vector2 half;
    public Vector2 playerStart;
    public Vector2 bossSpawn;
    public readonly List<Vector2> spawns = new List<Vector2>();

    public bool Inside(Vector2 p)
    {
        if (circle) return p.magnitude < radius + 0.3f;
        return Mathf.Abs(p.x) < half.x + 0.3f && Mathf.Abs(p.y) < half.y + 0.3f;
    }
}

// Арени за ескізом: варіант B «Колонада» для арен 1–3, варіант A «Кільце» для боса.
public static class Arena
{
    public const float W = 12.8f, H = 7.2f, Thick = 0.4f, BossRadius = 3.4f;

    public static ArenaInfo Build(int index, Transform root)
    {
        if (index >= 3) return BuildRing(root);
        var info = new ArenaInfo { half = new Vector2(W / 2, H / 2), playerStart = new Vector2(0, -2.6f) };
        float hw = W / 2, hh = H / 2;

        Gfx.Tiled("floor", Gfx.Art("floor"), Vector2.zero, new Vector2(W, H), Tile, Gfx.OrderFloor, root, FloorTint);
        ScatterRocks(root, index, p => Mathf.Abs(p.x) < hw - 0.1f && Mathf.Abs(p.y) < hh - 0.1f);
        // темна смуга під стінами — глибина
        var shade = Gfx.Make("shade", Gfx.Square, new Color(0, 0, 0, 0.35f), Gfx.OrderDecor, root);
        shade.transform.position = new Vector2(0, hh - 0.1f);
        shade.transform.localScale = new Vector3(W, 0.2f, 1);

        // зовнішні стіни
        Box(root, new Vector2(0, hh + Thick / 2), new Vector2(W + Thick * 2, Thick), Pal.Wall, true);
        Box(root, new Vector2(0, -hh - Thick / 2), new Vector2(W + Thick * 2, Thick), Pal.Wall, true);
        Box(root, new Vector2(-hw - Thick / 2, 0), new Vector2(Thick, H), Pal.Wall, true);
        Box(root, new Vector2(hw + Thick / 2, 0), new Vector2(Thick, H), Pal.Wall, true);

        // ворота (лише візуальні, звідси з'являються вороги)
        Gate(root, new Vector2(0, hh + Thick / 2), new Vector2(1.2f, Thick));
        Gate(root, new Vector2(-hw - Thick / 2, 0), new Vector2(Thick, 1.2f));
        Gate(root, new Vector2(hw + Thick / 2, 0), new Vector2(Thick, 1.2f));
        info.spawns.Add(new Vector2(0, hh - 0.6f));
        info.spawns.Add(new Vector2(-hw + 0.6f, 0));
        info.spawns.Add(new Vector2(hw - 0.6f, 0));

        float p = 0.6f;
        switch (index)
        {
            case 0:
                info.name = "Колонада I";
                foreach (var v in new[] { new Vector2(-3, 1.5f), new Vector2(3, 1.5f), new Vector2(-3, -1.5f), new Vector2(3, -1.5f) })
                    Box(root, v, Vector2.one * p, Pal.Pillar, true);
                Box(root, Vector2.zero, new Vector2(1.4f, 0.25f), Pal.LowWall, false);
                break;
            case 1:
                info.name = "Колонада II";
                foreach (var v in new[] { new Vector2(-4.2f, 1.8f), new Vector2(4.2f, 1.8f), new Vector2(-4.2f, -1.8f), new Vector2(4.2f, -1.8f), new Vector2(0, 1.8f), new Vector2(0, -1.0f) })
                    Box(root, v, Vector2.one * p, Pal.Pillar, true);
                Box(root, new Vector2(-2.1f, 0), new Vector2(0.25f, 1.4f), Pal.LowWall, false);
                Box(root, new Vector2(2.1f, 0), new Vector2(0.25f, 1.4f), Pal.LowWall, false);
                break;
            default:
                info.name = "Колонада III";
                foreach (var v in new[] { new Vector2(-2.4f, 1.1f), new Vector2(2.4f, 1.1f), new Vector2(-2.4f, -1.1f), new Vector2(2.4f, -1.1f),
                                          new Vector2(-4.8f, 0), new Vector2(4.8f, 0), new Vector2(0, 2.4f) })
                    Box(root, v, Vector2.one * 0.55f, Pal.Pillar, true);
                Box(root, new Vector2(0, -1.4f), new Vector2(1.6f, 0.25f), Pal.LowWall, false);
                break;
        }
        return info;
    }

    static ArenaInfo BuildRing(Transform root)
    {
        var info = new ArenaInfo { name = "Кільце", circle = true, radius = BossRadius, playerStart = new Vector2(0, -2.2f), bossSpawn = new Vector2(0, 1.6f) };
        // кільце стіни з цегляних плиток
        int bricks = 44;
        for (int i = 0; i < bricks; i++)
        {
            float a = i / (float)bricks * 360f;
            Vector2 d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            var b = Gfx.Make("brick", Gfx.Art("wall"), Color.white, Gfx.OrderWall, root);
            b.transform.position = d * (BossRadius + 0.24f);
            b.transform.rotation = Quaternion.Euler(0, 0, a - 90f);
            b.transform.localScale = new Vector3(0.56f, 0.5f, 1);
        }
        // кругла підлога: плитка, обрізана маскою
        var maskGo = new GameObject("floorMask");
        maskGo.transform.SetParent(root, false);
        var mask = maskGo.AddComponent<SpriteMask>();
        mask.sprite = Gfx.Circle;
        maskGo.transform.localScale = Vector3.one * BossRadius * 2f;
        var floor = Gfx.Tiled("floor", Gfx.Art("floor"), Vector2.zero, Vector2.one * BossRadius * 2f, Tile, Gfx.OrderFloor, root, FloorTint);
        floor.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        ScatterRocks(root, 3, p => p.magnitude < BossRadius - 0.5f);
        var inner = Gfx.Make("inner", Gfx.Ring, new Color(0, 0, 0, 0.25f), Gfx.OrderDecor + 1, root);
        inner.transform.localScale = Vector3.one * BossRadius * 1.2f;

        var go = new GameObject("ringCollider");
        go.transform.SetParent(root, false);
        var edge = go.AddComponent<EdgeCollider2D>();
        var pts = new Vector2[65];
        for (int i = 0; i <= 64; i++)
        {
            float a = i / 64f * Mathf.PI * 2f;
            pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * BossRadius;
        }
        edge.points = pts;
        edge.edgeRadius = 0.05f;
        go.AddComponent<Wall>().blocksProjectiles = true;
        info.spawns.Add(new Vector2(-2.4f, 1.2f));
        info.spawns.Add(new Vector2(2.4f, 1.2f));
        return info;
    }

    const float Tile = 0.8f;
    static readonly Color FloorTint = new Color(0.5f, 0.47f, 0.5f);   // темніша підлога — червоні телеграфи читаються краще   // розмір плитки підлоги у світі (16×9 плиток на арену)

    static void ScatterRocks(Transform root, int seed, System.Func<Vector2, bool> inside)
    {
        var rng = new System.Random(seed * 7919 + 13);
        for (int i = 0; i < 10; i++)
        {
            float x = (rng.Next(16) - 7.5f) * Tile, y = (rng.Next(9) - 4f) * Tile;
            var p = new Vector2(x, y);
            if (!inside(p)) continue;
            var sr = Gfx.Make("rocks", Gfx.Art(rng.Next(2) == 0 ? "floor_rocks1" : "floor_rocks2"), new Color(FloorTint.r, FloorTint.g, FloorTint.b, 0.6f), Gfx.OrderDecor, root);
            sr.transform.position = p;
            sr.transform.localScale = Vector3.one * Tile;
        }
    }

    // Колізійний об'єкт без власного спрайту + візуал за типом.
    static void Box(Transform root, Vector2 pos, Vector2 size, Color c, bool blocksProjectiles)
    {
        var go = new GameObject(blocksProjectiles ? "wall" : "lowWall");
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = size;
        go.AddComponent<Wall>().blocksProjectiles = blocksProjectiles;

        bool outer = c == Pal.Wall;
        if (outer)
        {
            float tile = Mathf.Min(size.x, size.y);
            Gfx.Tiled("bricks", Gfx.Art("wall"), pos, size, tile, Gfx.OrderWall, go.transform);
        }
        else if (blocksProjectiles)
        {
            // колона: тінь + кам'яний стовп
            var sh = Gfx.Make("shadow", Gfx.Circle, new Color(0, 0, 0, 0.35f), Gfx.OrderWall - 1, go.transform);
            sh.transform.position = pos + new Vector2(0.06f, -size.y * 0.45f);
            sh.transform.localScale = new Vector3(size.x * 1.3f, size.y * 0.5f, 1);
            var pl = Gfx.Make("pillar", Gfx.Art("pillar"), Color.white, Gfx.OrderWall, go.transform);
            pl.transform.position = pos;
            pl.transform.localScale = new Vector3(size.x * 1.1f, size.y * 1.1f, 1);
        }
        else
        {
            // низька стінка: ряд секцій паркану (стріли пролітають)
            bool vertical = size.y > size.x;
            float len = vertical ? size.y : size.x;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.4f));
            float step = len / n;
            for (int i = 0; i < n; i++)
            {
                float o = -len / 2 + step * (i + 0.5f);
                var f = Gfx.Make("fence", Gfx.Art("fence"), Color.white, Gfx.OrderWall, go.transform);
                f.transform.position = pos + (vertical ? new Vector2(0, o) : new Vector2(o, 0));
                f.transform.rotation = Quaternion.Euler(0, 0, vertical ? 90f : 0f);
                f.transform.localScale = new Vector3(step * 1.05f, 0.45f, 1);
            }
        }
    }

    static void Gate(Transform root, Vector2 pos, Vector2 size)
    {
        bool side = size.y > size.x;
        var sr = Gfx.Make("gate", Gfx.Art("door"), Color.white, Gfx.OrderWall + 1, root);
        sr.transform.position = pos;
        sr.transform.rotation = Quaternion.Euler(0, 0, side ? (pos.x < 0 ? -90f : 90f) : 0f);
        sr.transform.localScale = Vector3.one * 0.75f;
        var glow = Gfx.Make("gateGlow", Gfx.Circle, new Color(Pal.Danger.r, Pal.Danger.g, Pal.Danger.b, 0.18f), Gfx.OrderDecor, root);
        glow.transform.position = pos * 0.94f;
        glow.transform.localScale = Vector3.one * 1.3f;
    }

    // Чи пролетить снаряд з a в b, не вдарившись у колону/стіну.
    public static bool ProjectileClear(Vector2 a, Vector2 b)
    {
        var hits = Physics2D.LinecastAll(a, b);
        foreach (var h in hits)
        {
            var w = h.collider.GetComponent<Wall>();
            if (w != null && w.blocksProjectiles) return false;
        }
        return true;
    }

    public static float RayToWall(Vector2 origin, Vector2 dir, float max)
    {
        float best = max;
        var hits = Physics2D.RaycastAll(origin, dir, max);
        foreach (var h in hits)
        {
            var w = h.collider.GetComponent<Wall>();
            if (w != null && w.blocksProjectiles && h.distance < best && h.distance > 0.001f) best = h.distance;
        }
        return best;
    }
}
