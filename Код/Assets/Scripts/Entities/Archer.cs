using UnityEngine;

// Тримає дистанцію, цілиться (лінія стежить за гравцем, потім фіксується), стріляє.
public class Archer : Enemy
{
    enum S { Move, Aim, Recover }
    S state = S.Move;
    float t, cd, strafeSign = 1f, flipT;
    float aimAngle;
    SpriteRenderer aimLine;

    void Awake()
    {
        Setup(Cfg.ArcherHP, Cfg.ArcherSpeed, Cfg.ArcherRadius, Pal.Archer, 1.5f, 0f, "hooded");
        cd = Random.Range(1.0f, 2.0f);
        strafeSign = Random.value < 0.5f ? -1f : 1f;
    }

    protected override Vector2 Think(float dt)
    {
        cd -= dt; t -= dt; flipT -= dt;
        Vector2 tp = ToPlayer;
        float d = tp.magnitude;
        switch (state)
        {
            case S.Move:
            {
                windupGlow = 0f;
                look = tp.normalized;
                bool los = HasLOS();
                if (cd <= 0f && los && d < 8f)
                {
                    state = S.Aim; t = Cfg.ArcherAim; aimAngle = Angle(tp);
                    aimLine = Gfx.Make("aim", Gfx.Square, Color.clear, Gfx.OrderTelegraph, gm.ArenaRoot);
                    return Vector2.zero;
                }
                if (flipT <= 0f) { flipT = Random.Range(1.2f, 2.5f); strafeSign = -strafeSign; }
                Vector2 dir = tp / Mathf.Max(d, 0.001f);
                Vector2 side = new Vector2(-dir.y, dir.x) * strafeSign;
                if (!los || d > Cfg.ArcherMaxDist) return (dir + side * 0.4f).normalized * speed;
                if (d < Cfg.ArcherMinDist) return (-dir + side * 0.5f).normalized * speed;
                return side * speed * 0.7f;
            }
            case S.Aim:
            {
                windupGlow = 1f;
                bool locked = t <= Cfg.ArcherLock;
                if (!locked) aimAngle = Mathf.MoveTowardsAngle(aimAngle, Angle(tp), 240f * dt);
                look = new Vector2(Mathf.Cos(aimAngle * Mathf.Deg2Rad), Mathf.Sin(aimAngle * Mathf.Deg2Rad));
                DrawAim(locked);
                if (t <= 0f)
                {
                    Arrow.Fire(Pos + look * (radius + 0.1f), look * Cfg.ArrowSpeed, Cfg.ArrowDamage);
                    gm.sfx.Play("shoot", 0.7f);
                    ClearAim();
                    state = S.Recover; t = 0.4f; cd = Cfg.ArcherCooldown * Random.Range(0.85f, 1.15f);
                }
                return Vector2.zero;
            }
            default:
                windupGlow = 0f;
                if (t <= 0f) state = S.Move;
                return Vector2.zero;
        }
    }

    void DrawAim(bool locked)
    {
        if (aimLine == null) return;
        float len = Arena.RayToWall(Pos, look, 9f);
        aimLine.transform.position = Pos + look * len * 0.5f;
        aimLine.transform.rotation = Quaternion.Euler(0, 0, aimAngle);
        aimLine.transform.localScale = new Vector3(len, locked ? 0.06f : 0.025f, 1);
        var c = locked ? Pal.Danger : Pal.Risk;
        c.a = locked ? 0.85f : 0.35f;
        aimLine.color = c;
    }

    void ClearAim()
    {
        if (aimLine != null) Destroy(aimLine.gameObject);
        aimLine = null;
    }

    protected override void Die()
    {
        ClearAim();
        base.Die();
    }

    void OnDestroy() { if (aimLine != null) Destroy(aimLine.gameObject); }
}
