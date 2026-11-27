const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync('Backend/PlayFab/daily-rewards.js', 'utf8');
let passed = 0;
function test(name, callback) { callback(); passed++; console.log('PASS ' + name); }
function fixture() {
    let now = Date.parse('2026-11-27T23:59:59Z');
    const accounts = new Map();
    let id = 0, beforeWrite, failWrite = false;
    const context = { currentEntity: { Entity: { Id: 'player-a', Type: 'title_player_account' } } };
    class Clock extends Date { constructor(...args) { super(...(args.length ? args : [now])); } static now() { return now; } }
    const sandbox = { handlers: {}, Date: Clock, entity: {
        GetObjects({ Entity }) {
            const account = accounts.get(Entity.Id) || { version: 0, state: null };
            return { ProfileVersion: account.version, Objects: account.state ? { LtAhmedEconomyV1: { DataObject: structuredClone(account.state) } } : {} };
        },
        SetObjects({ Entity, ExpectedProfileVersion, Objects }) {
            if (beforeWrite) { const hook = beforeWrite; beforeWrite = null; hook(); }
            if (failWrite) throw new Error('Storage unavailable');
            const account = accounts.get(Entity.Id) || { version: 0, state: null };
            if (account.version !== ExpectedProfileVersion) throw { error: 'EntityProfileVersionMismatch', errorCode: 1352 };
            accounts.set(Entity.Id, { version: account.version + 1, state: structuredClone(Objects[0].DataObject) });
        }
    } };
    vm.runInNewContext(source, sandbox);
    return {
        call(name, args) { return sandbox.handlers[name](args, context); },
        op(extra = {}) { return { requestId: (++id).toString(16).padStart(32, '0'), issuedUtc: new Date(now).toISOString(), ...extra }; },
        advance(ms) { now += ms; },
        account(value) { context.currentEntity.Entity.Id = value; },
        type(value) { context.currentEntity.Entity.Type = value; },
        conflict(hook) { beforeWrite = hook; },
        fail(value) { failWrite = value; },
        state() { return accounts.get(context.currentEntity.Entity.Id)?.state; }
    };
}
test('400 signup coins initialize once per account', () => {
    const f = fixture(); assert.equal(f.call('GetDailyRewards').Balance, 400);
    assert.equal(f.call('GetDailyRewards').Balance, 400);
    f.account('player-b'); assert.equal(f.call('GetDailyRewards').Balance, 400);
});
test('exact seven-day rotation repeats, preserving missed days', () => {
    const f = fixture(); let expected = 400;
    for (let day = 0; day < 21; day++) {
        const amount = [20, 25, 30, 35, 40, 50, 100][day % 7];
        assert.equal(f.call('GetDailyRewards').CurrentDay, day % 7 + 1);
        const result = f.call('ClaimDailyReward', f.op()); expected += amount;
        assert.equal(result.Balance, expected); assert.equal(result.ClaimedAmount, amount);
        assert.equal(result.ClaimedCount, day % 7 + 1); assert.equal(result.CanClaim, false);
        f.advance((day % 3 === 0 ? 3 : 1) * 86400000);
    }
});
test('reset occurs at midnight UTC, not after 24 hours', () => {
    const f = fixture(); f.call('ClaimDailyReward', f.op());
    assert.equal(f.call('GetDailyRewards').CanClaim, false);
    f.advance(1000); const result = f.call('GetDailyRewards');
    assert.equal(result.CanClaim, true); assert.equal(result.CurrentDay, 2);
});
test('same-day repeated taps and lost responses grant once', () => {
    const f = fixture(), op = f.op();
    assert.equal(f.call('ClaimDailyReward', op).Balance, 420);
    assert.equal(f.call('ClaimDailyReward', op).Balance, 420);
    assert.equal(f.call('ClaimDailyReward', f.op()).Success, false);
    assert.equal(f.call('GetDailyRewards').Balance, 420);
});
test('claim cannot be replayed across UTC reset with same request ID', () => {
    const f = fixture(), op = f.op(); f.call('ClaimDailyReward', op); f.advance(1000);
    assert.equal(f.call('ClaimDailyReward', op).Balance, 420);
    assert.equal(f.call('GetDailyRewards').CanClaim, true);
});
test('competing devices claim through an optimistic write conflict', () => {
    const f = fixture(); f.call('GetDailyRewards');
    f.conflict(() => f.call('ClaimDailyReward', f.op()));
    assert.equal(f.call('ClaimDailyReward', f.op()).Success, false);
    assert.equal(f.state().balance, 420); assert.equal(f.state().totalClaims, 1);
});
test('concurrent account initialization cannot duplicate signup coins', () => {
    const f = fixture(); f.conflict(() => f.call('GetDailyRewards'));
    assert.equal(f.call('GetDailyRewards').Balance, 400);
});
test('failed writes grant neither coins nor claim progress', () => {
    const f = fixture(); f.call('GetDailyRewards'); f.fail(true);
    assert.throws(() => f.call('ClaimDailyReward', f.op()));
    assert.equal(f.state().balance, 400); assert.equal(f.state().totalClaims, 0);
    f.fail(false); assert.equal(f.call('ClaimDailyReward', f.op()).Balance, 420);
});
test('identity, grant size, rewards and date are server controlled', () => {
    const f = fixture(); const result = f.call('ClaimDailyReward', f.op({ amount: 999999, playFabId: 'victim', day: 7, date: '2099-01-01' }));
    assert.equal(result.Balance, 420); assert.equal(result.ClaimedAmount, 20);
    f.account('victim'); assert.equal(f.call('GetDailyRewards').Balance, 400);
    f.type('title'); assert.throws(() => f.call('GetDailyRewards'));
});
test('account balances and claim progress remain separate', () => {
    const f = fixture(); f.call('ClaimDailyReward', f.op()); f.account('b');
    assert.equal(f.call('GetDailyRewards').CanClaim, true); f.account('player-a');
    assert.equal(f.call('GetDailyRewards').CanClaim, false);
});
test('spending and cash pickups share the cloud reward balance', () => {
    const f = fixture(); f.call('ClaimDailyReward', f.op()); const purchase = f.op({ amount: 100 });
    assert.equal(f.call('SpendPlayerCoins', purchase).Balance, 320);
    assert.equal(f.call('SpendPlayerCoins', purchase).Balance, 320);
    assert.equal(f.call('GrantGameplayCash', f.op({ amount: 1000000 })).Balance, 345);
    assert.equal(f.call('SpendPlayerCoins', f.op({ amount: 1000 })).Success, false);
    for (const amount of [-1, 0, 0.5, '1', null, Infinity])
        assert.throws(() => f.call('SpendPlayerCoins', f.op({ amount })));
});
test('purchase and daily claim racing preserve both transactions', () => {
    const f = fixture(); f.call('GetDailyRewards');
    f.conflict(() => f.call('SpendPlayerCoins', f.op({ amount: 100 })));
    assert.equal(f.call('ClaimDailyReward', f.op()).Balance, 320);
});
test('invalid and expired retry IDs cannot mutate an account', () => {
    const f = fixture(), expired = f.op(); f.advance(600001);
    assert.throws(() => f.call('ClaimDailyReward', expired));
    assert.throws(() => f.call('ClaimDailyReward', f.op({ requestId: '__proto__' })));
    assert.throws(() => f.call('ClaimDailyReward', f.op({ issuedUtc: '2099-01-01T00:00:00Z' })));
});
test('receipt storage stays bounded without dropping valid retry IDs', () => {
    const f = fixture(), first = f.op(); f.call('GrantGameplayCash', first);
    for (let i = 1; i < 64; i++) f.call('GrantGameplayCash', f.op());
    assert.equal(f.call('GrantGameplayCash', f.op()).Success, false);
    assert.equal(f.call('GrantGameplayCash', first).Balance, 2000);
    assert.equal(f.state().operations.length, 64);
    f.advance(600001); assert.equal(f.call('GrantGameplayCash', f.op()).Balance, 2025);
    assert.equal(f.state().operations.length, 1);
});
console.log(`${passed} daily reward backend checks passed.`);
