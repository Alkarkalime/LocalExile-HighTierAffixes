using System.Net;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

namespace LocalExile.Mods.HighTierAffixes;

public sealed class HighTierAffixesMod : IMod
{
    sealed record SettingsModel(
        bool Enabled = true,
        int MinItemLevel = 80,
        int HighestTier = 1,
        int LowestTier = 3,
        bool ApplyToDropsAndLeagues = true,
        bool ApplyToCrafting = true,
        bool ApplyToGamble = true
    );

    readonly object _settingsLock = new();
    volatile SettingsModel _settings = new();
    ItemCatalog? _cachedCatalog;
    ItemRolls? _cachedRolls;

    public void Load(IModContext mod)
    {
        _settings = mod.Settings<SettingsModel>();
        string id = mod.Manifest.Id;

        Console.WriteLine($"[HighTierAffixes] Loaded! Enabled={_settings.Enabled}, MinIlvl={_settings.MinItemLevel}, Tiers=T{_settings.HighestTier}-T{_settings.LowestTier}, Gamble={_settings.ApplyToGamble}");

        // 1. Ground drops, chests, bosses, Genesis Tree (Wombgift) & other league drops
        GameEvents.GroundItemPreparing.Add(id, (player, item) =>
            _settings.ApplyToDropsAndLeagues ? UpgradeAffixes(player, item, Random.Shared) : item);

        // 2. Quest reward items
        GameEvents.RewardItem.Add(id, (player, _, item, _) =>
            _settings.ApplyToDropsAndLeagues ? UpgradeAffixes(player, item, Random.Shared) : item);

        // 3. Currency orbs & crafting bench
        GameEvents.CurrencyCrafted.Add(id, ctx =>
        {
            if (_settings.ApplyToCrafting && ctx.Result is { } crafted)
                ctx.Result = UpgradeAffixes(ctx.Player, crafted, ctx.Random);
        });

        // 4. Faustus gambling offers
        GameEvents.Gambles.Add(id, window =>
        {
            if (!_settings.Enabled || !_settings.ApplyToGamble)
                return;

            for (int i = 0; i < window.Offers.Count; i++)
            {
                var offer = window.Offers[i];
                var originalRoll = offer.Roll;
                window.Offers[i] = offer with
                {
                    Roll = rng =>
                    {
                        var rolled = originalRoll(rng);
                        return rolled is not null && _settings.Enabled && _settings.ApplyToGamble
                            ? UpgradeAffixes(window.Player, rolled, rng)
                            : rolled;
                    }
                };
            }
        });

        // Chat commands
        GameEvents.Command(id, "hta", "/hta - Show High Tier Affixes settings",
            (conn, _) => conn.Commands!.Reply(RenderStatus(_settings)));

        void RegisterToggle(string command, string label, Func<SettingsModel, bool> get, Func<SettingsModel, bool, SettingsModel> set)
        {
            GameEvents.Command(id, command, $"/{command} - Toggle {label}", (conn, args) =>
            {
                if (args.Length != 0) return conn.Commands!.Reply($"Usage: /{command}");
                if (!IsLocal(conn)) return conn.Commands!.Reply("Only a local connection can change server settings.");

                bool next;
                lock (_settingsLock)
                {
                    if (!mod.Lifetime.IsActive) return Task.CompletedTask;
                    next = !get(_settings);
                    var updated = set(_settings, next);
                    mod.SaveSettings(updated);
                    _settings = updated;
                }
                return conn.Commands!.Reply($"[High Tier Affixes] {label}: {State(next)}.");
            });
        }

        RegisterToggle("hta_toggle", "Mod Enabled", s => s.Enabled, (s, v) => s with { Enabled = v });
        RegisterToggle("hta_drops", "Drops & League Mechanics", s => s.ApplyToDropsAndLeagues, (s, v) => s with { ApplyToDropsAndLeagues = v });
        RegisterToggle("hta_craft", "Currency & Bench Crafting", s => s.ApplyToCrafting, (s, v) => s with { ApplyToCrafting = v });
        RegisterToggle("hta_gamble", "Faustus Gambling", s => s.ApplyToGamble, (s, v) => s with { ApplyToGamble = v });
        GameEvents.Command(id, "hta_ilvl", "/hta_ilvl <1-100> - Set minimum item level", (conn, args) =>
        {
            if (args.Length != 1 || !int.TryParse(args[0], out int ilvl) || ilvl < 1 || ilvl > 100)
                return conn.Commands!.Reply("Usage: /hta_ilvl <1-100> (e.g. /hta_ilvl 80)");
            if (!IsLocal(conn)) return conn.Commands!.Reply("Only a local connection can change server settings.");

            lock (_settingsLock)
            {
                if (!mod.Lifetime.IsActive) return Task.CompletedTask;
                var updated = _settings with { MinItemLevel = ilvl };
                mod.SaveSettings(updated);
                _settings = updated;
            }
            return conn.Commands!.Reply($"[High Tier Affixes] Minimum Item Level set to {ilvl}.");
        });

        GameEvents.Command(id, "hta_tiers", "/hta_tiers <min> [max] - Set allowed tier range (e.g. /hta_tiers 1 3)", (conn, args) =>
        {
            if (args.Length is < 1 or > 2)
                return conn.Commands!.Reply("Usage: /hta_tiers <min> [max] (e.g. /hta_tiers 1 3 or /hta_tiers 1)");
            if (!IsLocal(conn)) return conn.Commands!.Reply("Only a local connection can change server settings.");

            int high, low;
            if (args.Length == 1)
            {
                if (!int.TryParse(args[0], out int single) || single < 1 || single > 15)
                    return conn.Commands!.Reply("Tier must be between 1 and 15.");
                high = 1;
                low = single;
            }
            else
            {
                if (!int.TryParse(args[0], out int a) || !int.TryParse(args[1], out int b)
                    || a < 1 || a > 15 || b < 1 || b > 15)
                    return conn.Commands!.Reply("Tiers must be between 1 and 15 (e.g. /hta_tiers 1 3).");
                high = Math.Min(a, b);
                low = Math.Max(a, b);
            }

            lock (_settingsLock)
            {
                if (!mod.Lifetime.IsActive) return Task.CompletedTask;
                var updated = _settings with { HighestTier = high, LowestTier = low };
                mod.SaveSettings(updated);
                _settings = updated;
            }
            return conn.Commands!.Reply($"[High Tier Affixes] Allowed tiers set to T{high}-T{low}.");
        });

        GameEvents.Command(id, "hta_reset", "/hta_reset - Reset all settings to defaults", (conn, args) =>
        {
            if (args.Length != 0) return conn.Commands!.Reply("Usage: /hta_reset");
            if (!IsLocal(conn)) return conn.Commands!.Reply("Only a local connection can change server settings.");

            SettingsModel defaults;
            lock (_settingsLock)
            {
                if (!mod.Lifetime.IsActive) return Task.CompletedTask;
                defaults = new SettingsModel();
                mod.SaveSettings(defaults);
                _settings = defaults;
            }
            return conn.Commands!.Reply($"[High Tier Affixes] Settings reset to defaults (Enabled: {State(defaults.Enabled)}, ilvl: {defaults.MinItemLevel}, Tiers: T{defaults.HighestTier}-T{defaults.LowestTier}).");
        });
    }

