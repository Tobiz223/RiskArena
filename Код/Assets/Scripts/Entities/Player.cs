using System.Collections.Generic;
using UnityEngine;

public struct InputState
{
    public Vector2 move;
    public Vector2 aim;     // точка у світі
    public bool attack;
    public bool dash;
}

public interface IInputSource { InputState Read(Player p); }

public class HumanInput : IInputSource
{
    public InputState Read(Player p)
    {
        var s = new InputState();
        Vector2 m = Vector2.zero;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) m.x -= 1;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) m.x += 1;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) m.y -= 1;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) m.y += 1;
        s.move = m.sqrMagnitude > 1f ? m.normalized : m;
        var cam = GameManager.I.cam;
        s.aim = cam.ScreenToWorldPoint(Input.mousePosition);
        s.attack = Input.GetMouseButton(0) || Input.GetKey(KeyCode.J);
        s.dash = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift) ||
                 Input.GetKeyDown(KeyCode.RightShift) || Input.GetMouseButtonDown(1);
        return s;
    }
}

public class Player : MonoBehaviour
{
    public float hp, maxHp, stamina;
    public bool Dead { get; private set; }
    public bool god;     // лише для автотесту: HP не падає нижче 1

    Rigidbody2D rb;
    SpriteRenderer body, nose, swing;
    Vector2 facing = Vector2.up;
    float attackCd, attackActiveT, swingAngle, swingMult;
    bool swingConsumed;
    readonly HashSet<Enemy> hitThisSwing = new HashSet<Enemy>();

    float dashT, dashIFrameT, sinceDash = 99f, hurtT, regenDelayT, ghostT, tiredT;
    Vector2 dashDir;
    float dashBuffer, attackBuffer;

    public Vector2 Pos => rb.position;
    public Vector2 Facing => facing;
    public bool Dashing => dashT > 0f;
    public bool DashInvuln => dashIFrameT > 0f;
    public bool RecentlyDashed => sinceDash < Cfg.GrazeDashWindow;
    public float DashCost => Mathf.Max(5f, Cfg.DashCost + GameManager.I.mods.dashCostDelta);
    float Range => Cfg.AttackRange * GameManager.I.mods.rangeMul;

    public static Player Create(Vector2 pos, Transform parent)
    {
        var go = new GameObject("Player");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var p = go.AddComponent<Player>();
        p.Init();
        return p;
    }

    void Init()
    {
        maxHp = hp = Cfg.PlayerHP;
        stamina = Cfg.StaminaMax;
        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.mass = 1f;
        var col = gameObject.AddComponent<CircleCollider2D>();
        col.radius = Cfg.PlayerRadius;

        var baseEl = Gfx.Make("base", Gfx.Circle, new Color(Pal.Player.r, Pal.Player.g, Pal.Player.b, 0.5f), Gfx.OrderPlayer - 2, transform);
        baseEl.transform.localPosition = new Vector3(0, -Cfg.PlayerRadius * 0.55f, 0);
        baseEl.transform.localScale = new Vector3(Cfg.PlayerRadius * 2.4f, Cfg.PlayerRadius * 1.0f, 1);
        body = Gfx.Make("body", Gfx.Art("knight"), Color.white, Gfx.OrderPlayer, transform);
        body.transform.localScale = Vector3.one * Cfg.PlayerRadius * 3f;
        nose = Gfx.Make("sword", Gfx.Art("sword"), Color.white, Gfx.OrderPlayer + 1, transform);
        nose.transform.localScale = Vector3.one * 0.5f;
        swing = Gfx.Make("swing", Gfx.Sector(Cfg.AttackArcDeg), new Color(1, 1, 1, 0), Gfx.OrderPlayer - 1, transform);
    }

