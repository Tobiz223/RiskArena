using UnityEngine;

public abstract class Enemy : MonoBehaviour
{
    public float hp, maxHp, speed, radius;
    public bool Dead { get; private set; }
    protected Rigidbody2D rb;
    protected SpriteRenderer body, eye;
    protected Color baseColor;
    protected Vector2 knockVel;
    protected float knockResist;
    protected float flashT;
    protected float windupGlow;   // 0..1 — підсвітка тіла під час замаху
    protected Vector2 look = Vector2.down;

    protected GameManager gm => GameManager.I;
    protected Player P => GameManager.I.player;
    public Vector2 Pos => rb.position;
    protected Vector2 ToPlayer => P.Pos - Pos;
    protected float DistToPlayer => ToPlayer.magnitude;

    protected void Setup(float hp, float speed, float radius, Color color, float mass, float knockResist, string artName, float artScale = 1.5f)
    {
        this.hp = maxHp = hp; this.speed = speed; this.radius = radius; baseColor = color; this.knockResist = knockResist;
        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.mass = mass;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = gameObject.AddComponent<CircleCollider2D>();
        col.radius = radius;
        // кольорова підставка (тип ворога читається з першого погляду) + спрайт персонажа
        eye = Gfx.Make("base", Gfx.Circle, new Color(color.r, color.g, color.b, 0.45f), Gfx.OrderEnemy - 1, transform);
        eye.transform.localPosition = new Vector3(0, -radius * 0.55f, 0);
        eye.transform.localScale = new Vector3(radius * 2.3f, radius * 1.0f, 1);
        body = Gfx.Make("body", Gfx.Art(artName), Color.white, Gfx.OrderEnemy, transform);
        body.transform.localScale = Vector3.one * radius * 2f * artScale;
    }

    void Update()
    {
        if (Dead) return;
        if (gm.state != GameManager.State.Playing || P == null) { rb.linearVelocity = Vector2.zero; return; }
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        flashT -= dt;
        knockVel *= Mathf.Exp(-8f * dt);
        Vector2 desired = P.Dead ? Vector2.zero : Think(dt);
        rb.linearVelocity = desired + knockVel;

        // замах: пульсує червоним; влучання: короткий спалах
        float pulse = windupGlow * (0.5f + 0.5f * Mathf.Sin(Time.time * 30f));
        Color c = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), pulse);
        if (flashT > 0f) c = new Color(1f, 1f, 1f, 0.35f);
        body.color = c;
        if (Mathf.Abs(look.x) > 0.1f) body.flipX = look.x < 0f;
        float bob = Mathf.Abs(rb.linearVelocity.x) + Mathf.Abs(rb.linearVelocity.y) > 0.1f ? Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.04f : 0f;
        body.transform.localPosition = new Vector3(0, bob, 0);
    }

    protected abstract Vector2 Think(float dt);

    public virtual void TakeHit(float dmg, Vector2 knock, bool crit)
    {
        if (Dead) return;
        hp -= dmg;
        flashT = 0.08f;
        knockVel += knock * (1f - knockResist);
        Fx.Burst(Pos, crit ? Pal.Risk : baseColor, crit ? 12 : 5, crit ? 5f : 3f, 0.07f, gm.FxRoot);
        if (hp <= 0f) Die();
    }

    protected virtual void Die()
    {
        Dead = true;
        gm.sfx.Play("die", 0.7f);
        Fx.Burst(Pos, baseColor, 16, 4f, 0.1f, gm.FxRoot);
        gm.OnEnemyDied(this);
        Destroy(gameObject);
    }

    protected Vector2 Toward(Vector2 target, float spd)
    {
        Vector2 v = target - Pos;
        return v.sqrMagnitude < 0.0001f ? Vector2.zero : v.normalized * spd;
    }

    protected static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;

    // Чи бачить ворог гравця (колони блокують, низькі стінки — ні).
    protected bool HasLOS()
    {
        return Arena.ProjectileClear(Pos, P.Pos);
    }
}