    static bool IsLocal(Player conn) =>
        IPEndPoint.TryParse(conn.Connection.Remote, out var remote) && IPAddress.IsLoopback(remote.Address);

    static string State(bool value) => value ? "ON" : "OFF";

    static string RenderStatus(SettingsModel s) => string.Join('\n',
        "High Tier Affixes",
        $"Enabled: {State(s.Enabled)} (/hta_toggle)",
        $"Minimum Item Level: {s.MinItemLevel} (/hta_ilvl <1-100>)",
        $"Allowed Tiers: T{s.HighestTier}-T{s.LowestTier} (/hta_tiers <min> [max])",
        $"Drops & Leagues: {State(s.ApplyToDropsAndLeagues)} (/hta_drops)",
        $"Crafting: {State(s.ApplyToCrafting)} (/hta_craft)",
        $"Faustus Gamble: {State(s.ApplyToGamble)} (/hta_gamble)",
        "Reset all: /hta_reset");

    ItemRolls GetRolls(ItemCatalog catalog)
    {
        if (!ReferenceEquals(_cachedCatalog, catalog) || _cachedRolls is null)
        {
            _cachedCatalog = catalog;
            _cachedRolls = new ItemRolls(catalog);
        }
        return _cachedRolls;
    }

    Item UpgradeAffixes(Player player, Item item, Random random)
    {
        var settings = _settings;
        if (!settings.Enabled
            || item.ItemLevel < settings.MinItemLevel
            || item.Corrupted
            || item.Mirrored
            || item.Mods.Count == 0
            || item.Rarity is not (ItemRarity.Magic or ItemRarity.Rare))
        {
            return item;
        }

        var catalog = Game.ItemsFor(player);
        if (catalog.ByHash(item.TypeHash) is not { Supported: true } baseType)
            return item;

        var pool = GetRolls(catalog).Pool(baseType, item);
        if (pool.Count == 0)
            return item;

        int minTier = Math.Max(1, Math.Min(settings.HighestTier, settings.LowestTier));
        int maxTier = Math.Max(1, Math.Max(settings.HighestTier, settings.LowestTier));

        bool changed = false;
        var updatedMods = new List<ItemMod>(item.Mods.Count);

        foreach (var existing in item.Mods)
        {
            if (existing.Section != ModSection.Explicit
                || catalog.Mods.ByHash(existing.Hash) is not { } modDef
                || modDef.Families.Count == 0)
            {
                updatedMods.Add(existing);
                continue;
            }

            // Match affixes sharing at least one family and the same generation type (Prefix/Suffix)
            var sameFamily = pool
                .Where(entry => entry.Mod.GenerationType == modDef.GenerationType
                    && entry.Mod.Families.Any(f => modDef.Families.Contains(f)))
                .OrderByDescending(entry => entry.Mod.Level)
                .ToList();

            if (sameFamily.Count <= 1)
            {
                updatedMods.Add(existing);
                continue;
            }

            int startIndex = Math.Min(minTier - 1, sameFamily.Count - 1);
            int count = Math.Clamp(maxTier - minTier + 1, 1, sameFamily.Count - startIndex);
            var allowedTiers = sameFamily.Skip(startIndex).Take(count).ToList();

            if (allowedTiers.Any(t => t.Mod.Hash == modDef.Hash))
            {
                updatedMods.Add(existing);
                continue;
            }

            var picked = PickWeighted(allowedTiers, random);
            updatedMods.Add(picked.Roll(ModSection.Explicit, random));
            changed = true;
        }

        if (changed)
            Console.WriteLine($"[HighTierAffixes] Upgraded affixes on {baseType.Name} (ilvl {item.ItemLevel})");

        return changed ? item with { Mods = updatedMods } : item;
    }

    static ModCatalog.Mod PickWeighted(List<(ModCatalog.Mod Mod, int Weight)> entries, Random random)
    {
        long totalWeight = 0;
        for (int i = 0; i < entries.Count; i++)
            totalWeight += Math.Max(1, entries[i].Weight);

        long roll = random.NextInt64(totalWeight);
        long cumulative = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            cumulative += Math.Max(1, entries[i].Weight);
            if (roll < cumulative)
                return entries[i].Mod;
        }

        return entries[0].Mod;
    }
}