    public void Teleport(Vector2 pos)
    {
        rb.position = pos;
        transform.position = pos;
        rb.linearVelocity = Vector2.zero;
        dashT = 0f; attackActiveT = 0f;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (Dead || gm.state != GameManager.State.Playing) { if (rb) rb.linearVelocity = Vector2.zero; return; }
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        InputState inp = gm.input.Read(this);
        Vector2 toAim = inp.aim - Pos;
        if (toAim.sqrMagnitude > 0.0004f) facing = toAim.normalized;

        // таймери
        attackCd -= dt; dashT -= dt; dashIFrameT -= dt; sinceDash += dt; hurtT -= dt; regenDelayT -= dt; tiredT -= dt;
        dashBuffer -= dt; attackBuffer -= dt;
        if (inp.dash) dashBuffer = 0.12f;
        if (inp.attack) attackBuffer = 0.1f;

        // витривалість
        if (regenDelayT <= 0f) stamina = Mathf.Min(Cfg.StaminaMax, stamina + Cfg.StaminaRegen * dt);

        // ривок
        if (dashBuffer > 0f && !Dashing)
        {
            if (stamina >= DashCost)
            {
                dashBuffer = 0f;
                dashDir = inp.move.sqrMagnitude > 0.01f ? inp.move.normalized : facing;
                dashT = Cfg.DashTime;
                dashIFrameT = Cfg.DashIFrames;
                sinceDash = 0f;
                stamina -= DashCost;
                regenDelayT = Cfg.StaminaRegenDelay;
                gm.stats.dashes++;
                gm.sfx.Play("dash", 0.8f);
            }
            else if (tiredT <= 0f && inp.dash)
            {
                tiredT = 0.4f;
                gm.sfx.Play("tired");
                gm.hud.Float(Pos + Vector2.up * 0.4f, "немає сил", Pal.TextSoft, 16);
            }
        }

        // удар
        if (attackBuffer > 0f && attackCd <= 0f && !Dashing)
        {
            attackBuffer = 0f;
            attackCd = Cfg.AttackCooldown;
            attackActiveT = Cfg.AttackActive;
            swingAngle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
            swingMult = gm.risk.Multiplier(this);
            swingConsumed = false;
            hitThisSwing.Clear();
            gm.sfx.Play("swing", 0.6f);
        }
        if (attackActiveT > 0f)
        {
            attackActiveT -= dt;
            CheckSwingHits(gm);
        }

        // рух
        if (Dashing) rb.linearVelocity = dashDir * (Cfg.DashDistance / Cfg.DashTime);
        else rb.linearVelocity = inp.move * Cfg.PlayerSpeed;

        // візуал
        float ang = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
        // меч: у спокої трохи збоку від прицілу, під час удару проходить дугою через весь сектор
        float swingK = 1f - Mathf.Clamp01((attackCd - (Cfg.AttackCooldown - 0.12f)) / 0.12f); // 0→1 за 0.12 с
        float swordAng = attackCd > Cfg.AttackCooldown - 0.12f
            ? swingAngle + Mathf.Lerp(Cfg.AttackArcDeg * 0.5f, -Cfg.AttackArcDeg * 0.5f, swingK)
            : ang + 35f;
        Vector2 sd = new Vector2(Mathf.Cos(swordAng * Mathf.Deg2Rad), Mathf.Sin(swordAng * Mathf.Deg2Rad));
        nose.transform.localPosition = sd * (Cfg.PlayerRadius + 0.14f);
        nose.transform.localRotation = Quaternion.Euler(0, 0, swordAng - 90f);   // спрайт меча дивиться вгору
        nose.sortingOrder = sd.y > 0.3f ? Gfx.OrderPlayer - 1 : Gfx.OrderPlayer + 1;
        if (Mathf.Abs(facing.x) > 0.1f) body.flipX = facing.x < 0f;
        bool blink = hurtT > 0f && Mathf.Repeat(hurtT, 0.1f) < 0.05f;
        Color bc = DashInvuln ? new Color(0.6f, 0.8f, 1f, 0.75f) : Color.white;
        if (blink) bc.a = 0.25f;
        body.color = bc;
        float bob = rb.linearVelocity.sqrMagnitude > 0.05f && !Dashing ? Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.04f : 0f;
        body.transform.localPosition = new Vector3(0, bob, 0);

        float swingA = Mathf.Clamp01((attackCd - (Cfg.AttackCooldown - 0.16f)) / 0.16f);
        Color sc = swingMult >= Cfg.CritThreshold ? Pal.Risk : Color.white;
        sc.a = 0.45f * swingA;
        swing.color = sc;
        swing.transform.localScale = Vector3.one * Range;
        swing.transform.rotation = Quaternion.Euler(0, 0, swingAngle);

        if (Dashing)
        {
            ghostT -= dt;
            if (ghostT <= 0f) { ghostT = 0.03f; Fx.Ghost(Pos, Cfg.PlayerRadius * 2f, new Color(0.6f, 0.75f, 1f, 0.45f), gm.FxRoot); }
        }
    }

