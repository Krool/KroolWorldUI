using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace KroolWorldUI.Features
{
    /// <summary>
    /// Settings, and which buffs count, for the buff reminder: a row in the food reminder's box
    /// (FoodCalloutHud) when the Forsaken power or a mead is about to run out, counting down until it
    /// ends. The game refuses a mead while its effect, or one of its category, is still on
    /// (Player.CanConsumeItem), so the row's end is the moment the next one can be drunk. Read-only.
    /// </summary>
    internal static class BuffReminder
    {
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> ForsakenPower;
        internal static ConfigEntry<bool> Meads;
        internal static ConfigEntry<float> ThresholdSeconds;
        internal static ConfigEntry<bool> Sound;
        internal static ConfigEntry<float> SoundVolume;

        private const string Section = "Buff Reminder";

        /// <summary>Shorter effects get no reminder: over before the reminder would be any use.</summary>
        private const float MinDuration = 60f;

        internal static void BindConfig(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", true,
                "Remind when the Forsaken power or a mead is about to run out. Shows in the food reminder's " +
                "box; place and size it under Food Reminder.");

            const string reminders = "Reminders";
            ForsakenPower = config.Bind(Section, "ForsakenPower", true,
                ConfigText.Desc("The boss power, yours or one a friend used near you.", group: reminders));
            Meads = config.Bind(Section, "Meads", true,
                ConfigText.Desc("Meads, and anything else you eat or drink for a buff of a minute or more.",
                    group: reminders));
            ThresholdSeconds = config.Bind(Section, "ThresholdSeconds", 30f,
                ConfigText.Desc("Seconds left when the reminder appears. It counts down until the buff ends.",
                    new AcceptableValueRange<float>(10f, 120f), reminders, step: 5f));

            const string sound = "Sound";
            Sound = config.Bind(Section, "Sound", true,
                ConfigText.Desc("A soft falling chime with each reminder.", group: sound));
            SoundVolume = config.Bind(Section, "SoundVolume", 0.35f,
                ConfigText.Desc("Chime volume, on top of the game's own volume.", new AcceptableValueRange<float>(0.05f, 1f),
                    sound, () => Sound.Value, "Sound is on", 0.05f));
        }

        /// <summary>Whether a status effect on the local player gets a reminder.</summary>
        internal static bool Watched(StatusEffect se, StatusEffect ownPower)
        {
            if (se == null || se.m_ttl <= 0f)
                return false;
            if (IsPower(se, ownPower))
                return ForsakenPower.Value;
            return Meads.Value && se.m_ttl >= MinDuration && !IsCooldown(se) && FromConsumable(se.NameHash());
        }

        /// <summary>
        /// A mead that restores health, stamina or eitr over a few seconds and then stays on as the
        /// cooldown before the next one (a minor healing mead heals for 10 s and stays 2 minutes). Its
        /// end is not a buff running out. Unset restore times mean the whole effect (SE_Stats.Setup).
        /// </summary>
        private static bool IsCooldown(StatusEffect se)
        {
            if (!(se is SE_Stats st))
                return false;
            float ttl = st.m_ttl;
            float restoreEnds = Mathf.Max(Window(st.m_healthOverTime, st.m_healthOverTimeDuration, ttl),
                Mathf.Max(Window(st.m_staminaOverTime, st.m_staminaOverTimeDuration, ttl),
                    Window(st.m_eitrOverTime, st.m_eitrOverTimeDuration, ttl)));
            return restoreEnds > 0f && restoreEnds < ttl - 1f;
        }

        private static float Window(float amount, float duration, float ttl) =>
            amount <= 0f ? 0f : duration > 0f ? duration : ttl;

        /// <summary>
        /// A Forsaken power: the player's own, or any GP_ effect, since using a power puts the user's
        /// power on every player within 10 m (Player.ActivateGuardianPower).
        /// </summary>
        private static bool IsPower(StatusEffect se, StatusEffect ownPower)
        {
            int hash = se.NameHash();
            if (ownPower != null && hash == ownPower.NameHash())
                return true;
            // Cached: Object.name makes a new string on every call, and this runs every frame.
            if (!_isPower.TryGetValue(hash, out bool power))
                _isPower[hash] = power = se.name.StartsWith("GP_", System.StringComparison.Ordinal);
            return power;
        }

        private static readonly Dictionary<int, bool> _isPower = new Dictionary<int, bool>();

        private static ObjectDB _db;
        private static readonly HashSet<int> _consumed = new HashSet<int>();

        /// <summary>Effects some item gives when consumed (meads, and modded drinks too), from ObjectDB.</summary>
        private static bool FromConsumable(int hash)
        {
            var db = ObjectDB.instance;
            if (db == null)
                return false;
            if (db != _db)
            {
                _db = db;
                _consumed.Clear();
                foreach (var prefab in db.m_items)
                {
                    if (prefab == null)
                        continue;
                    var drop = prefab.GetComponent<ItemDrop>();
                    if (drop == null || drop.m_itemData?.m_shared == null)
                        continue;
                    var se = drop.m_itemData.m_shared.m_consumeStatusEffect;
                    if (se != null)
                        _consumed.Add(se.NameHash());
                }
            }
            return _consumed.Contains(hash);
        }

        /// <summary>The player's own power's icon for the settings preview, else Eikthyr's.</summary>
        internal static Sprite SampleIcon()
        {
            StatusEffect se = null;
            var player = Player.m_localPlayer;
            if (player != null)
                player.GetGuardianPowerHUD(out se, out _);
            if (se == null && ObjectDB.instance != null)
                se = ObjectDB.instance.GetStatusEffect("GP_Eikthyr".GetStableHashCode());
            return se != null ? se.m_icon : null;
        }

        /// <summary>Two soft falling notes (A5 then E5): the food chime turned upside down.</summary>
        internal static AudioClip BuildChime() =>
            HudKit.Tone("KroolWorldUI_BuffChime", 0.42f,
                new HudKit.Note(880.00f, 0.00f, 0.30f), new HudKit.Note(659.25f, 0.11f, 0.31f));
    }
}
