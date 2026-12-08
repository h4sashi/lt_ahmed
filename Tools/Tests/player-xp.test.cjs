// Local CloudScript contract tests; no PlayFab credentials or network calls.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const source = fs.readFileSync(path.join(__dirname, '../../Backend/PlayFab/player-xp.js'), 'utf8');
let checks = 0;
function check(name, test) { test(); checks++; console.log('PASS: ' + name); }
const guid = n => n.toString(16).padStart(32, '0');
const record = (xp, playerId = 'PLAYER_A', schemaVersion = 1) => JSON.stringify({ schemaVersion, playerId, xp });
function fixture(initial) {
    let playerId = 'PLAYER_A', beforeWrite, failWrite = false, failProjection = false;
    const accounts = new Map();
    function account(id) {
        if (!accounts.has(id)) accounts.set(id, { version: 0, state: null, data: {}, writes: 0 });
        return accounts.get(id);
    }
    if (initial !== undefined) account(playerId).data.PlayerProgressionV1 = { Value: initial };
    const context = { currentPlayerId: playerId, handlers: { ExistingHandler: () => 'untouched' }, server: {
        GetUserAccountInfo(request) {
            assert.equal(request.PlayFabId, context.currentPlayerId);
            return { UserInfo: { TitleInfo: { TitlePlayerAccount: { Id: request.PlayFabId, Type: 'title_player_account' } } } };
        },
        GetUserReadOnlyData(request) {
            assert.equal(request.PlayFabId, context.currentPlayerId);
            return { Data: structuredClone(account(request.PlayFabId).data) };
        },
        UpdateUserReadOnlyData(request) {
            if (failProjection) throw Error('Projection unavailable');
            assert.equal(request.Permission, 'Private');
            account(request.PlayFabId).data.PlayerProgressionV1 = { Value: request.Data.PlayerProgressionV1 };
        }
    }, entity: {
        GetObjects({ Entity }) {
            assert.equal(Entity.Id, context.currentPlayerId);
            const a = account(Entity.Id);
            return { ProfileVersion: a.version, Objects: a.state ? { LtAhmedXPV1: { DataObject: structuredClone(a.state) } } : {} };
        },
        SetObjects({ Entity, ExpectedProfileVersion, Objects }) {
            if (beforeWrite) { const hook = beforeWrite; beforeWrite = null; hook(); }
            if (failWrite) throw Error('Storage unavailable');
            const a = account(Entity.Id);
            if (a.version !== ExpectedProfileVersion) throw { error: 'EntityProfileVersionMismatch', errorCode: 1352 };
            a.state = structuredClone(Objects[0].DataObject); a.version++; a.writes++;
        }
    } };
    vm.createContext(context); vm.runInContext(source, context);
    return {
        context,
        initialize: args => context.handlers.InitializePlayerXP(args),
        get: () => context.handlers.GetPlayerXP(),
        claim: args => context.handlers.ClaimMissionXP(args),
        op: (sequence = 1, missionId = 'LTA_001', stream = 1, attempt = sequence) =>
            ({ streamId: guid(stream), sequence, attemptId: guid(1000 + attempt), missionId }),
        account: id => { playerId = id; context.currentPlayerId = id; },
        state: () => account(playerId).state,
        raw: () => account(playerId),
        conflict: hook => { beforeWrite = hook; },
        fail: value => { failWrite = value; },
        failProjection: value => { failProjection = value; }
    };
}
check('New authenticated profile initializes once and projects private read-only Player Data', () => {
    const f = fixture(); assert.equal(f.initialize().xp, 0); f.get();
    assert.equal(f.raw().writes, 1);
    assert.equal(JSON.parse(f.raw().data.PlayerProgressionV1.Value).xp, 0);
});
check('Existing read-only XP is imported once without loss', () => {
    const f = fixture(record(1234)); assert.equal(f.get().xp, 1234);
    f.raw().data.PlayerProgressionV1.Value = record(0);
    assert.equal(f.get().xp, 1234); assert.equal(JSON.parse(f.raw().data.PlayerProgressionV1.Value).xp, 1234);
});
check('First-win awards are 50 through 600 using permanent catalog identities', () => {
    const f = fixture(); let total = 0;
    for (let i = 1; i <= 12; i++) {
        if (i === 11) continue;
        const r = f.claim(f.op(i, 'LTA_' + String(i).padStart(3, '0')));
        total += i * 50;
        assert.equal(r.receipt.xpAwarded, i * 50); assert.equal(r.profile.xp, total);
    }
});
check('Every subsequent successful replay awards 15 XP', () => {
    const f = fixture(); f.claim(f.op());
    for (let i = 2; i <= 100; i++) assert.equal(f.claim(f.op(i)).receipt.xpAwarded, 15);
    assert.equal(f.get().xp, 50 + 99 * 15);
});
check('Duplicate request or lost response returns the same receipt without another reward', () => {
    const f = fixture(), op = f.op(); const first = f.claim(op); const second = f.claim(op);
    assert.equal(first.receipt.xpAwarded, 50); assert.equal(second.receipt.xpAwarded, 50);
    assert.equal(f.get().xp, 50); assert.equal(f.raw().writes, 1);
});
check('Old receipts cannot grant again after many newer completions; watermarks do not expire', () => {
    const f = fixture(), op = f.op(); f.claim(op);
    for (let i = 2; i <= 200; i++) f.claim(f.op(i));
    const total = f.get().xp, old = f.claim(op);
    assert.equal(old.receipt.confirmed, false); assert.equal(old.receipt.xpAwarded, -1);
    assert.equal(f.get().xp, total); assert.equal(Object.keys(f.state().streams).length, 1);
});
check('Sequence reuse with a different mission or attempt is rejected', () => {
    const f = fixture(); f.claim(f.op());
    assert.throws(() => f.claim(f.op(1, 'LTA_002')));
    assert.throws(() => f.claim(f.op(1, 'LTA_001', 1, 999)));
    assert.equal(f.get().xp, 50);
});
check('The latest attempt cannot be resubmitted using another sequence or device', () => {
    const f = fixture(); const op = f.op(); f.claim(op);
    assert.throws(() => f.claim({ ...op, sequence: 2 }));
    assert.throws(() => f.claim({ ...op, streamId: guid(2) }));
    assert.equal(f.get().xp, 50);
});
check('Client-supplied amount, replay status and target account are ignored', () => {
    const f = fixture();
    const r = f.claim({ ...f.op(), amount: 999999, xp: 999999, firstCompletion: false, playerId: 'VICTIM' });
    assert.equal(r.profile.playerId, 'PLAYER_A'); assert.equal(r.profile.xp, 50);
});
check('Unknown/disabled missions cannot earn XP', () => {
    const f = fixture();
    for (const mission of ['LTA_011', 'LTA_099', '__proto__', 'constructor', null])
        assert.throws(() => f.claim(f.op(1, mission)));
    assert.equal(f.state(), null);
});
check('Malformed stream, attempt and sequence cannot mutate XP', () => {
    const f = fixture();
    for (const change of [{ streamId: 'x' }, { attemptId: 'x' }, { sequence: 0 }, { sequence: -1 }, { sequence: 1.5 }, { sequence: '1' }, { sequence: 9007199254740992 }])
        assert.throws(() => f.claim({ ...f.op(), ...change }));
    assert.equal(f.state(), null);
});
check('Two devices completing the same mission concurrently get one first-win and one replay', () => {
    const f = fixture(); let concurrent;
    f.conflict(() => { concurrent = f.claim(f.op(1, 'LTA_001', 2, 2)); });
    const r = f.claim(f.op());
    assert.equal(concurrent.receipt.xpAwarded, 50); assert.equal(r.receipt.xpAwarded, 15);
    assert.equal(f.get().xp, 65);
});
check('Duplicate concurrent request still grants exactly once', () => {
    const f = fixture(); const op = f.op(); f.conflict(() => f.claim(op));
    assert.equal(f.claim(op).receipt.xpAwarded, 50); assert.equal(f.get().xp, 50);
});
check('Concurrent initialization cannot overwrite an award', () => {
    const f = fixture(); f.conflict(() => f.claim(f.op()));
    assert.equal(f.initialize().xp, 50); assert.equal(f.get().xp, 50);
});
check('Different mission wins on competing devices preserve both awards', () => {
    const f = fixture(); f.conflict(() => f.claim(f.op(1, 'LTA_002', 2, 2)));
    f.claim(f.op()); assert.equal(f.get().xp, 150);
});
check('Failed ledger write grants no XP or completion and is safely retryable', () => {
    const f = fixture(); f.fail(true); assert.throws(() => f.claim(f.op())); assert.equal(f.state(), null);
    f.fail(false); assert.equal(f.claim(f.op()).profile.xp, 50);
});
check('Projection failure does not lose committed XP; status repairs it without another grant', () => {
    const f = fixture(); f.failProjection(true); const r = f.claim(f.op());
    assert.equal(r.projectionPending, true); assert.equal(r.receipt.xpAwarded, 50);
    f.failProjection(false); assert.equal(f.get().xp, 50);
    assert.equal(JSON.parse(f.raw().data.PlayerProgressionV1.Value).xp, 50);
    assert.equal(f.raw().writes, 1);
});
check('Accounts have separate first wins, balances and stream receipts', () => {
    const f = fixture(); f.claim(f.op()); f.account('PLAYER_B'); assert.equal(f.claim(f.op()).receipt.xpAwarded, 50);
    f.account('PLAYER_A'); assert.equal(f.get().xp, 50);
});
for (const [label, value] of [
    ['malformed', '{broken'], ['empty', ''], ['null', 'null'], ['future schema', record(40, 'PLAYER_A', 2)],
    ['wrong account', record(40, 'PLAYER_B')], ['negative', record(-1)], ['fractional', record(1.5)],
    ['numeric string', record('20')], ['overflow', record(2147483648)], ['missing XP', '{}']
]) check(label + ' existing data blocks migration without reset', () => {
    const f = fixture(value); assert.throws(() => f.get()); assert.equal(f.state(), null);
    assert.equal(f.raw().data.PlayerProgressionV1.Value, value);
});
check('A corrupt canonical ledger is never replaced by the display projection', () => {
    const f = fixture(); f.get(); f.state().schemaVersion = 99;
    assert.throws(() => f.get()); assert.throws(() => f.claim(f.op()));
    assert.equal(f.state().schemaVersion, 99);
});
check('XP overflow cannot modify completion or stream watermark', () => {
    const f = fixture(record(2147483647)); f.get(); assert.throws(() => f.claim(f.op()));
    assert.equal(f.get().xp, 2147483647); assert.equal(Object.keys(f.state().streams).length, 0);
});
check('Read failure does not fall back to destructive initialization', () => {
    const f = fixture(record(99)); f.context.server.GetUserReadOnlyData = () => { throw Error('offline'); };
    assert.throws(() => f.get()); assert.equal(f.state(), null);
});
check('Signed-out calls cannot create or modify XP', () => {
    const f = fixture(); f.account(null); assert.throws(() => f.get()); assert.throws(() => f.claim(f.op()));
});
check('Existing handlers are preserved, with no arbitrary GrantXP endpoint', () => {
    const f = fixture(); assert.equal(f.context.handlers.ExistingHandler(), 'untouched'); assert.equal(f.context.handlers.GrantXP, undefined);
});
console.log('PASS: ' + checks + ' backend checks; live deployment/account tests not run.');
