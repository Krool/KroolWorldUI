using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace KroolWorldUI.Features
{
    /// <summary>One source's share of a stat: a picture and a number, with its name on hover.</summary>
    internal sealed class StatChip
    {
        public Sprite Icon;
        public string Text;
        public string Tip;
        public bool Dim;        // present but doing nothing (a weaker resistance)
        public bool Live;       // changes by itself (food wearing off): updated in place, not rebuilt
        public Color Color = StatsUi.Parchment;
    }

    internal sealed class StatRow
    {
        public Sprite Icon;
        public string Label;
        public string Value;
        public Color ValueColor = StatsUi.White;
        public string Tip;
        public string Note;     // a muted line of text in place of the chips
        public bool LiveValue;  // the value changes by itself (a timer, food wearing off)
        public readonly List<StatChip> Chips = new List<StatChip>();
        public string GridHead; // a small table in place of the chips: this names its header line
        public List<(string Head, string Value, string Tip)> Grid;
    }

    internal sealed class StatSection
    {
        public string Title;
        public string Note;
        public string ValueHead;  // column names over the totals and over the sources
        public string ChipsHead;
        public readonly List<StatRow> Rows = new List<StatRow>();
    }

    /// <summary>
    /// The character's stats as the game computes them, with where each part comes from.
    /// Totals always come from the game's own methods (GetMaxHealth, GetBodyArmor,
    /// GetDamageModifiers, the status effect manager...), which every mod patches, so they match
    /// play. The parts come from asking each item and each status effect for its own share in the
    /// same way the game does; anything left over (another mod) shows as one more part.
    /// Read-only.
    /// </summary>
    internal static class CharacterSheet
    {
        private static AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> _chest, _legs, _helmet, _shoulder;

        internal static List<StatSection> Build(Player p)
        {
            _chest ??= AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_chestItem");
            _legs ??= AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_legItem");
            _helmet ??= AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_helmetItem");
            _shoulder ??= AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_shoulderItem");

            var gear = p.GetInventory().GetEquippedItems();
            var effects = p.GetSEMan().GetStatusEffects().ToList();
            var el = EpicLootBridge.Present ? EpicLootBridge.Effects(p) : new List<EpicLootBridge.Effect>();

            var list = new List<StatSection>
            {
                Vitals(p, effects, el),
                Movement(p, gear, effects, el),
                Armor(p, effects),
                Resistances(p, effects, el),
            };
            foreach (var s in list)
            {
                s.ValueHead ??= L10n.T("stats_col_total");
                s.ChipsHead ??= L10n.T("stats_col_sources");
            }
            var fx = Effects(effects);
            if (fx.Rows.Count > 0)
                list.Add(fx);
            var ench = Enchantments(el);
            if (ench.Rows.Count > 0)
                list.Add(ench);
            return list;
        }

        // ------------------------------------------------------------------ helpers

        private static string Loc(string token) => Localization.instance != null ? Localization.instance.Localize(token) : token;

        private static string ItemName(ItemDrop.ItemData item) => item != null ? Loc(item.m_shared.m_name) : "";

        private static string EffectName(StatusEffect se) => Loc(se.m_name);

        private static StatChip Chip(Sprite icon, string text, string tip, Color? color = null) =>
            new StatChip { Icon = icon, Text = text, Tip = tip, Color = color ?? StatsUi.Parchment };

        private static Color Signed(float v, bool lowerIsBetter = false)
        {
            if (Mathf.Abs(v) < 0.005f)
                return StatsUi.Muted;
            return (v > 0f) != lowerIsBetter ? StatsUi.Good : StatsUi.Bad;
        }

        /// <summary>
        /// Epic Loot's share of one enchantment, item by item, each socketed shardstone on its own
        /// (set bonuses without a picture).
        /// </summary>
        private static float AddEnchantChips(StatRow row, List<EpicLootBridge.Effect> el, string type, float scale,
            Func<float, string> format, bool lowerIsBetter = false)
        {
            float sum = 0f;
            foreach (var e in el.Where(e => e.Type == type))
            {
                float v = e.Value * scale;
                if (Mathf.Abs(v) < 0.0001f)
                    continue;
                sum += v;
                row.Chips.Add(Chip(SourceIcon(e), format(v), SourceTip(e), Signed(v, lowerIsBetter)));
            }
            return sum;
        }

        /// <summary>An enchantment's picture: the socketed stone's, else its item's; none for a set bonus.</summary>
        private static Sprite SourceIcon(EpicLootBridge.Effect e)
        {
            var stone = e.Socket != null ? EpicLootBridge.SocketItem(e.Socket) : null;
            return Icon(stone) ?? Icon(e.Item);
        }

        /// <summary>An item's picture, or null for an item with none (another mod's prefab can lack them).</summary>
        private static Sprite Icon(ItemDrop.ItemData item)
        {
            var icons = item?.m_shared?.m_icons;
            if (icons == null || icons.Length == 0)
                return null;
            var s = icons[Mathf.Clamp(item.m_variant, 0, icons.Length - 1)];
            return s != null ? s : null;
        }

        /// <summary>Where an enchantment comes from, then Epic Loot's own line for it.</summary>
        private static string SourceTip(EpicLootBridge.Effect e)
        {
            string text = EpicLootBridge.Text(e.Type, e.Value);
            if (e.Item == null)
                return L10n.T("stats_set_bonus") + "\n" + text;
            if (e.Socket == null)
                return ItemName(e.Item) + "\n" + text;
            string inItem = L10n.T("stats_socketed_in", ItemName(e.Item));
            var stone = EpicLootBridge.SocketItem(e.Socket);
            return stone != null ? $"{ItemName(stone)}\n{text}\n{inItem}" : $"{inItem}\n{text}";
        }

        /// <summary>
        /// What no known source explains, shown only when it is not a rounding crumb. When the player
        /// wears Epic Loot effects that feed this stat by their own rules rather than a flat number (by
        /// day, while resting, at low health, from weight or another stat...), the rest is most likely
        /// theirs: it shows with their picture and their own lines. Otherwise it is another mod.
        /// </summary>
        private static void AddRest(StatRow row, float rest, Func<float, string> format, float threshold, bool lowerIsBetter = false,
            List<EpicLootBridge.Effect> el = null, string[] extras = null)
        {
            if (Mathf.Abs(rest) < threshold)
                return;
            var from = el != null && extras != null ? el.Where(e => Array.IndexOf(extras, e.Type) >= 0).ToList() : null;
            if (from == null || from.Count == 0)
            {
                row.Chips.Add(Chip(null, format(rest), L10n.T("stats_other_mods"), Signed(rest, lowerIsBetter)));
                return;
            }
            // Worn is not the same as working (a day shard at night, another mod's bonus on top), so the
            // tip says "most likely".
            string tip = L10n.T("stats_rest_el") + "\n\n" + string.Join("\n\n", from.Select(SourceTip));
            row.Chips.Add(Chip(SourceIcon(from[0]), format(rest), tip, Signed(rest, lowerIsBetter)));
        }

        // Epic Loot effects that feed a stat by their own rules rather than a flat number, per stat
        // (as Epic Loot's own compendium groups them, VitalsTextSection). Most come on shardstones.
        private static readonly string[] HealthPoolExtras = { "PercentHealth", "BulkUp", "BloodDrinker", "ConvertHealthToEitr" };
        private static readonly string[] StaminaPoolExtras =
            { "PercentStamina", "GainMaxStaminaBasedOnPlayerMaxHealth", "StaminaIncreaseForMovementPenalty", "EveryXPointsOfEitrIncreasesStamina" };
        private static readonly string[] EitrPoolExtras =
            { "PercentEitr", "ConvertHealthToEitr", "DeepWell", "HeartyEitr", "EnergeticEitr", "DartingThoughts" };
        private static readonly string[] HealthRegenExtras =
            { "ModifyHealthRegenLowHealth", "DayHealthRegen", "RestingHealthRegen", "BloodMagicLevelIncreasesHealthRegen", "BulkUp", "GiantsBlood" };
        private static readonly string[] StaminaRegenExtras =
            { "ModifyStaminaRegenLowHealth", "DayStaminaRegen", "NightStaminaRegenIncrease", "StaminaRegenBonusFromPlayerWeight" };
        private static readonly string[] EitrRegenExtras = { "ModifyEitrRegenLowHealth", "DartingThoughts", "DeepWell" };
        private static readonly string[] CarryExtras =
            { "NightCarryWeight", "GainMaxCarryWeightFromRested", "CarryWeightForMovementPenalty", "TravelLight", "GiantsBlood" };
        private static readonly string[] MovementExtras = { "RemoveSpeedPenalty", "ModifyMovementSpeedLowHealth" };

        private static string Flat(float v) => (v > 0 ? "+" : "") + StatsUi.Int(v);

        // ------------------------------------------------------------------ health and stamina

        private static StatSection Vitals(Player p, List<StatusEffect> effects, List<EpicLootBridge.Effect> el)
        {
            var s = new StatSection { Title = L10n.T("stats_vitals") };
            var heart = HeartIcon();
            var foods = p.GetFoods();

            s.Rows.Add(Pool(L10n.Game("$se_health", "Health"), heart, p.GetMaxHealth(), p.m_baseHP,
                foods.Select(f => (f, f.m_health)), el, "IncreaseHealth", HealthPoolExtras));
            s.Rows.Add(Pool(L10n.Game("$se_stamina", "Stamina"), StatsUi.SkillIcon(Skills.SkillType.Run), p.GetMaxStamina(),
                p.m_baseStamina, foods.Select(f => (f, f.m_stamina)), el, "IncreaseStamina", StaminaPoolExtras));
            float eitr = p.GetMaxEitr();
            if (eitr > 0.5f)
                s.Rows.Add(Pool(L10n.Game("$se_eitr", "Eitr"), StatsUi.ItemIcon("Eitr"), eitr, 0f,
                    foods.Select(f => (f, f.m_eitr)), el, "IncreaseEitr", EitrPoolExtras));

            s.Rows.Add(Regen(L10n.Game("$se_healthregen", "Health regen"), heart, p, effects, el, "ModifyHealthRegen", HealthRegenExtras,
                (SEMan m, ref float v) => m.ModifyHealthRegen(ref v), (StatusEffect e, ref float v) => e.ModifyHealthRegen(ref v), 0f, null));
            s.Rows.Add(HealTick(heart, p, foods, el));
            var runIcon = StatsUi.SkillIcon(Skills.SkillType.Run);
            string staminaRegen = L10n.Game("$se_staminaregen", "Stamina regen");
            s.Rows.Add(Regen(staminaRegen, runIcon, p, effects, el, "ModifyStaminaRegen", StaminaRegenExtras,
                (SEMan m, ref float v) => m.ModifyStaminaRegen(ref v), (StatusEffect e, ref float v) => e.ModifyStaminaRegen(ref v), 0f, null));
            float staminaMult = 1f;
            p.GetSEMan().ModifyStaminaRegen(ref staminaMult);
            s.Rows.Add(PerSecond(L10n.T("stats_stamina_sec"), runIcon, p.m_staminaRegen,
                p.m_staminaRegen * (1f + p.m_staminaRegenTimeMultiplier), staminaMult, Game.m_staminaRegenRate, staminaRegen,
                L10n.T("stats_stamina_sec_tip", Num(p.m_staminaRegenDelay))));
            if (eitr > 0.5f)
            {
                // Gear adds to the eitr regen multiplier after the status effects (Player.UpdateStats).
                var eitrIcon = StatsUi.ItemIcon("Eitr");
                string eitrRegen = L10n.Game("$se_eitrregen", "Eitr regen");
                var gear = p.GetInventory().GetEquippedItems().Where(i => Mathf.Abs(i.m_shared.m_eitrRegenModifier) > 0.0001f).ToList();
                s.Rows.Add(Regen(eitrRegen, eitrIcon, p, effects, el, "ModifyEitrRegen", EitrRegenExtras,
                    (SEMan m, ref float v) => m.ModifyEitrRegen(ref v), (StatusEffect e, ref float v) => e.ModifyEitrRegen(ref v),
                    p.GetEquipmentEitrRegenModifier(), gear));
                float eitrMult = 1f;
                p.GetSEMan().ModifyEitrRegen(ref eitrMult);
                eitrMult += p.GetEquipmentEitrRegenModifier();
                s.Rows.Add(PerSecond(L10n.T("stats_eitr_sec"), eitrIcon, p.m_eiterRegen, p.m_eiterRegen * 2f, eitrMult, 1f, eitrRegen,
                    L10n.T("stats_eitr_sec_tip", Num(p.m_eitrRegenDelay))));
            }
            return s;
        }

        /// <summary>Max health, stamina or eitr: base, each food, enchantments, then anything else.</summary>
        private static StatRow Pool(string label, Sprite icon, float max, float baseValue,
            IEnumerable<(Player.Food food, float value)> foods, List<EpicLootBridge.Effect> el, string enchant, string[] extras)
        {
            var row = new StatRow { Icon = icon, Label = label, Value = StatsUi.Int(max), LiveValue = true };
            if (baseValue > 0f)
                row.Chips.Add(Chip(icon, StatsUi.Int(baseValue), L10n.T("stats_base")));
            float known = baseValue;
            foreach (var (food, value) in foods.OrderByDescending(x => x.value))
            {
                if (value < 0.5f)
                    continue;
                known += value;
                var chip = Chip(food.m_item.GetIcon(), "+" + StatsUi.Int(value), ItemName(food.m_item));
                chip.Live = true;
                row.Chips.Add(chip);
            }
            known += AddEnchantChips(row, el, enchant, 1f, Flat);
            AddRest(row, max - known, Flat, 1f, false, el, extras);
            return row;
        }

        /// <summary>
        /// The health each tick heals, as Player.UpdateFood does it: every 10 seconds, the foods'
        /// healing added up (Epic Loot adds its flat bonus to that sum), times the health regen
        /// multiplier. With no food there is no tick at all.
        /// </summary>
        private static StatRow HealTick(Sprite heart, Player p, List<Player.Food> foods, List<EpicLootBridge.Effect> el)
        {
            var row = new StatRow { Icon = heart, Label = L10n.T("stats_heal_tick"), Tip = L10n.T("stats_heal_tick_tip") };
            float food = 0f;
            foreach (var f in foods.OrderByDescending(f => f.m_item.m_shared.m_foodRegen))
            {
                float v = f.m_item.m_shared.m_foodRegen;
                if (v <= 0f)
                    continue;
                food += v;
                row.Chips.Add(Chip(f.m_item.GetIcon(), "+" + StatsUi.Dec(v), ItemName(f.m_item)));
            }
            if (food <= 0f)
            {
                row.Value = StatsUi.Int(0f);
                row.ValueColor = StatsUi.Muted;
                return row;
            }
            Func<float, string> plus = v => (v > 0f ? "+" : "") + StatsUi.Dec(v);
            float flat = EpicLootBridge.Total(p, "AddHealthRegen");
            AddRest(row, flat - AddEnchantChips(row, el, "AddHealthRegen", 1f, plus), plus, 0.05f);
            float mult = 1f;
            p.GetSEMan().ModifyHealthRegen(ref mult);
            bool scaled = Mathf.Abs(mult - 1f) >= 0.005f;
            if (scaled)
                row.Chips.Add(Chip(heart, StatsUi.Mono(Times(mult)), L10n.Game("$se_healthregen", "Health regen"), Signed(mult - 1f)));
            float perTick = Mathf.Max(0f, (food + flat) * mult);
            row.Value = StatsUi.Dec(perTick);

            // The sum worked out under the explanation: "(3 + 3 + 2) ×1.5 = 12".
            var parts = foods.Select(f => f.m_item.m_shared.m_foodRegen).Where(v => v > 0f).OrderByDescending(v => v).ToList();
            if (Mathf.Abs(flat) >= 0.05f)
                parts.Add(flat);
            string sum = Num(parts[0]);
            for (int i = 1; i < parts.Count; i++)
                sum += (parts[i] < 0f ? " - " : " + ") + Num(Mathf.Abs(parts[i]));
            if (scaled)
                sum = (parts.Count > 1 ? "(" + sum + ")" : sum) + " " + Times(mult);
            if (parts.Count > 1 || scaled)
                row.Tip += "\n\n" + sum + " = " + Num(perTick);

            // How long until full at this rate, counted from the game's own tick timer. "Full" is where
            // the chip goes away, less than 1 missing, so count the ticks to get there.
            float missing = p.GetMaxHealth() - p.GetHealth();
            if (missing >= 1f && perTick > 0.01f)
            {
                int ticks = Mathf.FloorToInt((missing - 1f) / perTick) + 1;
                float secs = ticks * TickSeconds - RegenTimer(p);
                var chip = Chip(null, L10n.T("stats_full_in", StatsUi.Time(Mathf.Max(0f, secs))), L10n.T("stats_full_tip"), StatsUi.Muted);
                chip.Live = true;
                row.Chips.Add(chip);
            }
            return row;
        }

        private const float TickSeconds = 10f; // Player.UpdateFood heals every 10 s

        private static AccessTools.FieldRef<Player, float> _regenTimer;
        private static bool _regenTimerTried;

        /// <summary>Seconds since the last heal tick (Player.m_foodRegenTimer); 0 if the game renamed it.</summary>
        private static float RegenTimer(Player p)
        {
            if (!_regenTimerTried)
            {
                _regenTimerTried = true;
                try { _regenTimer = AccessTools.FieldRefAccess<Player, float>("m_foodRegenTimer"); }
                catch { _regenTimer = null; }
            }
            return _regenTimer != null ? Mathf.Clamp(_regenTimer(p), 0f, TickSeconds) : 0f;
        }

        private static string Num(float v) => v.ToString("0.#", L10n.Culture);

        private static string Times(float v) => "×" + v.ToString("0.##", L10n.Culture);

        /// <summary>
        /// Stamina or eitr back each second, as Player.UpdateStats gives it: the base rate when the bar
        /// is nearly full, rising as it empties, times the regen multiplier and, for stamina, the
        /// world setting. Shown as that range.
        /// </summary>
        private static StatRow PerSecond(string label, Sprite icon, float baseRate, float emptyRate, float mult, float world,
            string regenLabel, string tip)
        {
            var row = new StatRow { Icon = icon, Label = label, Tip = tip };
            row.Value = Range(baseRate * mult * world, emptyRate * mult * world);
            row.Chips.Add(Chip(icon, Range(baseRate, emptyRate), L10n.T("stats_base")));
            if (Mathf.Abs(mult - 1f) >= 0.005f)
                row.Chips.Add(Chip(icon, StatsUi.Mono(Times(mult)), regenLabel, Signed(mult - 1f)));
            if (Mathf.Abs(world - 1f) > 0.001f)
                row.Chips.Add(Chip(null, StatsUi.Mono(Times(world)), L10n.T("stats_world_setting"), Signed(world - 1f)));
            return row;
        }

        /// <summary>"7.5-15", or one number when both ends match.</summary>
        private static string Range(float lo, float hi) =>
            Mathf.Abs(hi - lo) < 0.05f ? StatsUi.Dec(lo) : StatsUi.Mono(Num(lo) + "-" + Num(hi));

        private delegate void ManagerMod(SEMan m, ref float v);
        private delegate void EffectMod(StatusEffect e, ref float v);

        /// <summary>
        /// A regen multiplier, as the game builds it: each status effect above 1x adds its bonus,
        /// each below 1x multiplies everything before it; Epic Loot adds after; some gear adds last.
        /// </summary>
        private static StatRow Regen(string label, Sprite icon, Player p, List<StatusEffect> effects,
            List<EpicLootBridge.Effect> el, string enchant, string[] extras, ManagerMod all, EffectMod one, float gearAdd,
            List<ItemDrop.ItemData> gear)
        {
            float total = 1f;
            all(p.GetSEMan(), ref total);
            total += gearAdd;
            var row = new StatRow { Icon = icon, Label = label };
            row.Value = StatsUi.Pct(total - 1f);
            row.ValueColor = Signed(total - 1f);
            row.Tip = L10n.T("stats_regen_tip");
            float fromEffects = 1f;
            foreach (var se in effects)
            {
                float alone = 1f;
                one(se, ref alone);
                one(se, ref fromEffects);
                if (Mathf.Abs(alone - 1f) < 0.005f)
                    continue;
                string text = alone >= 1f ? StatsUi.Pct(alone - 1f) : StatsUi.Mono("×" + alone.ToString("0.##", L10n.Culture));
                row.Chips.Add(Chip(se.m_icon, text, EffectName(se) + (alone < 1f ? "\n" + L10n.T("stats_multiplies") : ""),
                    Signed(alone - 1f)));
            }
            float known = fromEffects + AddEnchantChips(row, el, enchant, 0.01f, v => StatsUi.Pct(v));
            if (gear != null)
            {
                foreach (var item in gear)
                {
                    known += item.m_shared.m_eitrRegenModifier;
                    row.Chips.Add(Chip(item.GetIcon(), StatsUi.Pct(item.m_shared.m_eitrRegenModifier), ItemName(item),
                        Signed(item.m_shared.m_eitrRegenModifier)));
                }
            }
            AddRest(row, total - known, v => StatsUi.Pct(v), 0.01f, false, el, extras);
            return row;
        }

        // ------------------------------------------------------------------ movement and carrying

        private static readonly (string field, string token, string english, Skills.SkillType icon)[] StaminaUses =
        {
            ("m_jumpStaminaModifier", "$se_jumpstamina", "Jump stamina usage", Skills.SkillType.Jump),
            ("m_attackStaminaModifier", "$se_attackstamina", "Attack stamina usage", Skills.SkillType.Swords),
            ("m_blockStaminaModifier", "$se_blockstamina", "Block stamina cost", Skills.SkillType.Blocking),
            ("m_dodgeStaminaModifier", "$se_dodgestamina", "Dodge stamina usage", Skills.SkillType.Run),
            ("m_swimStaminaModifier", "$se_swimstamina", "Swim stamina usage", Skills.SkillType.Swim),
            ("m_sneakStaminaModifier", "$se_sneakstamina", "Sneak stamina usage", Skills.SkillType.Sneak),
        };

        private static StatSection Movement(Player p, List<ItemDrop.ItemData> gear, List<StatusEffect> effects,
            List<EpicLootBridge.Effect> el)
        {
            var s = new StatSection { Title = L10n.T("stats_movement") };
            var run = StatsUi.SkillIcon(Skills.SkillType.Run);

            // Gear's movement modifier (Epic Loot's included) scales jogging by 1x and running by 1.5x;
            // status effects then add to the result.
            float eq = p.GetEquipmentMovementModifier();
            float fromEffects = 0f;
            var seChips = new List<StatChip>();
            foreach (var se in effects)
            {
                float v = 1f;
                se.ModifySpeed(1f, ref v, p, Vector3.zero);
                if (Mathf.Abs(v - 1f) < 0.005f)
                    continue;
                fromEffects += v - 1f;
                seChips.Add(Chip(se.m_icon, StatsUi.Pct(v - 1f), EffectName(se), Signed(v - 1f)));
            }

            var jog = new StatRow { Icon = run, Label = L10n.Game("$item_movement_modifier", "Movement speed") };
            float jogFactor = (1f + eq) * (1f + fromEffects);
            jog.Value = StatsUi.Pct(jogFactor - 1f);
            jog.ValueColor = Signed(jogFactor - 1f);
            float known = 0f;
            foreach (var item in gear)
            {
                float v = item.m_shared.m_movementModifier;
                float ench = el.Where(e => e.Item == item && e.Socket == null && e.Type == "ModifyMovementSpeed").Sum(e => e.Value) * 0.01f;
                if (Mathf.Abs(v + ench) < 0.0001f)
                    continue;
                known += v + ench;
                jog.Chips.Add(Chip(item.GetIcon(), StatsUi.Pct(v + ench), ItemName(item), Signed(v + ench)));
            }
            // Socketed shardstones and set bonuses, each on its own.
            foreach (var e in el.Where(e => (e.Item == null || e.Socket != null) && e.Type == "ModifyMovementSpeed"))
            {
                float v = e.Value * 0.01f;
                if (Mathf.Abs(v) < 0.0001f)
                    continue;
                known += v;
                jog.Chips.Add(Chip(SourceIcon(e), StatsUi.Pct(v), SourceTip(e), Signed(v)));
            }
            AddRest(jog, eq - known, v => StatsUi.Pct(v), 0.005f, false, el, MovementExtras);
            jog.Chips.AddRange(seChips);
            s.Rows.Add(jog);

            var sprint = new StatRow { Icon = run, Label = L10n.Game("$skill_run", "Run") };
            float skill = RunFactor(p) * 0.25f;
            float runFactor = (1f + skill) * (1f + eq * 1.5f) * (1f + fromEffects);
            sprint.Value = StatsUi.Pct(runFactor - 1f);
            sprint.ValueColor = Signed(runFactor - 1f);
            if (skill > 0.001f)
                sprint.Chips.Add(Chip(run, StatsUi.Pct(skill), L10n.Game("$skill_run", "Run") + " (" + L10n.Game("$inventory_skills", "Skills") + ")", Signed(skill)));
            if (Mathf.Abs(eq) > 0.0001f)
                sprint.Chips.Add(Chip(ArmorIcon(), StatsUi.Pct(eq * 1.5f), L10n.T("stats_gear"), Signed(eq)));
            sprint.Chips.AddRange(seChips);
            s.Rows.Add(sprint);

            // Carrying.
            float max = p.GetMaxCarryWeight();
            var carry = new StatRow { Icon = WeightIcon(), Label = L10n.Game("$se_max_carryweight", "Max carry weight"), Value = StatsUi.Int(max) };
            carry.Chips.Add(Chip(WeightIcon(), StatsUi.Int(p.m_maxCarryWeight), L10n.T("stats_base")));
            float carryKnown = p.m_maxCarryWeight;
            foreach (var se in effects)
            {
                // From a high base, so a penalty is not clipped at zero.
                float limit = 1000f;
                se.ModifyMaxCarryWeight(1000f, ref limit);
                limit -= 1000f;
                if (Mathf.Abs(limit) < 0.5f)
                    continue;
                carryKnown += limit;
                carry.Chips.Add(Chip(se.m_icon, Flat(limit), EffectName(se), Signed(limit)));
            }
            carryKnown += AddEnchantChips(carry, el, "AddCarryWeight", 1f, Flat);
            float rate = Game.m_carryWeightRate;
            if (Mathf.Abs(rate - 1f) > 0.001f)
            {
                carry.Chips.Add(Chip(null, StatsUi.Mono("×" + rate.ToString("0.##", L10n.Culture)), L10n.T("stats_world_setting")));
                carryKnown *= rate;
            }
            AddRest(carry, max - carryKnown, Flat, 1f, false, el, CarryExtras);
            s.Rows.Add(carry);

            // Stamina costs, only those something changes. Lower is better.
            s.Rows.Add(RunStamina(p, gear, effects, eq, run));
            foreach (var (field, token, english, iconSkill) in StaminaUses)
            {
                var row = StaminaUse(p, gear, effects, field, token, english, StatsUi.SkillIcon(iconSkill));
                if (row != null)
                    s.Rows.Add(row);
            }
            s.Rows.RemoveAll(r => r == null);

            float heat = p.GetEquipmentHeatResistanceModifier();
            if (Mathf.Abs(heat) > 0.001f)
            {
                var row = new StatRow { Icon = StatsUi.EffectIcon("Burning"), Label = L10n.Game("$item_heat_modifier", "Heat resistance"),
                    Value = StatsUi.Pct(heat), ValueColor = Signed(heat) };
                foreach (var item in gear.Where(i => Mathf.Abs(i.m_shared.m_heatResistanceModifier) > 0.0001f))
                    row.Chips.Add(Chip(item.GetIcon(), StatsUi.Pct(item.m_shared.m_heatResistanceModifier), ItemName(item)));
                s.Rows.Add(row);
            }

            float fall = 1f;
            p.GetSEMan().ModifyFallDamage(1f, ref fall);
            if (Mathf.Abs(fall - 1f) > 0.005f)
            {
                var row = new StatRow { Icon = StatsUi.SkillIcon(Skills.SkillType.Jump), Label = L10n.Game("$item_falldamage", "Fall damage"),
                    Value = StatsUi.Pct(fall - 1f), ValueColor = Signed(fall - 1f, true) };
                foreach (var se in effects)
                {
                    float d = 1f;
                    se.ModifyFallDamage(1f, ref d);
                    if (Mathf.Abs(d - 1f) > 0.005f)
                        row.Chips.Add(Chip(se.m_icon, StatsUi.Pct(d - 1f), EffectName(se), Signed(d - 1f, true)));
                }
                s.Rows.Add(row);
            }
            return s;
        }

        /// <summary>
        /// Sprinting's stamina drain, built like Player.CheckRun: the Run skill takes up to half off,
        /// a movement penalty from gear adds, then gear's own run modifier, then status effects.
        /// </summary>
        private static StatRow RunStamina(Player p, List<ItemDrop.ItemData> gear, List<StatusEffect> effects, float eq, Sprite run)
        {
            float skill = Mathf.Lerp(1f, 0.5f, RunFactor(p));
            float runMod = p.GetEquipmentRunStaminaModifier();
            float se = 0f;
            var seChips = new List<StatChip>();
            foreach (var e in effects)
            {
                float v = 0f;
                e.ModifyRunStaminaDrain(1f, ref v, Vector3.zero);
                if (Mathf.Abs(v) < 0.005f)
                    continue;
                se += v;
                seChips.Add(Chip(e.m_icon, StatsUi.Pct(v), EffectName(e), Signed(v, true)));
            }
            float factor = skill * (1f - eq) * (1f + runMod) * (1f + se);
            var row = new StatRow { Icon = run, Label = L10n.Game("$se_runstamina", "Run stamina usage"),
                Value = StatsUi.Pct(factor - 1f), ValueColor = Signed(factor - 1f, true) };
            if (skill < 0.999f)
                row.Chips.Add(Chip(run, StatsUi.Pct(skill - 1f), L10n.Game("$skill_run", "Run") + " (" + L10n.Game("$inventory_skills", "Skills") + ")", Signed(skill - 1f, true)));
            if (Mathf.Abs(eq) > 0.0001f)
                row.Chips.Add(Chip(ArmorIcon(), StatsUi.Pct(-eq), L10n.Game("$item_movement_modifier", "Movement speed"), Signed(-eq, true)));
            float known = 0f;
            foreach (var item in gear.Where(i => Mathf.Abs(i.m_shared.m_runStaminaModifier) > 0.0001f))
            {
                known += item.m_shared.m_runStaminaModifier;
                row.Chips.Add(Chip(item.GetIcon(), StatsUi.Pct(item.m_shared.m_runStaminaModifier), ItemName(item), Signed(item.m_shared.m_runStaminaModifier, true)));
            }
            AddRest(row, runMod - known, v => StatsUi.Pct(v), 0.005f, true);
            row.Chips.AddRange(seChips);
            return Mathf.Abs(factor - 1f) < 0.005f && row.Chips.Count == 0 ? null : row;
        }

        /// <summary>The Run skill factor, read only when the character has the skill: asking the game creates it.</summary>
        private static float RunFactor(Player p) =>
            SkillXpBars.FindExisting(p.GetSkills(), Skills.SkillType.Run) != null ? p.GetSkillFactor(Skills.SkillType.Run) : 0f;

        private static readonly Dictionary<string, System.Reflection.FieldInfo> _fields = new Dictionary<string, System.Reflection.FieldInfo>();

        private static float SharedField(ItemDrop.ItemData item, string field)
        {
            if (!_fields.TryGetValue(field, out var fi))
                _fields[field] = fi = AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), field);
            return fi != null && fi.GetValue(item.m_shared) is float v ? v : 0f;
        }

        /// <summary>One stamina cost, the number the game's own tooltip shows: gear plus status effects.</summary>
        private static StatRow StaminaUse(Player p, List<ItemDrop.ItemData> gear, List<StatusEffect> effects,
            string field, string token, string english, Sprite icon)
        {
            float total;
            var m = p.GetSEMan();
            switch (field)
            {
                case "m_jumpStaminaModifier": total = p.GetEquipmentJumpStaminaModifier(); m.ModifyJumpStaminaUsage(1f, ref total, false); break;
                case "m_attackStaminaModifier": total = p.GetEquipmentAttackStaminaModifier(); m.ModifyAttackStaminaUsage(1f, ref total, false); break;
                case "m_blockStaminaModifier": total = p.GetEquipmentBlockStaminaModifier(); m.ModifyBlockStaminaUsage(1f, ref total, false); break;
                case "m_dodgeStaminaModifier": total = p.GetEquipmentDodgeStaminaModifier(); m.ModifyDodgeStaminaUsage(1f, ref total, false); break;
                case "m_swimStaminaModifier": total = p.GetEquipmentSwimStaminaModifier(); m.ModifySwimStaminaUsage(1f, ref total, false); break;
                case "m_sneakStaminaModifier": total = p.GetEquipmentSneakStaminaModifier(); m.ModifySneakStaminaUsage(1f, ref total, false); break;
                default: return null;
            }
            if (Mathf.Abs(total) < 0.005f)
                return null;
            var row = new StatRow { Icon = icon, Label = L10n.Game(token, english), Value = StatsUi.Pct(total), ValueColor = Signed(total, true) };
            float known = 0f;
            foreach (var item in gear)
            {
                float v = SharedField(item, field);
                if (Mathf.Abs(v) < 0.0001f)
                    continue;
                known += v;
                row.Chips.Add(Chip(item.GetIcon(), StatsUi.Pct(v), ItemName(item), Signed(v, true)));
            }
            foreach (var e in effects)
            {
                float v = 0f;
                switch (field)
                {
                    case "m_jumpStaminaModifier": e.ModifyJumpStaminaUsage(1f, ref v); break;
                    case "m_attackStaminaModifier": e.ModifyAttackStaminaUsage(1f, ref v); break;
                    case "m_blockStaminaModifier": e.ModifyBlockStaminaUsage(1f, ref v); break;
                    case "m_dodgeStaminaModifier": e.ModifyDodgeStaminaUsage(1f, ref v); break;
                    case "m_swimStaminaModifier": e.ModifySwimStaminaUsage(1f, ref v); break;
                    case "m_sneakStaminaModifier": e.ModifySneakStaminaUsage(1f, ref v); break;
                }
                if (Mathf.Abs(v) < 0.005f)
                    continue;
                known += v;
                row.Chips.Add(Chip(e.m_icon, StatsUi.Pct(v), EffectName(e), Signed(v, true)));
            }
            AddRest(row, total - known, v => StatsUi.Pct(v), 0.005f, true);
            return row;
        }

        // ------------------------------------------------------------------ armor

        private static StatSection Armor(Player p, List<StatusEffect> effects)
        {
            var s = new StatSection { Title = L10n.Game("$item_armor", "Armor") };
            float armor = p.GetBodyArmor();
            var row = new StatRow { Icon = ArmorIcon(), Label = L10n.Game("$item_armor", "Armor"), Value = StatsUi.Int(armor) };
            float known = 0f;
            foreach (var item in Pieces(p))
            {
                float a = item.GetArmor();
                if (a < 0.5f)
                    continue;
                known += a;
                row.Chips.Add(Chip(item.GetIcon(), StatsUi.Int(a), ItemName(item)));
            }
            foreach (var se in effects)
            {
                float add = 0f;
                se.ModifyArmorMods(ref add);
                float hundred = 100f;
                se.ModifyArmorMods(ref hundred);
                float mult = (100f + add) > 0f ? hundred / (100f + add) - 1f : 0f;
                if (Mathf.Abs(add) >= 0.5f)
                    row.Chips.Add(Chip(se.m_icon, Flat(add), EffectName(se), Signed(add)));
                if (Mathf.Abs(mult) >= 0.005f)
                    row.Chips.Add(Chip(se.m_icon, StatsUi.Pct(mult), EffectName(se), Signed(mult)));
            }
            s.Rows.Add(row);

            // What armor does to hits of a few sizes (the game's formula: past half your armor, a hit loses
            // your armor in full; smaller hits shrink faster). A small table: hit sizes over what is left.
            var hits = new StatRow
            {
                Icon = null, Label = L10n.T("stats_hit_after"), Tip = L10n.T("stats_hits_tip"),
                GridHead = L10n.T("stats_hit_size"), Grid = new List<(string, string, string)>(),
            };
            foreach (float hit in new[] { 25f, 50f, 100f, 200f })
            {
                float taken = HitData.DamageTypes.ApplyArmor(hit, armor);
                hits.Grid.Add((StatsUi.Int(hit), StatsUi.Int(taken), L10n.T("stats_hit_tip", StatsUi.Int(hit), StatsUi.Int(taken))));
            }
            s.Rows.Add(hits);
            return s;
        }

        private static IEnumerable<ItemDrop.ItemData> Pieces(Player p)
        {
            foreach (var item in new[] { _chest(p), _legs(p), _helmet(p), _shoulder(p) })
                if (item != null)
                    yield return item;
        }

        // ------------------------------------------------------------------ resistances

        private static readonly int[] ResistTypes = { Dmg.Blunt, Dmg.Slash, Dmg.Pierce, Dmg.Fire, Dmg.Frost, Dmg.Lightning, Dmg.Poison, Dmg.Spirit };

        internal static float Multiplier(HitData.DamageModifier m)
        {
            switch (m)
            {
                case HitData.DamageModifier.Resistant: return 0.5f;
                case HitData.DamageModifier.VeryResistant: return 0.25f;
                case HitData.DamageModifier.SlightlyResistant: return 0.75f;
                case HitData.DamageModifier.Weak: return 1.5f;
                case HitData.DamageModifier.VeryWeak: return 2f;
                case HitData.DamageModifier.SlightlyWeak: return 1.25f;
                case HitData.DamageModifier.Immune:
                case HitData.DamageModifier.Ignore: return 0f;
                default: return 1f;
            }
        }

        private static string ModifierWord(HitData.DamageModifier m)
        {
            switch (m)
            {
                case HitData.DamageModifier.Resistant: return L10n.Game("$inventory_resistant", "Resistant");
                case HitData.DamageModifier.VeryResistant: return L10n.Game("$inventory_veryresistant", "Very resistant");
                case HitData.DamageModifier.SlightlyResistant: return L10n.Game("$inventory_slightlyresistant", "Slightly resistant");
                case HitData.DamageModifier.Weak: return L10n.Game("$inventory_weak", "Weak");
                case HitData.DamageModifier.VeryWeak: return L10n.Game("$inventory_veryweak", "Very weak");
                case HitData.DamageModifier.SlightlyWeak: return L10n.Game("$inventory_slightlyweak", "Slightly weak");
                case HitData.DamageModifier.Immune: return L10n.Game("$inventory_immune", "Immune");
                default: return "";
            }
        }

        private sealed class ModSource
        {
            public string Name;
            public Sprite Icon;
            public HitData.DamageModifiers Own;   // what this source alone sets, from Normal
        }

        /// <summary>
        /// Resistances follow the game's rule (HitData.DamageModifiers.Apply): pieces of armor in
        /// order (chest, legs, helmet, cape), then status effects; each one replaces the current
        /// value unless the current one is stronger of its kind, and a weakness never replaces a
        /// resistance. So they do not add up: the one left standing counts and the rest are greyed.
        /// Epic Loot's percentages do add up, and come off before the game's modifier and armor.
        /// </summary>
        private static StatSection Resistances(Player p, List<StatusEffect> effects, List<EpicLootBridge.Effect> el)
        {
            var s = new StatSection
            {
                Title = L10n.T("stats_resist"), ValueHead = L10n.T("stats_col_taken"),
                // The second sentence is about Epic Loot's resistances: only said when it is installed.
                Note = L10n.T(EpicLootBridge.Present ? "stats_resist_note_el" : "stats_resist_note"),
            };

            // Walk the game's order and remember which source set each type last.
            var sources = new List<ModSource>();
            var mods = p.m_damageModifiers.Clone();
            var winner = new int[Dmg.Count];
            for (int i = 0; i < winner.Length; i++)
                winner[i] = -1;
            foreach (var item in Pieces(p))
            {
                var own = new HitData.DamageModifiers();
                own.Apply(item.m_shared.m_damageModifiers);
                sources.Add(new ModSource { Name = ItemName(item), Icon = item.GetIcon(), Own = own });
                int index = sources.Count - 1;
                var list = item.m_shared.m_damageModifiers;
                var before = mods;
                mods.Apply(list);
                foreach (int t in ResistTypes)
                    if (mods.GetModifier(Dmg.GameTypes[t]) != before.GetModifier(Dmg.GameTypes[t]))
                        winner[t] = index;
            }
            foreach (var se in effects)
            {
                var own = new HitData.DamageModifiers();
                se.ModifyDamageMods(ref own);
                sources.Add(new ModSource { Name = EffectName(se), Icon = se.m_icon, Own = own });
                int index = sources.Count - 1;
                var before = mods;
                se.ModifyDamageMods(ref mods);
                foreach (int t in ResistTypes)
                    if (mods.GetModifier(Dmg.GameTypes[t]) != before.GetModifier(Dmg.GameTypes[t]))
                        winner[t] = index;
            }
            var final = p.GetDamageModifiers();

            foreach (int t in ResistTypes)
            {
                var mod = final.GetModifier(Dmg.GameTypes[t]);
                float vanilla = Multiplier(mod);
                float elFrac = EpicLootBridge.Resistance(p, t, out float uncapped);
                float taken = vanilla * (1f - elFrac);
                var row = new StatRow { Icon = StatsUi.TypeIcon(t), Label = Dmg.Name(t) };
                row.Value = mod == HitData.DamageModifier.Immune ? L10n.Game("$inventory_immune", "Immune") : StatsUi.Pct(taken - 1f);
                row.ValueColor = Signed(1f - taken);
                var tip = new StringBuilder();
                tip.Append(L10n.T("stats_you_take", StatsUi.Pct(taken, false)));
                if (mod != HitData.DamageModifier.Normal)
                    tip.Append("\n").Append(L10n.Game("$inventory_dmgmod", "Damage modifier")).Append(": ").Append(ModifierWord(mod));
                if (elFrac > 0f)
                    tip.Append("\nEpic Loot: ").Append(StatsUi.Pct(-elFrac));
                if (uncapped > elFrac + 0.001f)
                    tip.Append("\n").Append(L10n.T("stats_capped", StatsUi.Pct(-uncapped), StatsUi.Pct(-elFrac)));
                row.Tip = tip.ToString();

                bool matchesGame = mods.GetModifier(Dmg.GameTypes[t]) == mod;
                for (int i = 0; i < sources.Count; i++)
                {
                    var own = sources[i].Own.GetModifier(Dmg.GameTypes[t]);
                    if (own == HitData.DamageModifier.Normal || own == HitData.DamageModifier.Ignore)
                        continue;
                    bool counts = !matchesGame || winner[t] == i;
                    string text = own == HitData.DamageModifier.Immune ? ModifierWord(own) : StatsUi.Pct(Multiplier(own) - 1f);
                    string chipTip = $"{sources[i].Name}\n{ModifierWord(own)}" + (counts ? "" : "\n" + L10n.T("stats_no_effect"));
                    row.Chips.Add(new StatChip
                    {
                        Icon = sources[i].Icon, Text = counts ? text : $"<s>{text}</s>", Tip = chipTip, Dim = !counts,
                        Color = counts ? Signed(1f - Multiplier(own)) : StatsUi.Faint,
                    });
                }
                string ownType = EpicLootBridge.ResistEffect(t);
                string group = t >= Dmg.Fire && t <= Dmg.Spirit ? "AddElementalResistancePercentage" : "AddPhysicalResistancePercentage";
                AddEnchantChips(row, el, ownType, 0.01f, v => StatsUi.Pct(-v));
                AddEnchantChips(row, el, group, 0.01f, v => StatsUi.Pct(-v));
                s.Rows.Add(row);
            }
            return s;
        }

        // ------------------------------------------------------------------ effects

        private static StatSection Effects(List<StatusEffect> effects)
        {
            var s = new StatSection { Title = L10n.T("stats_effects") };
            foreach (var se in effects)
            {
                if (se.m_icon == null)
                    continue;
                var row = new StatRow { Icon = se.m_icon, Label = EffectName(se), LiveValue = true };
                if (se.m_ttl > 0f)
                    row.Value = StatsUi.Time(se.GetRemaningTime());
                row.ValueColor = StatsUi.Muted;
                row.Note = Summary(se);
                s.Rows.Add(row);
            }
            if (s.Rows.Any(r => !string.IsNullOrEmpty(r.Value)))
                s.ValueHead = L10n.T("stats_col_time");
            return s;
        }

        /// <summary>The effect's own tooltip, without its flavor sentence, on one line.</summary>
        private static string Summary(StatusEffect se)
        {
            string text;
            try { text = Loc(se.GetTooltipString() ?? ""); }
            catch { return ""; }
            var paragraphs = text.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            string body = paragraphs.Length > 1 ? string.Join("\n", paragraphs.Skip(1)) : text;
            var lines = body.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);
            return string.Join("   ", lines);
        }

        // ------------------------------------------------------------------ Epic Loot

        private static StatSection Enchantments(List<EpicLootBridge.Effect> el)
        {
            var s = new StatSection { Title = "Epic Loot", ChipsHead = L10n.T("stats_col_sources") };
            foreach (var group in el.GroupBy(e => e.Type))
            {
                float sum = group.Sum(e => e.Value);
                var row = new StatRow { Label = EpicLootBridge.Text(group.Key, sum) };
                var first = group.FirstOrDefault(e => e.Item != null);
                row.Icon = first.Item != null ? SourceIcon(first) : null;
                foreach (var e in group)
                    row.Chips.Add(Chip(SourceIcon(e), StatsUi.Dec(e.Value), SourceTip(e)));
                s.Rows.Add(row);
            }
            s.Rows.Sort((a, b) => string.Compare(Plain(a.Label), Plain(b.Label), StringComparison.CurrentCultureIgnoreCase));
            return s;
        }

        private static string Plain(string rich) => System.Text.RegularExpressions.Regex.Replace(rich ?? "", "<[^>]+>", "");

        // ------------------------------------------------------------------ icons

        internal static Sprite HeartIcon()
        {
            var hud = Hud.instance;
            var heart = hud != null && hud.m_healthPanel != null ? hud.m_healthPanel.Find("healthicon")?.GetComponent<UnityEngine.UI.Image>() : null;
            return heart != null ? heart.sprite : null;
        }

        internal static Sprite ArmorIcon()
        {
            var gui = InventoryGui.instance;
            var img = gui != null && gui.m_armor != null ? gui.m_armor.transform.parent?.Find("armor_icon")?.GetComponent<UnityEngine.UI.Image>() : null;
            return img != null ? img.sprite : null;
        }

        internal static Sprite WeightIcon()
        {
            var gui = InventoryGui.instance;
            var img = gui != null && gui.m_weight != null ? gui.m_weight.transform.parent?.Find("weight_icon")?.GetComponent<UnityEngine.UI.Image>() : null;
            return img != null ? img.sprite : null;
        }
    }
}
