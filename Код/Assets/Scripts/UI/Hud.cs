using System.Collections.Generic;
using UnityEngine;

// Інтерфейс на IMGUI у піксельному стилі. Віртуальна висота екрана — 720.
// Шрифти: Press Start 2P (заголовки, числа) і Pixelify Sans (текст), обидва OFL.
public class Hud : MonoBehaviour
{
    class FloatText { public Vector2 pos; public string text; public Color color; public int size; public float t; }
    readonly List<FloatText> floats = new List<FloatText>();
    string bannerText; Color bannerColor; float bannerT;

    GUIStyle style;
    Font head, body;
    float scale, vw;
    const float VH = 720f;

    // кольори інтерфейсу
    static readonly Color PanelBg = new Color(0.075f, 0.1f, 0.135f, 0.94f);
    static readonly Color Edge = Gfx.Hex("#05080c");
    static readonly Color Rim = Gfx.Hex("#3b4b60");
    static readonly Color RimHi = Gfx.Hex("#56698a");
    static readonly Color Gold = Gfx.Hex("#f4b545");
    static readonly Color Shadow = new Color(0.02f, 0.03f, 0.05f, 1f);

    public void Float(Vector2 worldPos, string text, Color c, int size)
    {
        floats.Add(new FloatText { pos = worldPos, text = text, color = c, size = size, t = 0.9f });
    }

    public void Banner(string text, Color c) { bannerText = text; bannerColor = c; bannerT = 1.8f; }

    void Awake()
    {
        head = Resources.Load<Font>("Fonts/PressStart2P");
        body = Resources.Load<Font>("Fonts/PixelifySans");
        if (head == null || body == null) Debug.LogWarning("[Hud] fonts missing, using default");
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bannerT -= dt;
        for (int i = floats.Count - 1; i >= 0; i--)
        {
            floats[i].t -= dt;
            floats[i].pos += Vector2.up * dt * 0.6f;
            if (floats[i].t <= 0f) floats.RemoveAt(i);
        }
    }

