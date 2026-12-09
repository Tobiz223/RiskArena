using System;
using System.Collections.Generic;
using UnityEngine;

// Точка входу. Створюється автоматично в будь-якій сцені, тож гра запускається кнопкою Play без налаштувань.
public class GameManager : MonoBehaviour
{
    public enum State { Menu, Playing, Choosing, Paused, GameOver, Victory }

    public static GameManager I { get; private set; }

    public State state = State.Menu;
    public Camera cam;
    public Player player;
    public readonly List<Enemy> enemies = new List<Enemy>();
    public readonly Hazards hazards = new Hazards();
    public RiskSystem risk;
    public RunStats stats = new RunStats();
    public RunMods mods = new RunMods();
    public readonly ModifierSystem modSystem = new ModifierSystem();
    public List<Modifier> offer = new List<Modifier>();
    public Hud hud;
    public Sfx sfx;
    public IInputSource input = new HumanInput();
    public ArenaInfo arena;
    public int arenaIndex;
    public int waveIndex;
    public Boss boss;

    public Transform ArenaRoot => arenaRoot;
    public Transform FxRoot => arenaRoot != null ? arenaRoot : transform;

    Transform runRoot, arenaRoot;
    float nextWaveT, clearedT;
    bool arenaCleared;
    float hitStopT, slowMoT, shake;
    Vector3 camBase;
    public float baseTimeScale = 1f;
    AutoPilot autopilot;

    class Pending { public char type; public Vector2 pos; public float t; public SpriteRenderer marker; }
    readonly List<Pending> pending = new List<Pending>();

