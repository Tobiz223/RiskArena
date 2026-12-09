using System.Collections.Generic;
using UnityEngine;

// Бос: цикл з трьох атак (потрійний удар по землі, віяло стріл, ривок).
// Друга фаза (<50% HP): телеграфи коротші, один раз кличе підмогу.
public class Boss : Enemy
{
    enum S { Walk, Slams, Fan, ChargeWindup, Charging, Recover }
    S state = S.Walk;
    float t;
    int attackIndex, slamsLeft;
    bool phase2, summoned;
    Vector2 chargeDir;
    readonly List<SpriteRenderer> fanLines = new List<SpriteRenderer>();
    readonly List<float> fanAngles = new List<float>();
    SpriteRenderer crown;

    float Tele => phase2 ? Cfg.BossPhase2Telegraph : 1f;

    void Awake()
    {
        Setup(Cfg.BossHP, Cfg.BossSpeed, Cfg.BossRadius, Pal.Boss, 20f, 0.95f, "demon", 1.4f);
        crown = Gfx.Make("crown", Gfx.Ring, Pal.Risk, Gfx.OrderEnemy - 2, transform);
        crown.transform.localScale = Vector3.one * radius * 2.3f;
        t = 1.2f;
    }

    protected override Vector2 Think(float dt)
    {
        t -= dt;
        Vector2 tp = ToPlayer;
        if (!phase2 && hp < maxHp * 0.5f)
        {
            phase2 = true;
            gm.hud.Banner("Бос лютує!", Pal.Danger);
            crown.color = Pal.Danger;
        }
        if (phase2 && !summoned && state == S.Walk)
        {
            summoned = true;
            gm.SpawnEnemyDelayed('G', new Vector2(-2.4f, 1.2f));
            gm.SpawnEnemyDelayed('G', new Vector2(2.4f, 1.2f));
        }

        switch (state)
        {
            case S.Walk:
                windupGlow = 0f;
                look = tp.normalized;
                if (t <= 0f) StartNextAttack();
                return DistToPlayer > 2f ? Toward(P.Pos, speed) : Vector2.zero;

            case S.Slams:
                windupGlow = 0.6f;
                if (t <= 0f && slamsLeft > 0)
                {
                    slamsLeft--;
                    gm.hazards.Circle(P.Pos, Cfg.BossSlamRadius, Cfg.BossSlamTelegraph * Tele, 0.15f, Cfg.BossSlamDamage, this);
                    t = 0.45f * Tele;
                }
                else if (t <= 0f && slamsLeft == 0)
                {
                    state = S.Recover; t = Cfg.BossSlamTelegraph * Tele + 0.6f;
                }
                return Vector2.zero;

            case S.Fan:
            {
                windupGlow = 1f;
                float total = Cfg.BossFanTelegraph * Tele;
                bool locked = t < total * 0.35f;
                float baseA = Angle(tp);
                for (int i = 0; i < fanLines.Count; i++)
                {
                    if (!locked) fanAngles[i] = Mathf.MoveTowardsAngle(fanAngles[i], baseA + (i - 2) * 12f, 200f * dt);
                    float a = fanAngles[i];
                    Vector2 d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                    float len = Arena.RayToWall(Pos, d, 9f);
                    var ln = fanLines[i];
                    ln.transform.position = Pos + d * len * 0.5f;
                    ln.transform.rotation = Quaternion.Euler(0, 0, a);
                    ln.transform.localScale = new Vector3(len, locked ? 0.06f : 0.025f, 1);
                    var c = locked ? Pal.Danger : Pal.Risk; c.a = locked ? 0.8f : 0.3f; ln.color = c;
                }
                if (t <= 0f)
                {
                    for (int i = 0; i < fanAngles.Count; i++)
                    {
                        float a = fanAngles[i];
                        Vector2 d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                        Arrow.Fire(Pos + d * (radius + 0.1f), d * Cfg.BossArrowSpeed, Cfg.ArrowDamage);
                    }
                    gm.sfx.Play("shoot");
                    ClearFan();
                    state = S.Recover; t = 0.9f;
                }
                return Vector2.zero;
            }

            case S.ChargeWindup:
                windupGlow = 1f;
                if (t <= 0f)
                {
                    state = S.Charging;
                    t = chargeLen / Cfg.BossChargeSpeed;
                }
                return Vector2.zero;

            case S.Charging:
                windupGlow = 0f;
                if (t <= 0f)
                {
                    gm.Shake(0.2f); gm.sfx.Play("slam");
                    state = S.Recover; t = 1.3f;   // довге вікно для контратаки
                    return Vector2.zero;
                }
                return chargeDir * Cfg.BossChargeSpeed;

            default:
                windupGlow = 0f;
                if (t <= 0f) { state = S.Walk; t = phase2 ? 0.5f : 0.9f; }
                return Vector2.zero;
        }
    }

    float chargeLen;

    void StartNextAttack()
    {
        int a = attackIndex++ % 3;
        if (a == 0)
        {
            state = S.Slams; slamsLeft = 3; t = 0f;
        }
        else if (a == 1)
        {
            state = S.Fan; t = Cfg.BossFanTelegraph * Tele;
            ClearFan();
            float baseA = Angle(ToPlayer);
            for (int i = 0; i < 5; i++)
            {
                fanLines.Add(Gfx.Make("fan", Gfx.Square, Color.clear, Gfx.OrderTelegraph, gm.ArenaRoot));
                fanAngles.Add(baseA + (i - 2) * 12f);
            }
        }
        else
        {
            chargeDir = ToPlayer.normalized;
            chargeLen = Mathf.Max(1f, Arena.RayToWall(Pos, chargeDir, 7f) - radius - 0.1f);
            float tele = Cfg.BossChargeTelegraph * Tele;
            float activeTime = chargeLen / Cfg.BossChargeSpeed + 0.05f;
            gm.hazards.Box(Pos, Angle(chargeDir), chargeLen + radius, radius * 1.8f, tele, activeTime, Cfg.BossChargeDamage, this);
            state = S.ChargeWindup; t = tele;
            look = chargeDir;
        }
    }

    void ClearFan()
    {
        foreach (var l in fanLines) if (l != null) Destroy(l.gameObject);
        fanLines.Clear(); fanAngles.Clear();
    }

    protected override void Die()
    {
        ClearFan();
        gm.Shake(0.4f);
        base.Die();
    }

    void OnDestroy() { ClearFan(); }
}
