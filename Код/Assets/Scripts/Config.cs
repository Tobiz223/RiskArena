// Усі числові параметри балансу в одному місці.
// Масштаб: 1 юніт Unity = 100 px з дизайн-документа (арена 1280×720 px = 12.8×7.2 юнітів).
public static class Cfg
{
    // ---------- Гравець ----------
    public static float PlayerHP = 100f;
    public static float PlayerSpeed = 2.2f;          // 220 px/s
    public static float PlayerRadius = 0.22f;

    public static float AttackDamage = 20f;
    public static float AttackCooldown = 0.35f;
    public static float AttackActive = 0.1f;         // вікно активного хітбоксу
    public static float AttackRange = 0.8f;
    public static float AttackArcDeg = 100f;
    public static float AttackKnockback = 1.8f;      // 180 px/s

    public static float DashDistance = 1.6f;         // 160 px
    public static float DashTime = 0.15f;
    public static float DashIFrames = 0.2f;
    public static float DashCost = 30f;

    public static float StaminaMax = 100f;
    public static float StaminaRegen = 35f;
    public static float StaminaRegenDelay = 0.6f;

    public static float HurtIFrames = 0.5f;          // невразливість після отриманого удару

    // ---------- Ризик ----------
    public static float RiskMax = 100f;
    public static float RiskPerfect = 60f;           // ривок крізь активний удар (i-frames)
    public static float RiskGrazeMin = 15f;          // ривок поруч з ударом (край зони)
    public static float RiskGrazeMax = 35f;          // ривок впритул до зони
    public static float GrazeMargin = 0.45f;         // на якій відстані від зони рахується «впритул»
    public static float GrazeDashWindow = 0.25f;     // скільки секунд після ривка зараховується ухилення
    public static float RiskDecayDelay = 2.5f;
    public static float RiskDecay = 12f;             // за секунду
    public static float RiskCritScale = 1.5f;        // 100 ризику => ×2.5 шкоди
    public static float LowHpBonus = 0.8f;           // при 0 HP => ×1.8 шкоди
    public static float CritThreshold = 1.5f;        // з якого множника удар вважається критом

    // ---------- Вороги ----------
    public static float GruntHP = 40f, GruntSpeed = 1.5f, GruntRadius = 0.26f;
    public static float GruntReach = 0.95f, GruntArcHalf = 55f, GruntWindup = 0.45f, GruntActive = 0.12f;
    public static float GruntDamage = 10f, GruntRecover = 0.6f;

    public static float ArcherHP = 30f, ArcherSpeed = 1.3f, ArcherRadius = 0.22f;
    public static float ArcherMinDist = 3.5f, ArcherMaxDist = 5.5f;
    public static float ArcherAim = 0.8f, ArcherLock = 0.25f, ArcherCooldown = 2.2f;
    public static float ArrowSpeed = 6.5f, ArrowDamage = 12f;

    public static float BruteHP = 120f, BruteSpeed = 0.9f, BruteRadius = 0.42f;
    public static float BruteSlamRadius = 1.25f, BruteWindup = 0.9f, BruteActive = 0.15f;
    public static float BruteDamage = 25f, BruteRecover = 1.0f;

    public static float BossHP = 700f, BossSpeed = 1.1f, BossRadius = 0.6f;
    public static float BossSlamRadius = 1.0f, BossSlamTelegraph = 0.8f, BossSlamDamage = 20f;
    public static float BossFanTelegraph = 0.9f, BossArrowSpeed = 6f;
    public static float BossChargeTelegraph = 0.9f, BossChargeSpeed = 14f, BossChargeDamage = 25f;
    public static float BossPhase2Telegraph = 0.8f;   // множник часу телеграфу у 2-й фазі

    public static float SpawnTelegraph = 0.9f;       // попередження про появу ворога

    // ---------- Забіг ----------
    public static float HealBetweenArenas = 15f;
}