    // Склад хвиль: G — Grunt, A — Archer, R — Brute, B — бос
    static readonly string[][] Waves =
    {
        new[] { "GGG", "GGA" },
        new[] { "GGAA", "RGG" },
        new[] { "RAAG", "RRAG" },
        new[] { "B" },
    };
    public int WaveCount => Waves[Mathf.Min(arenaIndex, 3)].Length;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I == null) new GameObject("GameManager").AddComponent<GameManager>();
    }

    void Awake()
    {
        I = this;
        Physics2D.gravity = Vector2.zero;
        Application.targetFrameRate = 120;
        Application.runInBackground = true;
        risk = new RiskSystem(this);

        cam = Camera.main;
        if (cam == null)
        {
            var cgo = new GameObject("Main Camera");
            cgo.tag = "MainCamera";
            cam = cgo.AddComponent<Camera>();
            cgo.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 4.3f;
        cam.backgroundColor = Pal.Bg;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.transform.position = camBase = new Vector3(0, 0.3f, -10);

        sfx = gameObject.AddComponent<Sfx>();
        hud = gameObject.AddComponent<Hud>();

        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autotest") >= 0)
        {
            autopilot = gameObject.AddComponent<AutoPilot>();
            input = autopilot;
        }
        Debug.Log("[Game] boot, autotest=" + (autopilot != null));
    }

    public void StartRun()
    {
        if (runRoot != null) Destroy(runRoot.gameObject);
        runRoot = new GameObject("Run").transform;
        stats = new RunStats();
        mods = new RunMods();
        risk = new RiskSystem(this);
        player = Player.Create(Vector2.zero, runRoot);
        if (autopilot != null) player.god = true;
        LoadArena(0);
        Debug.Log("[Game] run started");
    }

    void LoadArena(int index)
    {
        arenaIndex = index;
        hazards.Clear();
        foreach (var p in pending) if (p.marker) Destroy(p.marker.gameObject);
        pending.Clear();
        enemies.Clear();
        boss = null;
        if (arenaRoot != null) Destroy(arenaRoot.gameObject);
        arenaRoot = new GameObject("Arena " + (index + 1)).transform;
        arenaRoot.SetParent(runRoot, false);
        hazards.SetRoot(arenaRoot);
        arena = Arena.Build(index, arenaRoot);
        player.Teleport(arena.playerStart);
        waveIndex = -1;
        nextWaveT = 1.2f;
        arenaCleared = false;
        state = State.Playing;
        string title = index < 3 ? "Арена " + (index + 1) + " — " + arena.name : "Бос — " + arena.name;
        hud.Banner(title, Pal.Text);
        Debug.Log("[Game] arena " + (index + 1) + " loaded: " + arena.name);
    }

    void Update()
    {
        float udt = Time.unscaledDeltaTime;
        HandleGlobalInput();

        // масштаб часу: пауза / хітстоп / сповільнення
        hitStopT -= udt; slowMoT -= udt;
        float scale = state == State.Playing ? baseTimeScale : 0f;
        if (state == State.Playing && hitStopT > 0f) scale *= 0.05f;
        else if (state == State.Playing && slowMoT > 0f) scale *= 0.35f;
        Time.timeScale = scale;

        if (state == State.Playing) TickPlaying(Time.deltaTime);

        // тремтіння камери
        shake = Mathf.Max(0f, shake - udt * 1.5f);
        cam.transform.position = camBase + (Vector3)(UnityEngine.Random.insideUnitCircle * shake * 0.6f);
    }

    void HandleGlobalInput()
    {
        if (autopilot != null) { autopilot.DriveMenus(this); return; }
        switch (state)
        {
            case State.Menu:
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) { sfx.Play("select"); StartRun(); }
                break;
            case State.Playing:
                if (Input.GetKeyDown(KeyCode.Escape)) state = State.Paused;
                break;
            case State.Paused:
                if (Input.GetKeyDown(KeyCode.Escape)) state = State.Playing;
                if (Input.GetKeyDown(KeyCode.R)) StartRun();
                if (Input.GetKeyDown(KeyCode.M)) ToMenu();
                break;
            case State.Choosing:
                for (int i = 0; i < offer.Count; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) PickModifier(i);
                break;
            case State.GameOver:
            case State.Victory:
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return)) StartRun();
                if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape)) ToMenu();
                break;
        }
    }

    public void ToMenu()
    {
        if (runRoot != null) Destroy(runRoot.gameObject);
        runRoot = null; arenaRoot = null; player = null;
        hazards.Clear(); enemies.Clear(); pending.Clear();
        state = State.Menu;
    }

    void TickPlaying(float dt)
    {
        if (dt <= 0f) return;
        stats.time += dt;
        hazards.Tick(dt, player, risk);
        risk.Tick(dt);

        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var p = pending[i];
            p.t -= dt;
            float k = 1f - Mathf.Clamp01(p.t / Cfg.SpawnTelegraph);
            if (p.marker)
            {
                p.marker.transform.localScale = Vector3.one * Mathf.Lerp(1.4f, 0.6f, k);
                var c = Pal.Danger; c.a = 0.3f + 0.5f * k; p.marker.color = c;
            }
            if (p.t <= 0f)
            {
                if (p.marker) Destroy(p.marker.gameObject);
                pending.RemoveAt(i);
                SpawnNow(p.type, p.pos);
            }
        }

        if (arenaCleared)
        {
            clearedT -= dt;
            if (clearedT <= 0f) OnArenaCleared();
            return;
        }

        if (enemies.Count == 0 && pending.Count == 0)
        {
            if (waveIndex + 1 < WaveCount)
            {
                nextWaveT -= dt;
                if (nextWaveT <= 0f) { waveIndex++; SpawnWave(Waves[arenaIndex][waveIndex]); nextWaveT = 1.0f; }
            }
            else
            {
                arenaCleared = true;
                clearedT = 1.0f;
                if (arenaIndex < 3) hud.Banner("Арену очищено", Pal.Safe);
            }
        }
    }

    void SpawnWave(string def)
    {
        Debug.Log("[Game] wave " + (waveIndex + 1) + "/" + WaveCount + ": " + def);
        if (def == "B") { SpawnEnemyDelayed('B', arena.bossSpawn); hud.Banner("Бос", Pal.Danger); return; }
        hud.Banner("Хвиля " + (waveIndex + 1) + "/" + WaveCount, Pal.TextSoft);
        int start = UnityEngine.Random.Range(0, arena.spawns.Count);
        for (int i = 0; i < def.Length; i++)
        {
            Vector2 sp = arena.spawns[(start + i) % arena.spawns.Count];
            sp += UnityEngine.Random.insideUnitCircle * 0.4f;
            SpawnEnemyDelayed(def[i], sp);
        }
    }

    public void SpawnEnemyDelayed(char type, Vector2 pos)
    {
        var m = Gfx.Make("spawnMarker", Gfx.Ring, Pal.Danger, Gfx.OrderTelegraph, arenaRoot);
        m.transform.position = pos;
        pending.Add(new Pending { type = type, pos = pos, t = Cfg.SpawnTelegraph, marker = m });
        sfx.Play("spawn", 0.5f);
    }

    void SpawnNow(char type, Vector2 pos)
    {
        var go = new GameObject(type.ToString());
        go.transform.SetParent(arenaRoot, false);
        go.transform.position = pos;
        Enemy e;
        switch (type)
        {
            case 'A': e = go.AddComponent<Archer>(); break;
            case 'R': e = go.AddComponent<Brute>(); break;
            case 'B': e = boss = go.AddComponent<Boss>(); break;
            default: e = go.AddComponent<Grunt>(); break;
        }
        enemies.Add(e);
    }

    public void OnEnemyDied(Enemy e)
    {
        enemies.Remove(e);
        stats.kills++;
        if (e == boss) Debug.Log("[Game] boss defeated");
    }

    void OnArenaCleared()
    {
        if (arenaIndex >= 3)
        {
            state = State.Victory;
            sfx.Play("win");
            Debug.Log($"[Game] VICTORY time={stats.TimeText} kills={stats.kills} nearMiss={stats.nearMisses} perfect={stats.perfectDodges} crits={stats.crits}");
            return;
        }
        offer = modSystem.Roll(3);
        state = State.Choosing;
        Debug.Log("[Game] arena cleared, choosing modifier");
    }

    public void PickModifier(int i)
    {
        if (state != State.Choosing || i < 0 || i >= offer.Count) return;
        modSystem.Apply(offer[i], mods, player);
        player.hp = Mathf.Min(player.maxHp, player.hp + Cfg.HealBetweenArenas);
        sfx.Play("select");
        LoadArena(arenaIndex + 1);
    }

    public void OnPlayerDied()
    {
        state = State.GameOver;
        sfx.Play("lose");
        Debug.Log("[Game] player died on arena " + (arenaIndex + 1));
    }

    public void HitStop(float t) { hitStopT = Mathf.Max(hitStopT, t); }
    public void SlowMo(float t) { slowMoT = Mathf.Max(slowMoT, t); }
    public void Shake(float a) { shake = Mathf.Min(0.5f, shake + a); }
}
