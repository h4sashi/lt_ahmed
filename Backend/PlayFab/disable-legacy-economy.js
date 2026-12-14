// Append AFTER existing daily-rewards.js in the same revision. Preserve player-xp.js and all unrelated handlers.
// This does not redirect grants. Updated Unity builds call the session-authenticated Node API directly.
// Set server-only Title Internal Data SupabaseEconomyAuthority=maintenance during the freeze,
// then =supabase after reconciled cutover. Missing/legacy keeps the original handlers.
(function () {
    'use strict';
    ['GetDailyRewards', 'ClaimDailyReward', 'SpendPlayerCoins', 'GrantGameplayCash'].forEach(function (name) {
        var original = handlers[name];
        if (typeof original !== 'function') throw 'Install the existing economy handlers before the cutover guard.';
        handlers[name] = function (args, context) {
            var configuration = server.GetTitleInternalData({ Keys: ['SupabaseEconomyAuthority'] });
            var authority = configuration.Data && configuration.Data.SupabaseEconomyAuthority;
            if (authority === 'maintenance' || authority === 'supabase')
                throw 'Economy service updated. Please update Cold State and reconnect.';
            return original(args, context);
        };
    });
}());
