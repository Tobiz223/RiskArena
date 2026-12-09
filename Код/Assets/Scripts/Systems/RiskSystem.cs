using UnityEngine;

// «Ризик дає силу»: ухилення впритул накопичує ризик, наступний влучний удар його витрачає.
// Множник = (1 + ризик/100 · RiskCritScale) · (1 + (1 − HP%) · LowHpBonus).
public class RiskSystem
{
    public float risk;
    float sinceGain = 99f;

    GameManager gm;
    public RiskSystem(GameManager gm) { this.gm = gm; }

    public float GrazeMargin => Cfg.GrazeMargin * gm.mods.grazeMarginMul;

    public void Tick(float dt)
    {
        sinceGain += dt;
        if (sinceGain > Cfg.RiskDecayDelay) risk = Mathf.Max(0f, risk - Cfg.RiskDecay * dt);
    }

    public void NearMiss(bool perfect, float closeness, Vector2 pos)
    {
        float gain = perfect ? Cfg.RiskPerfect : Mathf.Lerp(Cfg.RiskGrazeMin, Cfg.RiskGrazeMax, closeness);
        gain *= gm.mods.riskGainMul;
        risk = Mathf.Min(Cfg.RiskMax, risk + gain);
        sinceGain = 0f;
        gm.stats.nearMisses++;
        if (perfect) gm.stats.perfectDodges++;
        var p = gm.player;
        if (p != null && gm.mods.staminaOnNearMiss > 0) p.stamina = Mathf.Min(Cfg.StaminaMax, p.stamina + gm.mods.staminaOnNearMiss);
        gm.hud.Float(pos + Vector2.up * 0.45f, perfect ? "ІДЕАЛЬНО! +" + Mathf.RoundToInt(gain) : "ВПРИТУЛ +" + Mathf.RoundToInt(gain),
            Pal.Risk, perfect ? 26 : 20);
        gm.sfx.Play(perfect ? "perfect" : "graze");
        Fx.Ring(pos, 1.0f, Pal.Risk, gm.FxRoot);
        if (perfect) gm.SlowMo(0.12f);
        Debug.Log($"[Risk] near-miss perfect={perfect} closeness={closeness:F2} risk={risk:F0}");
    }

    public float RiskPart => 1f + risk / 100f * Cfg.RiskCritScale;

    public float LowHpPart(Player p)
    {
        float lost = 1f - Mathf.Clamp01(p.hp / p.maxHp);
        return 1f + lost * Cfg.LowHpBonus * gm.mods.lowHpMul;
    }

    public float Multiplier(Player p) => RiskPart * LowHpPart(p);

    public void Consume() { risk = 0f; }
}
