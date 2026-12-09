using System;
using System.Collections.Generic;
using UnityEngine;

// Поточні бонуси забігу.
public class RunMods
{
    public float damageMul = 1f;
    public float rangeMul = 1f;
    public float grazeMarginMul = 1f;
    public float staminaOnNearMiss = 0f;
    public float critHeal = 0f;
    public float lowHpMul = 1f;
    public float dashCostDelta = 0f;
    public float riskGainMul = 1f;
    public readonly List<string> taken = new List<string>();
}

public class Modifier
{
    public string name, desc, icon;
    public Action<RunMods, Player> apply;
}

public class ModifierSystem
{
    public static readonly List<Modifier> Pool = new List<Modifier>
    {
        new Modifier { name = "Гострий клинок", icon = "sword", desc = "+25% шкоди удару", apply = (m, p) => m.damageMul *= 1.25f },
        new Modifier { name = "Довгий замах", icon = "icon_bigsword", desc = "+20% дальності удару", apply = (m, p) => m.rangeMul *= 1.2f },
        new Modifier { name = "Холодна голова", icon = "icon_potion_blue", desc = "Ухилення «впритул» зараховується на 50% далі від удару", apply = (m, p) => m.grazeMarginMul *= 1.5f },
        new Modifier { name = "Адреналін", icon = "icon_potion_green", desc = "Кожне ухилення впритул повертає 20 витривалості", apply = (m, p) => m.staminaOnNearMiss += 20f },
        new Modifier { name = "Кровожерливість", icon = "icon_potion_red", desc = "Критичний удар лікує 8 HP", apply = (m, p) => m.critHeal += 8f },
        new Modifier { name = "Берсерк", icon = "icon_axe", desc = "Бонус шкоди від низького HP ×2", apply = (m, p) => m.lowHpMul *= 2f },
        new Modifier { name = "Легкі ноги", icon = "icon_bottle_blue", desc = "Ривок коштує на 8 витривалості менше", apply = (m, p) => m.dashCostDelta -= 8f },
        new Modifier { name = "Азарт", icon = "icon_coin", desc = "+30% ризику за кожне ухилення", apply = (m, p) => m.riskGainMul *= 1.3f },
        new Modifier { name = "Друге дихання", icon = "icon_bottle_red", desc = "+20 до макс. HP і лікування на 30", apply = (m, p) => { p.maxHp += 20f; p.hp = Mathf.Min(p.maxHp, p.hp + 30f); } },
    };

    public List<Modifier> Roll(int n)
    {
        var copy = new List<Modifier>(Pool);
        var result = new List<Modifier>();
        while (result.Count < n && copy.Count > 0)
        {
            int i = UnityEngine.Random.Range(0, copy.Count);
            result.Add(copy[i]);
            copy.RemoveAt(i);
        }
        return result;
    }

    public void Apply(Modifier m, RunMods mods, Player p)
    {
        m.apply(mods, p);
        mods.taken.Add(m.name);
        Debug.Log("[Mod] picked " + m.name);
    }
}
