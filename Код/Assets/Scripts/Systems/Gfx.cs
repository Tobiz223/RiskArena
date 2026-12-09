using System.Collections.Generic;
using UnityEngine;

// Процедурні спрайти: жодних зовнішніх ассетів.
public static class Gfx
{
    static Sprite circle, ring, square;
    static readonly Dictionary<int, Sprite> sectors = new Dictionary<int, Sprite>();

    // Коло діаметром 1 юніт.
    public static Sprite Circle { get { if (circle == null) circle = MakeDisc(64, 0f); return circle; } }
    // Кільце діаметром 1 юніт (товщина 10% радіуса).
    public static Sprite Ring { get { if (ring == null) ring = MakeDisc(128, 0.88f); return ring; } }
    // Квадрат 1×1 юніт.
    public static Sprite Square
    {
        get
        {
            if (square == null)
            {
                var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
                t.SetPixels32(px); t.Apply();
                t.filterMode = FilterMode.Point;
                square = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            }
            return square;
        }
    }

    // Сектор радіусом 1 юніт, спрямований уздовж +X. Масштаб = радіус.
    public static Sprite Sector(float arcDeg)
    {
        int key = Mathf.RoundToInt(arcDeg);
        if (sectors.TryGetValue(key, out var s)) return s;
        int size = 128; float r = size / 2f;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Abs(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                float a = Mathf.Clamp01(r - d);
                if (ang > key / 2f) a = 0f;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px); t.Apply();
        s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), r);
        sectors[key] = s;
        return s;
    }

    static Sprite MakeDisc(int size, float inner)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d);
                if (inner > 0f) a = Mathf.Min(a, Mathf.Clamp01(d - inner * r));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px); t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    // Піксель-арт з Resources/Art (Kenney Tiny Dungeon, CC0). 16 px = 1 юніт.
    static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
    public static Sprite Art(string name)
    {
        if (art.TryGetValue(name, out var s) && s != null) return s;
        s = Resources.Load<Sprite>("Art/" + name);
        if (s == null) Debug.LogWarning("[Gfx] missing art: " + name);
        art[name] = s;
        return s;
    }

    // Плитка, що повторюється: tile — розмір однієї плитки у світі, size — розмір області.
    public static SpriteRenderer Tiled(string name, Sprite s, Vector2 pos, Vector2 size, float tile, int order, Transform parent, Color? tint = null)
    {
        var sr = Make(name, s, tint ?? Color.white, order, parent);
        sr.transform.position = pos;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.transform.localScale = new Vector3(tile, tile, 1);
        sr.size = size / tile;
        return sr;
    }

    public static SpriteRenderer Make(string name, Sprite s, Color c, int order, Transform parent)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.color = c; sr.sortingOrder = order;
        return sr;
    }

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }

    // Порядок відмальовки
    public const int OrderFloor = 0, OrderDecor = 1, OrderTelegraph = 5, OrderWall = 10,
        OrderEnemy = 20, OrderPlayer = 25, OrderProjectile = 30, OrderFx = 40;
}

// Палітра (узгоджена з ескізами)
public static class Pal
{
    public static readonly Color Bg = Gfx.Hex("#0f151d");
    public static readonly Color Floor = Gfx.Hex("#1a2431");
    public static readonly Color Grid = Gfx.Hex("#223041");
    public static readonly Color Wall = Gfx.Hex("#4a5a6e");
    public static readonly Color Pillar = Gfx.Hex("#c9d2dc");
    public static readonly Color LowWall = Gfx.Hex("#6c7c90");
    public static readonly Color Player = Gfx.Hex("#7aa2ff");
    public static readonly Color Danger = Gfx.Hex("#ff5b52");
    public static readonly Color Risk = Gfx.Hex("#f4b545");
    public static readonly Color Safe = Gfx.Hex("#4fc79a");
    public static readonly Color Grunt = Gfx.Hex("#e8734a");
    public static readonly Color Archer = Gfx.Hex("#b07cf0");
    public static readonly Color Brute = Gfx.Hex("#b8323a");
    public static readonly Color Boss = Gfx.Hex("#e0304a");
    public static readonly Color Text = Gfx.Hex("#e4eaf1");
    public static readonly Color TextSoft = Gfx.Hex("#97a6b7");
}
