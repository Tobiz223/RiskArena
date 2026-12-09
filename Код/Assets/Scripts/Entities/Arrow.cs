using UnityEngine;

public class Arrow : MonoBehaviour
{
    Vector2 vel;
    float dmg, life = 4f;
    bool nearDone;
    const float R = 0.08f;

    public static void Fire(Vector2 pos, Vector2 vel, float dmg)
    {
        var gm = GameManager.I;
        // корінь повернутий по напрямку польоту (transform.right), спрайт стріли дивиться вгору — доповертаємо на −90°
        var root = new GameObject("arrow");
        root.transform.SetParent(gm.ArenaRoot, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
        var sr = Gfx.Make("sprite", Gfx.Art("arrow"), Color.white, Gfx.OrderProjectile, root.transform);
        sr.transform.localRotation = Quaternion.Euler(0, 0, -90f);
        sr.transform.localScale = Vector3.one * 0.55f;
        var glow = Gfx.Make("glow", Gfx.Circle, new Color(Pal.Risk.r, Pal.Risk.g, Pal.Risk.b, 0.35f), Gfx.OrderProjectile - 1, root.transform);
        glow.transform.localScale = new Vector3(0.45f, 0.2f, 1);
        var a = root.AddComponent<Arrow>();
        a.vel = vel; a.dmg = dmg;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm.state != GameManager.State.Playing) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        life -= dt;
        Vector2 from = transform.position;
        Vector2 to = from + vel * dt;
        if (life <= 0f || !Arena.ProjectileClear(from, to) || !gm.arena.Inside(to))
        {
            Fx.Burst(to, Pal.Risk, 4, 2f, 0.05f, gm.FxRoot);
            Destroy(gameObject);
            return;
        }
        transform.position = to;

        var p = gm.player;
        if (p == null || p.Dead) return;
        float d = DistToSegment(p.Pos, from, to) - Cfg.PlayerRadius - R;
        if (d < 0f)
        {
            if (p.DashInvuln)
            {
                if (!nearDone) { nearDone = true; gm.risk.NearMiss(true, 1f, p.Pos); }
                return;  // стріла пролітає крізь гравця
            }
            p.TakeDamage(dmg, vel.normalized);
            Destroy(gameObject);
        }
        else if (!nearDone && p.RecentlyDashed && d < gm.risk.GrazeMargin)
        {
            nearDone = true;
            gm.risk.NearMiss(false, 1f - d / gm.risk.GrazeMargin, p.Pos);
        }
    }

    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
        return (p - (a + ab * k)).magnitude;
    }
}
