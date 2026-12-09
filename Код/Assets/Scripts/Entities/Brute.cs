using UnityEngine;

// Повільний важкий ворог: довгий телеграф кругового удару, після нього довге вікно вразливості.
public class Brute : Enemy
{
    enum S { Chase, Windup, Recover }
    S state = S.Chase;
    float t;

    void Awake()
    {
        Setup(Cfg.BruteHP, Cfg.BruteSpeed, Cfg.BruteRadius, Pal.Brute, 6f, 0.75f, "cyclops", 1.35f);
        t = 0.5f;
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
                if (DistToPlayer < 1.6f && t <= 0f)
                {
                    state = S.Windup;
                    Vector2 c = Pos + look * 0.7f;
                    gm.hazards.Circle(c, Cfg.BruteSlamRadius, Cfg.BruteWindup, Cfg.BruteActive, Cfg.BruteDamage, this);
                    t = Cfg.BruteWindup;
                    return Vector2.zero;
                }
                return Toward(P.Pos, speed);
            case S.Windup:
                windupGlow = 1f;
                if (t <= 0f)
                {
                    gm.sfx.Play("slam");
                    gm.Shake(0.15f);
                    state = S.Recover; t = Cfg.BruteRecover; windupGlow = 0f;
                }
                return Vector2.zero;
            default:
                if (t <= 0f) { state = S.Chase; t = 0.3f; }
                return Vector2.zero;
        }
    }
}
