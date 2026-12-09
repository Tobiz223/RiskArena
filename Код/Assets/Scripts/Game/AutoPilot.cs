using System.IO;
using UnityEngine;

// Автотест: запуск з аргументом -autotest. Бот проходить увесь забіг (гравець не помирає),
// робить скріншоти, рахує помилки в лозі і закриває гру з кодом 0 при успіху.
public class AutoPilot : MonoBehaviour, IInputSource
{
    float realT, stateT, timeout = 420f;
    GameManager.State lastState = (GameManager.State)(-1);
    int errors;
    string shotDir;
    bool shotArena1, shotArena2, shotBoss, shotChoice, quitting;
    Vector2 lastPos; float stuckCheckT, unstickT; Vector2 unstickDir;

    void Awake()
    {
        Application.logMessageReceived += OnLog;
        shotDir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "autotest");
        Directory.CreateDirectory(shotDir);
        Debug.Log("[AutoTest] screenshots -> " + shotDir);
    }

    void OnDestroy() { Application.logMessageReceived -= OnLog; }

    void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors++;
    }

    void Shot(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, name + ".png"));
        Debug.Log("[AutoTest] screenshot " + name);
    }

    public void DriveMenus(GameManager gm)
    {
        float dt = Time.unscaledDeltaTime;
        realT += dt;
        if (gm.state != lastState) { lastState = gm.state; stateT = 0f; }
        stateT += dt;
        gm.baseTimeScale = 2f;
        if (quitting) return;

        if (realT > timeout) { Finish(gm, 3, "timeout"); return; }

        switch (gm.state)
        {
            case GameManager.State.Menu:
                if (stateT > 1.0f && stateT - dt <= 1.0f) Shot("01_menu");
                if (stateT > 3f) gm.StartRun();
                break;
            case GameManager.State.Playing:
                if (!shotArena1 && gm.arenaIndex == 0 && gm.stats.time > 7f && gm.enemies.Count > 0) { shotArena1 = true; Shot("02_arena1"); }
                if (!shotArena2 && gm.arenaIndex == 1 && gm.hazards.list.Count > 0 && gm.enemies.Count >= 3) { shotArena2 = true; Shot("02b_arena2"); }
                if (!shotBoss && gm.arenaIndex == 3 && gm.boss != null && gm.hazards.list.Count > 0 && stateT > 2.5f) { shotBoss = true; Shot("04_boss"); }
                break;
            case GameManager.State.Choosing:
                if (!shotChoice && stateT > 0.4f) { shotChoice = true; Shot("03_choice"); }
                if (stateT > 0.8f) gm.PickModifier(gm.arenaIndex % 3);
                break;
            case GameManager.State.Victory:
                if (stateT > 0.5f && stateT - dt <= 0.5f) Shot("05_victory");
                if (stateT > 1.5f) Finish(gm, errors == 0 ? 0 : 1, "victory");
                break;
            case GameManager.State.GameOver:
                if (stateT > 0.5f) Finish(gm, 2, "gameover");
                break;
        }
    }

    void Finish(GameManager gm, int code, string why)
    {
        quitting = true;
        var s = gm.stats;
        Debug.Log($"[AutoTest] RESULT={why} code={code} errors={errors} time={s.TimeText} kills={s.kills} nearMiss={s.nearMisses} perfect={s.perfectDodges} crits={s.crits} maxHit={s.maxHit:F0} dmgTaken={s.damageTaken:F0} mods={string.Join(",", gm.mods.taken)}");
        Application.Quit(code);
    }

    public InputState Read(Player p)
    {
        var gm = GameManager.I;
        var s = new InputState();
        Enemy target = null; float best = 1e9f;
        foreach (var e in gm.enemies)
        {
            if (e == null || e.Dead) continue;
            float d = (e.Pos - p.Pos).sqrMagnitude;
            if (d < best) { best = d; target = e; }
        }
        if (target == null) { s.aim = p.Pos + Vector2.up; s.move = (Vector2.zero - p.Pos).sqrMagnitude > 1f ? (-p.Pos).normalized * 0.5f : Vector2.zero; return s; }

        Vector2 to = target.Pos - p.Pos;
        float dist = to.magnitude;
        s.aim = target.Pos;
        s.attack = dist < Cfg.AttackRange * gm.mods.rangeMul + target.radius;

        // рух до цілі з простим «відлипанням» від колон
        Vector2 move = dist > 0.7f ? to / dist : new Vector2(-to.y, to.x).normalized * 0.4f;
        stuckCheckT -= Time.deltaTime; unstickT -= Time.deltaTime;
        if (stuckCheckT <= 0f)
        {
            if ((p.Pos - lastPos).magnitude < 0.15f && dist > 1f) { unstickT = 0.6f; unstickDir = new Vector2(-to.y, to.x).normalized * (Random.value < 0.5f ? 1 : -1); }
            lastPos = p.Pos; stuckCheckT = 0.5f;
        }
        if (unstickT > 0f) move = unstickDir;

        // ухилення: ривок в останню мить перед ударом (перевірка механіки ризику)
        foreach (var h in gm.hazards.list)
        {
            if (h.cancelled || h.t >= h.telegraph) continue;
            float d = h.Distance(p.Pos) - Cfg.PlayerRadius;
            if (d < 0.3f && h.TimeToActive < 0.05f)
            {
                s.dash = true;
                Vector2 away = (p.Pos - h.center); if (away.sqrMagnitude < 0.01f) away = Vector2.right;
                s.move = Random.value < 0.5f ? to.normalized : away.normalized;
                return s;
            }
            if (d < 0f && h.TimeToActive > 0.35f && h.shape == HazardShape.Circle) move = (p.Pos - h.center).normalized;
        }
        foreach (var a in FindObjectsByType<Arrow>())
        {
            Vector2 ap = a.transform.position;
            Vector2 rel = p.Pos - ap;
            Vector2 dir = a.transform.right;
            if (rel.magnitude < 0.9f && Vector2.Dot(rel, dir) > 0f)
            {
                s.dash = true;
                s.move = new Vector2(-dir.y, dir.x);
                return s;
            }
        }
        s.move = move;
        return s;
    }
}