    void OnGUI()
    {
        var gm = GameManager.I;
        if (gm == null) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = true, clipping = TextClipping.Overflow };
        scale = Screen.height / VH;
        vw = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));

        switch (gm.state)
        {
            case GameManager.State.Menu: DrawMenu(); break;
            case GameManager.State.Playing: DrawPlaying(gm); break;
            case GameManager.State.Paused: DrawPlaying(gm); DrawPause(); break;
            case GameManager.State.Choosing: DrawPlaying(gm); DrawChoice(gm); break;
            case GameManager.State.GameOver: DrawPlaying(gm); DrawEnd(gm, false); break;
            case GameManager.State.Victory: DrawPlaying(gm); DrawEnd(gm, true); break;
        }
    }

    // ================= примітиви =================
    void Fill(float x, float y, float w, float h, Color c)
    {
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, 0);
    }

    // Піксельна панель: темний контур, світла рамка, заливка, опційна смуга акценту зверху.
    void Panel(float x, float y, float w, float h, Color? accent = null)
    {
        Fill(x - 2, y - 2, w + 4, h + 4, Edge);
        Fill(x, y, w, h, Rim);
        Fill(x + 2, y + 2, w - 4, h - 4, PanelBg);
        Fill(x + 2, y + 2, w - 4, 2, RimHi * new Color(1, 1, 1, 0.5f));
        if (accent.HasValue) Fill(x + 2, y + 2, w - 4, 4, accent.Value);
    }

    float TextW(string s, int size, bool isHead)
    {
        style.font = isHead ? head : body; style.fontSize = size; style.wordWrap = false;
        return style.CalcSize(new GUIContent(s)).x;
    }

    void Text(float x, float y, float w, float h, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft, bool isHead = false, bool wrap = true)
    {
        style.font = isHead ? head : body;
        style.fontSize = size;
        style.alignment = a;
        style.wordWrap = wrap;
        float off = isHead ? Mathf.Max(2f, size / 8f) : 2f;
        style.normal.textColor = new Color(Shadow.r, Shadow.g, Shadow.b, c.a);
        GUI.Label(new Rect(x + off, y + off, w, h), s, style);
        style.normal.textColor = c;
        GUI.Label(new Rect(x, y, w, h), s, style);
    }

    void Icon(string art, float x, float y, float size, Color? tint = null)
    {
        var s = Gfx.Art(art);
        if (s == null) return;
        var prev = GUI.color;
        GUI.color = tint ?? Color.white;
        GUI.DrawTexture(new Rect(x, y, size, size), s.texture, ScaleMode.ScaleToFit, true);
        GUI.color = prev;
    }

    // Смуга з «пікселізованим» відблиском і поділками.
    void Bar(float x, float y, float w, float h, float k, Color c, float segment = 0f, float segMax = 0f)
    {
        Fill(x - 2, y - 2, w + 4, h + 4, Edge);
        Fill(x, y, w, h, new Color(0.04f, 0.05f, 0.07f, 1f));
        float fw = Mathf.Round(w * Mathf.Clamp01(k));
        if (fw > 0)
        {
            Fill(x, y, fw, h, c);
            Fill(x, y, fw, Mathf.Max(2, Mathf.Round(h * 0.3f)), Color.Lerp(c, Color.white, 0.35f));
            Fill(x, y + h - 2, fw, 2, Color.Lerp(c, Color.black, 0.35f));
        }
        if (segment > 0f && segMax > 0f)
            for (float v = segment; v < segMax - 0.01f; v += segment)
                Fill(x + Mathf.Round(w * v / segMax) - 1, y, 2, h, Edge);
    }

    // Клавіша-підказка. Повертає ширину.
    float Key(float x, float y, string label, int size = 10)
    {
        float tw = TextW(label, size, true);
        float w = Mathf.Max(28, tw + 16), h = size + 16;
        Fill(x - 2, y - 2, w + 4, h + 6, Edge);
        Fill(x, y + 2, w, h, Gfx.Hex("#2a3546"));
        Fill(x, y, w, h, Gfx.Hex("#cfd8e3"));
        Fill(x + 2, y + 2, w - 4, h - 4, Gfx.Hex("#e9eef4"));
        style.font = head; style.fontSize = size; style.alignment = TextAnchor.MiddleCenter; style.wordWrap = false;
        style.normal.textColor = Gfx.Hex("#1a2230");
        GUI.Label(new Rect(x, y + 1, w, h), label, style);
        return w;
    }

    float KeyRow(float x, float y, string[] keys, string action, Color? textColor = null)
    {
        float cx = x;
        for (int i = 0; i < keys.Length; i++)
        {
            cx += Key(cx, y, keys[i]) + 6;
        }
        Text(cx + 6, y, 400, 28, action, 19, textColor ?? Pal.Text, TextAnchor.MiddleLeft, false, false);
        return cx + 6 + TextW(action, 19, false) - x;
    }

    void Dim(float a = 0.7f) { Fill(0, 0, vw, VH, new Color(Pal.Bg.r, Pal.Bg.g, Pal.Bg.b, a)); }

    void TiledBg(string art, float tile, Color tint)
    {
        var s = Gfx.Art(art);
        if (s == null) { Fill(0, 0, vw, VH, Pal.Bg); return; }
        var prev = GUI.color; GUI.color = tint;
        GUI.DrawTextureWithTexCoords(new Rect(0, 0, vw, VH), s.texture, new Rect(0, 0, vw / tile, VH / tile));
        GUI.color = prev;
    }

    // ================= екрани =================
    void DrawMenu()
    {
        TiledBg("floor", 64, new Color(0.35f, 0.32f, 0.36f));
        Fill(0, 0, vw, VH, new Color(Pal.Bg.r, Pal.Bg.g, Pal.Bg.b, 0.55f));
        float cx = vw / 2;

        // заголовок
        Text(0, 70, vw, 60, "КРИТИЧНИЙ", 40, Pal.Text, TextAnchor.MiddleCenter, true);
        Text(0, 128, vw, 70, "РИЗИК", 56, Gold, TextAnchor.MiddleCenter, true);
        Text(0, 200, vw, 30, "Ухиляйся впритул до удару і бий у відповідь сильніше", 20, Pal.TextSoft, TextAnchor.MiddleCenter);

        // персонажі: герой проти ворогів
        float bob = Mathf.Sin(Time.unscaledTime * 3f) * 3f;
        Icon("knight", cx - 230, 244 + bob, 72);
        Text(cx - 150, 262, 60, 40, "VS", 16, Pal.Danger, TextAnchor.MiddleCenter, true);
        string[] foes = { "bandit", "hooded", "cyclops" };
        for (int i = 0; i < foes.Length; i++) Icon(foes[i], cx - 80 + i * 64, 256 - (i == 1 ? bob : -bob), 56);
        Icon("demon", cx + 120, 236 + bob, 88);

        // керування
        Panel(cx - 300, 350, 600, 200);
        Text(cx - 280, 362, 300, 20, "КЕРУВАННЯ", 10, Gold, TextAnchor.UpperLeft, true);
        float y = 392;
        KeyRow(cx - 280, y, new[] { "W", "A", "S", "D" }, "рух"); y += 38;
        KeyRow(cx - 280, y, new[] { "ЛКМ", "J" }, "удар у бік курсора"); y += 38;
        KeyRow(cx - 280, y, new[] { "ПРОБІЛ", "ПКМ" }, "ривок — 0.2 с невразливості"); y += 38;
        KeyRow(cx - 280, y, new[] { "ESC" }, "пауза");
        Text(cx + 40, 392, 240, 150,
            "Ривок крізь червону зону в момент удару — ІДЕАЛЬНО.\nРизик заряджає наступний удар до ×2.5.\nМенше HP — більша шкода.",
            17, Pal.TextSoft);

        float blink = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
        float kw = TextW("ENTER", 12, true) + 16;
        float total = kw + 12 + TextW("ПОЧАТИ ЗАБІГ", 16, true);
        float sx = cx - total / 2;
        Key(sx, 580, "ENTER", 12);
        Text(sx + kw + 12, 580, 400, 30, "ПОЧАТИ ЗАБІГ", 16, new Color(Gold.r, Gold.g, Gold.b, blink), TextAnchor.MiddleLeft, true, false);

        Text(0, VH - 34, vw, 24, "Графіка: Kenney Tiny Dungeon (CC0) · Шрифти: Press Start 2P, Pixelify Sans (OFL)", 14, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleCenter);
    }

    void DrawPlaying(GameManager gm)
    {
        var p = gm.player;
        if (p != null)
        {
            // ---- ліва панель: HP / витривалість / ризик ----
            Panel(14, 12, 372, 112);
            Icon("icon_potion_red", 22, 18, 30);
            Bar(58, 24, 230, 18, p.hp / p.maxHp, Pal.Danger, 10f, p.maxHp);
            Text(296, 22, 84, 22, Mathf.CeilToInt(p.hp) + "/" + Mathf.RoundToInt(p.maxHp), 10, Pal.Text, TextAnchor.MiddleLeft, true, false);

            Icon("icon_potion_green", 22, 50, 26);
            bool canDash = p.stamina >= p.DashCost;
            Bar(58, 56, 230, 10, p.stamina / Cfg.StaminaMax, canDash ? Pal.Safe : Gfx.Hex("#5b6b5f"), p.DashCost, Cfg.StaminaMax);
            int dashes = Mathf.FloorToInt(p.stamina / p.DashCost);
            Text(296, 50, 84, 22, "ривків " + dashes, 15, canDash ? Pal.Safe : Pal.TextSoft, TextAnchor.MiddleLeft, false, false);

            float mult = gm.risk.Multiplier(p);
            bool ready = mult >= Cfg.CritThreshold;
            Icon("icon_coin", 22, 80, 28);
            float rk = gm.risk.risk / Cfg.RiskMax;
            Bar(58, 88, 190, 14, rk, Color.Lerp(Gold, Pal.Danger, rk));
            // бейдж множника
            float pulse = ready ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f) : 0f;
            Color badge = ready ? Color.Lerp(Gold, Pal.Danger, pulse) : Rim;
            Fill(258, 78, 120, 36, Edge);
            Fill(260, 80, 116, 32, badge);
            Fill(262, 82, 112, 28, PanelBg);
            Text(260, 80, 116, 32, "×" + mult.ToString("0.00"), 14, ready ? Gold : Pal.Text, TextAnchor.MiddleCenter, true, false);

            float ly = 132;
            if (ready) { Text(16, ly, 400, 22, "КРИТ ГОТОВИЙ", 10, Color.Lerp(Gold, Color.white, pulse), TextAnchor.UpperLeft, true); ly += 20; }
            float low = gm.risk.LowHpPart(p);
            if (low > 1.05f) Text(16, ly, 400, 22, "Низьке HP: +" + Mathf.RoundToInt((low - 1f) * 100f) + "% шкоди", 16, Pal.Danger);
        }

        // ---- центр: арена і хвилі ----
        if (gm.arena != null)
        {
            float w = 320, x = vw / 2 - w / 2;
            Panel(x, 12, w, 52, gm.arenaIndex >= 3 ? Pal.Danger : (Color?)null);
            string top = gm.arenaIndex < 3 ? "АРЕНА " + (gm.arenaIndex + 1) + "/3" : "БОС";
            Text(x + 14, 22, 200, 16, top, 10, gm.arenaIndex < 3 ? Gold : Pal.Danger, TextAnchor.UpperLeft, true, false);
            Text(x + 14, 38, 220, 22, gm.arena.name, 19, Pal.Text, TextAnchor.UpperLeft, false, false);
            if (gm.arenaIndex < 3)
            {
                int n = gm.WaveCount;
                for (int i = 0; i < n; i++)
                {
                    float dx = x + w - 20 - (n - i) * 22;
                    bool done = i < gm.waveIndex || (i == gm.waveIndex && gm.enemies.Count == 0);
                    bool cur = i == gm.waveIndex && !done;
                    Fill(dx, 30, 16, 16, Edge);
                    Fill(dx + 2, 32, 12, 12, done ? Pal.Safe : cur ? Gold : Rim);
                }
            }
        }

        // ---- праворуч: час і лічильники ----
        {
            float w = 210, x = vw - w - 14;
            Panel(x, 12, w, 52);
            Text(x + 12, 20, 100, 20, gm.stats.TimeText, 14, Pal.Text, TextAnchor.UpperLeft, true, false);
            Icon("sword", x + 12, 40, 20);
            Text(x + 34, 40, 60, 20, gm.stats.kills.ToString(), 17, Pal.Text, TextAnchor.MiddleLeft, false, false);
            Icon("icon_coin", x + 96, 40, 20);
            Text(x + 118, 40, 90, 20, gm.stats.nearMisses + " впритул", 17, Pal.Text, TextAnchor.MiddleLeft, false, false);
        }

        // ---- бос ----
        if (gm.boss != null && !gm.boss.Dead)
        {
            float w = Mathf.Min(640, vw - 80), x = vw / 2 - w / 2, y = VH - 70;
            Panel(x, y, w, 56, Pal.Danger);
            Icon("demon", x + 10, y + 8, 40);
            Text(x + 60, y + 10, w - 80, 16, "ВАРТОВИЙ КІЛЬЦЯ", 10, Pal.Danger, TextAnchor.UpperLeft, true, false);
            Bar(x + 60, y + 30, w - 76, 14, gm.boss.hp / gm.boss.maxHp, Pal.Boss);
            Fill(x + 60 + (w - 76) * 0.5f - 1, y + 26, 2, 22, Pal.Text);   // поріг другої фази
        }

        // ---- спливаючі написи ----
        foreach (var f in floats)
        {
            Vector3 sp = gm.cam.WorldToScreenPoint(f.pos);
            float x = sp.x / scale, y = (Screen.height - sp.y) / scale;
            var c = f.color; c.a = Mathf.Clamp01(f.t / 0.4f);
            bool big = f.size >= 24;
            Text(x - 200, y - 20, 400, 40, f.text, big ? 14 : f.size, c, TextAnchor.MiddleCenter, big, false);
        }

        // ---- банер ----
        if (bannerT > 0f && bannerText != null)
        {
            float a = Mathf.Clamp01(bannerT / 0.5f);
            float by = VH * 0.3f;
            Fill(0, by - 6, vw, 64, new Color(0, 0, 0, 0.45f * a));
            Fill(0, by - 6, vw, 2, new Color(bannerColor.r, bannerColor.g, bannerColor.b, 0.6f * a));
            Fill(0, by + 56, vw, 2, new Color(bannerColor.r, bannerColor.g, bannerColor.b, 0.6f * a));
            var c = bannerColor; c.a = a;
            Text(0, by, vw, 52, bannerText.ToUpper(), 24, c, TextAnchor.MiddleCenter, true, false);
        }
    }

    void DrawPause()
    {
        Dim(0.72f);
        float w = 420, h = 230, x = vw / 2 - w / 2, y = 220;
        Panel(x, y, w, h, Gold);
        Text(x, y + 26, w, 40, "ПАУЗА", 28, Pal.Text, TextAnchor.MiddleCenter, true);
        float ky = y + 92;
        KeyRow(x + 70, ky, new[] { "ESC" }, "продовжити"); ky += 40;
        KeyRow(x + 70, ky, new[] { "R" }, "новий забіг"); ky += 40;
        KeyRow(x + 70, ky, new[] { "M" }, "головне меню");
    }

    void DrawChoice(GameManager gm)
    {
        Dim(0.82f);
        Text(0, 96, vw, 40, "ОБЕРІТЬ ДАР", 28, Gold, TextAnchor.MiddleCenter, true);
        Text(0, 140, vw, 26, "Арену очищено · +" + Cfg.HealBetweenArenas + " HP після вибору", 18, Pal.Safe, TextAnchor.MiddleCenter);
        float cw = 280, ch = 270, gap = 28, total = gm.offer.Count * cw + (gm.offer.Count - 1) * gap;
        float x0 = vw / 2 - total / 2;
        for (int i = 0; i < gm.offer.Count; i++)
        {
            var m = gm.offer[i];
            float x = x0 + i * (cw + gap), y = 196;
            var r = new Rect(x, y, cw, ch);
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover) y -= 6;
            Panel(x, y, cw, ch, hover ? Gold : Rim);
            Key(x + 14, y + 16, (i + 1).ToString(), 12);
            Fill(x + cw / 2 - 44, y + 34, 88, 88, new Color(0, 0, 0, 0.3f));
            Icon(string.IsNullOrEmpty(m.icon) ? "icon_coin" : m.icon, x + cw / 2 - 36, y + 42, 72);
            Text(x + 12, y + 136, cw - 24, 24, m.name.ToUpper(), 11, hover ? Gold : Pal.Text, TextAnchor.UpperCenter, true);
            Text(x + 20, y + 170, cw - 40, 90, m.desc, 18, Pal.TextSoft, TextAnchor.UpperCenter);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) gm.PickModifier(i);
        }
        Text(0, 500, vw, 26, "клавіші 1–3 або клік мишею", 17, Pal.TextSoft, TextAnchor.MiddleCenter);
        if (gm.mods.taken.Count > 0)
            Text(0, 530, vw, 26, "Уже маєте: " + string.Join(", ", gm.mods.taken), 16, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleCenter);
    }

    void DrawEnd(GameManager gm, bool win)
    {
        Dim(0.84f);
        float w = 520, h = 400, x = vw / 2 - w / 2, y = 120;
        Color acc = win ? Pal.Safe : Pal.Danger;
        Panel(x, y, w, h, acc);
        Icon(win ? "knight" : "demon", x + w / 2 - 28, y - 46, 56);
        Text(x, y + 24, w, 50, win ? "ПЕРЕМОГА" : "ЗАГИНУВ", 32, acc, TextAnchor.MiddleCenter, true);
        string sub = win ? "Вартового Кільця переможено" :
            (gm.arenaIndex < 3 ? "Арена " + (gm.arenaIndex + 1) + ", хвиля " + (gm.waveIndex + 1) : "Бій з босом");
        Text(x, y + 76, w, 26, sub, 18, Pal.TextSoft, TextAnchor.MiddleCenter);

        var s = gm.stats;
        string[,] rows =
        {
            { "Час", s.TimeText },
            { "Вбито", s.kills.ToString() },
            { "Ухилень впритул", s.nearMisses + "  (" + s.perfectDodges + " ідеал.)" },
            { "Критичних ударів", s.crits.ToString() },
            { "Найсильніший удар", Mathf.RoundToInt(s.maxHit).ToString() },
            { "Отримано шкоди", Mathf.RoundToInt(s.damageTaken).ToString() },
        };
        float ry = y + 118;
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            if (i % 2 == 0) Fill(x + 24, ry - 2, w - 48, 30, new Color(1, 1, 1, 0.04f));
            Text(x + 36, ry, 260, 26, rows[i, 0], 19, Pal.TextSoft, TextAnchor.MiddleLeft, false, false);
            Text(x + w - 236, ry, 200, 26, rows[i, 1], 11, Pal.Text, TextAnchor.MiddleRight, true, false);
            ry += 32;
        }
        float kx = x + 40, ky = y + h - 52;
        float used = KeyRow(kx, ky, new[] { "R" }, "новий забіг");
        KeyRow(kx + used + 40, ky, new[] { "M" }, "меню");
    }
}