    void CheckSwingHits(GameManager gm)
    {
        foreach (var e in gm.enemies.ToArray())
        {
            if (e == null || e.Dead || hitThisSwing.Contains(e)) continue;
            Vector2 v = e.Pos - Pos;
            float d = v.magnitude;
            if (d > Range + e.radius) continue;
            float da = Mathf.Abs(Mathf.DeltaAngle(swingAngle, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg));
            if (da > Cfg.AttackArcDeg * 0.5f && d > e.radius + Cfg.PlayerRadius + 0.05f) continue;
            hitThisSwing.Add(e);
            bool crit = swingMult >= Cfg.CritThreshold;
            float dmg = Cfg.AttackDamage * gm.mods.damageMul * swingMult;
            if (!swingConsumed) { swingConsumed = true; gm.risk.Consume(); }
            e.TakeHit(dmg, (d > 0.001f ? v / d : facing) * Cfg.AttackKnockback * (crit ? 2.5f : 1f), crit);
            if (dmg > gm.stats.maxHit) gm.stats.maxHit = dmg;
            if (crit)
            {
                gm.stats.crits++;
                gm.sfx.Play("crit");
                gm.HitStop(0.07f);
                gm.Shake(0.18f);
                gm.hud.Float(e.Pos + Vector2.up * 0.5f, "КРИТ ×" + swingMult.ToString("0.0") + "  " + Mathf.RoundToInt(dmg), Pal.Risk, 28);
                if (gm.mods.critHeal > 0f) { hp = Mathf.Min(maxHp, hp + gm.mods.critHeal); gm.hud.Float(Pos + Vector2.up * 0.4f, "+" + gm.mods.critHeal + " HP", Pal.Safe, 18); }
                Debug.Log($"[Combat] CRIT x{swingMult:F2} dmg={dmg:F0} on {e.GetType().Name}");
            }
            else
            {
                gm.sfx.Play("hit");
                gm.Shake(0.04f);
                gm.hud.Float(e.Pos + Vector2.up * 0.45f, Mathf.RoundToInt(dmg).ToString(), Pal.Text, 18);
            }
        }
    }

    public void TakeDamage(float dmg, Vector2 fromDir)
    {
        var gm = GameManager.I;
        if (Dead || hurtT > 0f || DashInvuln) return;
        hp -= dmg;
        hurtT = Cfg.HurtIFrames;
        gm.stats.damageTaken += dmg;
        gm.stats.hitsTaken++;
        gm.sfx.Play("hurt");
        gm.Shake(0.22f);
        gm.hud.Float(Pos + Vector2.up * 0.45f, "-" + Mathf.RoundToInt(dmg), Pal.Danger, 22);
        Fx.Burst(Pos, Pal.Danger, 8, 3f, 0.08f, gm.FxRoot);
        if (hp <= 0f)
        {
            if (god) { hp = 1f; return; }
            hp = 0f;
            Dead = true;
            rb.linearVelocity = Vector2.zero;
            body.color = new Color(1, 1, 1, 0.25f);
            Fx.Burst(Pos, Pal.Player, 20, 4f, 0.1f, gm.FxRoot);
            gm.OnPlayerDied();
        }
    }
}
