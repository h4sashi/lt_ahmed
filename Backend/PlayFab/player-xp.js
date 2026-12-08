// Append alongside all existing legacy CloudScript handlers. Uses Client/ExecuteCloudScript.
// LtAhmedXPV1 must be title-writable only (same Object/SetObjects policy as the wallet).
(function () {
    "use strict";
    var key = "PlayerProgressionV1", objectName = "LtAhmedXPV1";
    // Approved first-win policy: permanent identity, never current build/list position.
    var firstWinXP = { LTA_001: 50, LTA_002: 100, LTA_003: 150, LTA_004: 200,
        LTA_005: 250, LTA_006: 300, LTA_007: 350, LTA_008: 400,
        LTA_009: 450, LTA_010: 500, LTA_011: 550, LTA_012: 600 };
    var release = ["LTA_001", "LTA_002", "LTA_003", "LTA_004", "LTA_005", "LTA_006",
        "LTA_007", "LTA_008", "LTA_009", "LTA_010", "LTA_012"];
    var replayXP = 15;
    function owns(object, property) { return Object.prototype.hasOwnProperty.call(object, property); }
    function integer(n) { return typeof n === "number" && isFinite(n) && Math.floor(n) === n; }
    function guid(n) { return typeof n === "string" && /^[a-f0-9]{32}$/.test(n); }
    function map(n) { return n && typeof n === "object" && !Array.isArray(n); }
    function validateProfile(record, playerId) {
        if (!record || record.schemaVersion !== 1 || record.playerId !== playerId ||
            !integer(record.xp) || record.xp < 0 || record.xp > 2147483647)
            throw "Invalid or unsupported player XP data. Progress was not reset.";
    }
    function validate(state, playerId) {
        if (!state || state.schemaVersion !== 2 || state.playerId !== playerId ||
            !integer(state.xp) || state.xp < 0 || state.xp > 2147483647 ||
            !integer(state.revision) || state.revision < 1 || !map(state.completed) || !map(state.streams))
            throw "Invalid XP ledger. No progress was reset.";
        Object.keys(state.completed).forEach(function (id) {
            if (!owns(firstWinXP, id) || state.completed[id] !== true) throw "Invalid mission ledger.";
        });
        Object.keys(state.streams).forEach(function (id) {
            var receipt = state.streams[id];
            if (!guid(id) || !receipt || receipt.streamId !== id || receipt.playerId !== playerId ||
                !integer(receipt.sequence) || receipt.sequence <= 0 || receipt.sequence > 9007199254740991 ||
                !guid(receipt.attemptId) || !owns(firstWinXP, receipt.missionId) ||
                (receipt.xpAwarded !== replayXP && receipt.xpAwarded !== firstWinXP[receipt.missionId]) ||
                receipt.confirmed !== true) throw "Invalid XP receipt ledger.";
        });
    }
    function profile(state) {
        return { schemaVersion: 1, playerId: state.playerId, xp: state.xp, revision: state.revision };
    }
    function project(state) {
        // Display projection only; never used for calculations once the ledger exists.
        try {
            var values = {}; values[key] = JSON.stringify(profile(state));
            server.UpdateUserReadOnlyData({ PlayFabId: state.playerId, Permission: "Private", Data: values });
            return true;
        } catch (error) { return false; }
    }
    function run(args, claim) {
        if (typeof currentPlayerId !== "string" || !currentPlayerId) throw "An authenticated player is required.";
        // Resolve identity on the server, ignoring all client player/entity identifiers.
        var account = server.GetUserAccountInfo({ PlayFabId: currentPlayerId });
        var player = account && account.UserInfo && account.UserInfo.TitleInfo && account.UserInfo.TitleInfo.TitlePlayerAccount;
        if (!player || player.Type !== "title_player_account" || !player.Id) throw "Player entity unavailable.";
        if (claim && (!args || !guid(args.streamId) || !guid(args.attemptId) ||
            !integer(args.sequence) || args.sequence <= 0 || args.sequence > 9007199254740991 ||
            release.indexOf(args.missionId) < 0)) throw "Invalid mission XP request.";
        for (var attempt = 0; attempt < 4; attempt++) {
            var loaded = entity.GetObjects({ Entity: player, EscapeObject: false });
            var existing = loaded.Objects && loaded.Objects[objectName], state;
            if (existing) { state = existing.DataObject; validate(state, currentPlayerId); }
            else {
                var legacy = server.GetUserReadOnlyData({ PlayFabId: currentPlayerId, Keys: [key] });
                var entry = legacy.Data && legacy.Data[key], xp = 0;
                if (entry) { var old = JSON.parse(entry.Value); validateProfile(old, currentPlayerId); xp = old.xp; }
                state = { schemaVersion: 2, playerId: currentPlayerId, xp: xp, revision: 1, completed: {}, streams: {} };
            }
            var receipt = null, changed = !existing;
            if (claim) {
                var previous = state.streams[args.streamId];
                if (previous && args.sequence < previous.sequence) {
                    // Watermarks never expire: an old request cannot become another replay reward.
                    receipt = { playerId: currentPlayerId, streamId: args.streamId, sequence: args.sequence,
                        attemptId: args.attemptId, missionId: args.missionId, confirmed: false, xpAwarded: -1 };
                } else if (previous && args.sequence === previous.sequence) {
                    if (previous.attemptId !== args.attemptId || previous.missionId !== args.missionId)
                        throw "XP sequence collision. No reward was granted.";
                    receipt = previous;
                } else {
                    Object.keys(state.streams).forEach(function (id) {
                        if (state.streams[id].attemptId === args.attemptId) throw "Attempt already has an XP receipt.";
                    });
                    var amount = owns(state.completed, args.missionId) ? replayXP : firstWinXP[args.missionId];
                    if (state.xp + amount > 2147483647) throw "XP balance limit reached.";
                    receipt = { playerId: currentPlayerId, streamId: args.streamId, sequence: args.sequence,
                        attemptId: args.attemptId, missionId: args.missionId, confirmed: true, xpAwarded: amount };
                    state.xp += amount;
                    state.completed[args.missionId] = true;
                    state.streams[args.streamId] = receipt;
                    state.revision++;
                    changed = true;
                }
            }
            if (changed) {
                try {
                    // XP, first completion and permanent stream watermark commit in one CAS transaction.
                    entity.SetObjects({ Entity: player, ExpectedProfileVersion: loaded.ProfileVersion,
                        Objects: [{ ObjectName: objectName, DataObject: state }] });
                } catch (error) {
                    var detail = JSON.stringify(error) + String(error);
                    if (detail.indexOf("EntityProfileVersionMismatch") < 0 && detail.indexOf("1352") < 0 &&
                        detail.indexOf("ConcurrentEditError") < 0) throw error;
                    continue;
                }
            }
            var projected = project(state);
            return claim ? { profile: profile(state), receipt: receipt, projectionPending: !projected } : profile(state);
        }
        throw "XP changed on another device. Please retry.";
    }
    handlers.GetPlayerXP = function () { return run(null, false); };
    handlers.InitializePlayerXP = function () { return run(null, false); }; // Existing login compatibility.
    handlers.ClaimMissionXP = function (args) { return run(args, true); };
}());
