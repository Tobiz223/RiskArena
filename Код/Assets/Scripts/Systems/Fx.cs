using UnityEngine;

// Проста частинка/ефект, що згасає.
public class Fx : MonoBehaviour
{
    SpriteRenderer sr;
    Vector2 vel;
    float life, maxLife;
    Vector3 startScale;
    bool shrink;

    public static void Burst(Vector2 pos, Color c, int count, float speed, float size, Transform parent)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Spawn(pos, Gfx.Square, c, dir * speed * Random.Range(0.4f, 1f), size * Random.Range(0.6f, 1.2f),
                Random.Range(0.25f, 0.5f), true, parent);
        }
    }

    public static void Ghost(Vector2 pos, float diameter, Color c, Transform parent)
    {
        Spawn(pos, Gfx.Circle, c, Vector2.zero, diameter, 0.22f, false, parent);
    }

    public static void Ring(Vector2 pos, float diameter, Color c, Transform parent)
    {
        var f = Spawn(pos, Gfx.Ring, c, Vector2.zero, diameter, 0.3f, false, parent);
        f.shrink = false;
        f.grow = true;
    }

    bool grow;
    float baseAlpha = 1f;

    static Fx Spawn(Vector2 pos, Sprite s, Color c, Vector2 vel, float size, float life, bool shrink, Transform parent)
    {
        var sr = Gfx.Make("fx", s, c, Gfx.OrderFx, parent);
        sr.transform.position = pos;
        sr.transform.localScale = Vector3.one * size;
        var f = sr.gameObject.AddComponent<Fx>();
        f.baseAlpha = c.a;
        f.sr = sr; f.vel = vel; f.life = f.maxLife = life; f.startScale = sr.transform.localScale; f.shrink = shrink;
        return f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        life -= dt;
        if (life <= 0f) { Destroy(gameObject); return; }
        float k = life / maxLife;
        transform.position += (Vector3)(vel * dt);
        vel *= Mathf.Exp(-6f * dt);
        var c = sr.color; c.a = baseAlpha * k; sr.color = c;
        if (shrink) transform.localScale = startScale * k;
        if (grow) transform.localScale = startScale * (1f + (1f - k) * 0.6f);
    }
}
