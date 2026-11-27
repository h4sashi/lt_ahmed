// Append to the title's LIVE legacy CloudScript revision. Execute via ExecuteEntityCloudScript.
// The economy object must be writable only by the title (see Docs/DailyRewards.md).
(function () {
    "use strict";
    var objectName = "LtAhmedEconomyV1";
    var rewards = [20, 25, 30, 35, 40, 50, 100];
    var dayMs = 86400000;
    var operationWindowMs = 600000;

    function response(state, now, success, message, amount) {
        var today = new Date(now).toISOString().slice(0, 10);
        var claimedToday = state.lastClaimUtc >= today;
        var completed = state.totalClaims % rewards.length;
        // Keep day 7 visibly complete until the following UTC day.
        var claimedCount = claimedToday && completed === 0 && state.totalClaims > 0 ? 7 : completed;
        var currentDay = claimedToday ? Math.max(1, claimedCount) : completed + 1;
        return {
            Success: success, Message: message || "", Balance: state.balance,
            DailyCoins: rewards, CurrentDay: currentDay, ClaimedCount: claimedCount,
            CanClaim: !claimedToday, ClaimedAmount: amount || 0,
            ServerUtc: new Date(now).toISOString(),
            NextResetUtc: new Date(Math.floor(now / dayMs) * dayMs + dayMs).toISOString()
        };
    }

    function run(kind, args, context) {
        var player = context && context.currentEntity && context.currentEntity.Entity;
        if (!player || player.Type !== "title_player_account") throw "A player account is required.";
        var now = Date.now();
        if (kind !== "status") {
            if (!args || typeof args.requestId !== "string" || !/^[a-f0-9]{32}$/.test(args.requestId))
                throw "Invalid operation ID.";
            var issued = Date.parse(args.issuedUtc);
            if (!isFinite(issued) || issued > now + 30000 || issued < now - operationWindowMs)
                throw "Operation expired. Refresh your balance and try again.";
            if (kind === "spend" && (!NumberIsInteger(args.amount) || args.amount <= 0 || args.amount > 100000000))
                throw "Invalid purchase amount.";
        }
        for (var attempt = 0; attempt < 4; attempt++) {
            var loaded = entity.GetObjects({ Entity: player, EscapeObject: false });
            var existing = loaded.Objects && loaded.Objects[objectName];
            var state = existing ? existing.DataObject : {
                schema: 1, balance: 400, totalClaims: 0, lastClaimUtc: "", operations: []
            };
            if (!state || state.schema !== 1 || !NumberIsInteger(state.balance) || state.balance < 0 ||
                !NumberIsInteger(state.totalClaims) || state.totalClaims < 0 ||
                typeof state.lastClaimUtc !== "string" || !Array.isArray(state.operations))
                throw "Account economy data needs support. No changes were made.";
            if (kind === "status" && existing) return response(state, now, true);
            var amount = 0;
            if (kind !== "status") {
                var duplicate = state.operations.filter(function (op) { return op.id === args.requestId; })[0];
                if (duplicate) {
                    if (duplicate.kind !== kind) throw "Operation ID already used.";
                    return response(state, now, true, "Already processed.", duplicate.amount);
                }
                state.operations = state.operations.filter(function (op) { return op.expires >= now; });
                // Bound the object while retaining every receipt for the full retry window.
                if (state.operations.length >= 64)
                    return response(state, now, false, "Please wait a few minutes before trying again.");
                if (kind === "claim") {
                    if (!response(state, now, true).CanClaim)
                        return response(state, now, false, "Today's reward has already been claimed.");
                    amount = rewards[state.totalClaims % rewards.length];
                    state.totalClaims++;
                    state.lastClaimUtc = new Date(now).toISOString().slice(0, 10);
                } else if (kind === "spend") {
                    if (state.balance < args.amount) return response(state, now, false, "Not enough coins.");
                    amount = -args.amount;
                } else if (kind === "cash") {
                    // Existing cash pickups are worth 25; never accept a client-supplied grant amount.
                    amount = 25;
                }
                if (state.balance + amount > 2147483647) throw "Balance limit reached.";
                state.balance += amount;
                state.operations.push({ id: args.requestId, kind: kind, amount: amount,
                    expires: issued + operationWindowMs });
            }
            try {
                // Balance and claim progress commit together. Competing devices must reload and retry.
                entity.SetObjects({ Entity: player, ExpectedProfileVersion: loaded.ProfileVersion,
                    Objects: [{ ObjectName: objectName, DataObject: state }] });
                return response(state, now, true, kind === "claim" ? amount + " coins claimed." : "", amount);
            } catch (error) {
                var detail = JSON.stringify(error) + String(error);
                if (detail.indexOf("EntityProfileVersionMismatch") < 0 && detail.indexOf("1352") < 0 &&
                    detail.indexOf("ConcurrentEditError") < 0) throw error;
            }
        }
        throw "Your account changed on another device. Please try again.";
    }

    function NumberIsInteger(value) { return typeof value === "number" && isFinite(value) && Math.floor(value) === value; }
    handlers.GetDailyRewards = function (args, context) { return run("status", args, context); };
    handlers.ClaimDailyReward = function (args, context) { return run("claim", args, context); };
    handlers.SpendPlayerCoins = function (args, context) { return run("spend", args, context); };
    handlers.GrantGameplayCash = function (args, context) { return run("cash", args, context); };
}());
