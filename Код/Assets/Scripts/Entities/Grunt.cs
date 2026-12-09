using UnityEngine;

// Ближній бій: підходить, телеграфує удар сектором, б'є, відновлюється.
public class Grunt : Enemy
{
    enum S { Chase, Windup, Recover }
    S state = S.Chase;
    float t;
    Hazard h;
    float strafeSign = 1f;

    void Awake()
    {
        Setup(Cfg.GruntHP, Cfg.GruntSpeed, Cfg.GruntRadius, Pal.Grunt, 2f, 0f, "bandit");
        t = Random.Range(0.2f, 0.6f);
        strafeSign = Random.value < 0.5f ? -1f : 1f;
    }

    protected override Vector2 Think(float dt)
    {
        t -= dt;
        Vector2 tp = ToPlayer;
        switch (state)
        {
            case S.Chase:
                windupGlow = 0f;
                look = tp.normalized;
                if (DistToPlayer < Cfg.GruntReach && t <= 0f)
                {
                    state = S.Windup;
                    float a = Angle(tp);
                    h = gm.hazards.Sector(Pos, Cfg.GruntReach, a, Cfg.GruntArcHalf, Cfg.GruntWindup, Cfg.GruntActive, Cfg.GruntDamage, this);
                    t = Cfg.GruntWindup + Cfg.GruntActive;
                    return Vector2.zero;
                }
                // легке обходження, щоб вороги не збивались в одну точку
                Vector2 side = new Vector2(-tp.y, tp.x).normalized * strafeSign * 0.35f;
                return (tp.normalized + side).normalized * speed;
            case S.Windup:
                windupGlow = 1f;
                if (t <= 0f) { state = S.Recover; t = Cfg.GruntRecover; windupGlow = 0f; }
                return Vector2.zero;
            default:
                if (t <= 0f) { state = S.Chase; t = 0.2f; }
                return Toward(P.Pos, speed * 0.3f);
        }
    }
}
