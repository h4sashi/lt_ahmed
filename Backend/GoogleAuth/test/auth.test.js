const { test } = require('node:test');
const assert = require('node:assert/strict');
const { generateKeyPairSync } = require('node:crypto');
const jwt = require('jsonwebtoken');
const { createAuthApp, getConfigurationIssues, hash } = require('../auth-app');
const { publicKey, privateKey } = generateKeyPairSync('rsa', { modulusLength: 2048 });
const wrongKey = generateKeyPairSync('rsa', { modulusLength: 2048 }).privateKey;
const jwk = { ...publicKey.export({ format: 'jwk' }), kid: 'test-key', alg: 'RS256', use: 'sig' };

function fixture(options = {}) {
    let time = 1700000000000, nonce, exchanges = 0;
    const config = { clientId: 'test-client', clientSecret: 'test-secret', redirectUri: 'https://auth.example/auth/google/callback', connectionId: 'google-cold-state', ...options.config };
    const verifier = 'x'.repeat(43);
    const logs = [];
    const app = createAuthApp({ config, now: () => time, logger: { log: text => logs.push(text), error: text => logs.push(text) }, transport: {
        async post(url, form) {
            exchanges++;
            assert.equal(url, 'https://oauth2.googleapis.com/token');
            assert.equal(form.get('redirect_uri'), config.redirectUri);
            assert.equal(form.get('code_verifier').length, 43);
            if (options.exchangeError) throw Error('Provider error containing secrets');
            const claims = { iss: 'https://accounts.google.com', aud: config.clientId, sub: 'google-stable-subject',
                iat: time / 1000, exp: time / 1000 + 3600, nonce, email_verified: true, email: 'player@example.invalid', ...options.claims };
            return { data: { id_token: options.noToken ? undefined : jwt.sign(claims, options.wrongSignature ? wrongKey : privateKey, { algorithm: 'RS256', keyid: 'test-key' }) } };
        },
        async get(url) { assert.equal(url, 'https://www.googleapis.com/oauth2/v3/certs'); return { data: { keys: [jwk] } }; }
    }});
    async function call(method, path, { body = {}, query = {}, cookie, ip = 'test-ip' } = {}) {
        const route = app._router.stack.find(layer => layer.route?.path === path && layer.route.methods[method.toLowerCase()]);
        const req = { body, query, headers: { cookie }, ip };
        const res = { code: 200, headers: {}, status(code) { this.code = code; return this; },
            set(key, value) { this.headers[key] = value; return this; }, type() { return this; },
            cookie(name, value, settings) { this.cookieValue = `${name}=${value}`; this.cookieSettings = settings; return this; },
            clearCookie() { return this; }, redirect(code, value) { this.code = code; this.location = value; return this; },
            json(data) { this.data = data; return this; }, send(data) { this.data = data; return this; }, end() { return this; }
        };
        await route.route.stack[0].handle(req, res);
        return res;
    }
    async function start() {
        const created = await call('POST', '/auth/google/start', { body: { challenge: hash(verifier) } });
        assert.equal(created.code, 200);
        const state = created.data.state;
        const authorized = await call('GET', '/auth/google/authorize', { query: { state } });
        const url = new URL(authorized.location); nonce = url.searchParams.get('nonce');
        return { state, cookie: authorized.cookieValue, authorized, url };
    }
    const poll = state => call('POST', '/auth/google/poll', { body: { state, verifier } });
    const complete = flow => call('GET', '/auth/google/callback', { query: { state: flow.state, code: 'provider-code' }, cookie: flow.cookie });
    return { app, logs, call, start, poll, complete, advance: ms => { time += ms; }, exchanges: () => exchanges, verifier };
}

test('failed starts log configuration guidance without credentials and throttle repeated diagnostics', async () => {
    const f = fixture({ config: { clientSecret: 'PRIVATE-SECRET\n' } });
    const start = () => f.call('POST', '/auth/google/start', { body: { challenge: hash(f.verifier) } });
    assert.equal((await start()).code, 503);
    assert.ok(f.logs.some(line => line.includes('CLIENT_SECRET:')));
    assert.ok(!f.logs.join('\n').includes('PRIVATE-SECRET'));
    const count = f.logs.length;
    await start();
    assert.equal(f.logs.length, count);
    f.advance(60000);
    await start();
    assert.equal(f.logs.length, count * 2);
});
test('request logs include fixed routes and status while omitting OAuth data', async () => {
    const { EventEmitter } = require('node:events');
    const f = fixture();
    const middleware = f.app._router.stack.filter(layer => !layer.route && layer.name !== 'query' && layer.name !== 'expressInit')[0];
    for (const [method, path, status] of [['POST', '/auth/google/start', 503], ['GET', '/auth/google/callback', 400], ['POST', '/auth/google/poll', 200]]) {
        const res = new EventEmitter();
        res.statusCode = status;
        let nextCalled = false;
        middleware.handle({ method, path, originalUrl: path + '?code=PRIVATE-CODE&state=PRIVATE-STATE',
            headers: { cookie: 'PRIVATE-COOKIE' }, body: { verifier: 'PRIVATE-VERIFIER' } }, res, () => { nextCalled = true; });
        assert.ok(nextCalled);
        res.emit('finish');
        assert.ok(f.logs.at(-1).includes(`${method} ${path} HTTP=${status}`));
    }
    const res = new EventEmitter();
    middleware.handle({ method: 'GET', path: '/PRIVATE-PATH' }, res, () => {});
    res.emit('finish');
    assert.equal(f.logs.length, 3);
    assert.ok(!f.logs.join('\n').includes('PRIVATE-'));
});

test('start fails closed without configured PlayFab connection', async () => {
    const f = fixture({ config: { connectionId: '' } });
    assert.equal((await f.call('POST', '/auth/google/start', { body: { challenge: hash(f.verifier) } })).code, 503);
});
test('configuration failures identify only the invalid variable and keep sign-in unavailable', async () => {
    const good = { clientId: 'private-client-value', clientSecret: 'private-secret-value',
        redirectUri: 'https://auth.example/auth/google/callback', connectionId: 'google-cold-state' };
    for (const [field, name, values] of [
        ['clientId', 'CLIENT_ID', [undefined, '', ' ', ' private-client-value']],
        ['clientSecret', 'CLIENT_SECRET', [undefined, '', ' ', 'private-secret-value\n']],
        ['connectionId', 'PLAYFAB_GOOGLE_CONNECTION_ID', [undefined, '', 'google cold state', 'google-cold-state\n']],
        ['redirectUri', 'REDIRECT_URI', [undefined, '', '[https://auth.example/auth/google/callback](https://auth.example/auth/google/callback)',
            'http://auth.example/auth/google/callback', 'https://auth.example/wrong-path',
            'https://auth.example/auth/google/callback?extra=1', 'https://auth.example/auth/google/callback#fragment',
            'https://private-user:private-password@auth.example/auth/google/callback', ' https://auth.example/auth/google/callback']]
    ]) for (const value of values) {
        const config = { ...good, [field]: value };
        const issues = getConfigurationIssues(config);
        assert.equal(issues.length, 1);
        assert.ok(issues[0].startsWith(name + ':'));
        for (const secret of ['private-client-value', 'private-secret-value', 'private-user', 'private-password'])
            assert.ok(!issues.join('\n').includes(secret));
        const f = fixture({ config });
        const health = await f.call('GET', '/');
        assert.deepEqual(health.data, { service: 'Cold State Google authentication', ready: false });
        assert.equal((await f.call('POST', '/auth/google/start', { body: { challenge: hash(f.verifier) } })).code, 503);
    }
    assert.deepEqual(getConfigurationIssues(good), []);
    assert.equal((await fixture({ config: good }).call('GET', '/')).data.ready, true);
});
test('start validates the private polling challenge', async () => {
    assert.equal((await fixture().call('POST', '/auth/google/start', { body: { challenge: 'weak' } })).code, 400);
});
test('authorization binds state, nonce, PKCE and a secure browser cookie', async () => {
    const f = fixture(), flow = await f.start();
    assert.equal(flow.url.origin, 'https://accounts.google.com');
    assert.equal(flow.url.searchParams.get('scope'), 'openid email profile');
    assert.equal(flow.url.searchParams.get('code_challenge_method'), 'S256');
    assert.equal(flow.url.searchParams.get('nonce').length, 43);
    assert.deepEqual(flow.authorized.cookieSettings, { secure: true, httpOnly: true, sameSite: 'lax', path: '/auth/google', maxAge: 300000 });
    assert.equal((await f.call('GET', '/auth/google/authorize', { query: { state: flow.state } })).code, 400);
});
test('unregistered state and missing browser cookie cannot exchange an OAuth code', async () => {
    const f = fixture(), flow = await f.start();
    assert.equal((await f.call('GET', '/auth/google/callback', { query: { state: 'a'.repeat(43), code: 'stolen' } })).code, 400);
    assert.equal((await f.call('GET', '/auth/google/callback', { query: { state: flow.state, code: 'stolen' } })).code, 400);
    assert.equal(f.exchanges(), 0);
});
test('only the originating client can consume the verified token, exactly once', async () => {
    const f = fixture(), flow = await f.start();
    assert.equal((await f.poll(flow.state)).data.status, 'pending');
    assert.equal((await f.complete(flow)).code, 200);
    assert.equal((await f.call('POST', '/auth/google/poll', { body: { state: flow.state, verifier: 'z'.repeat(43) } })).code, 404);
    const response = await f.poll(flow.state);
    assert.equal(response.data.status, 'complete'); assert.equal(response.data.connectionId, 'google-cold-state');
    assert.equal(jwt.decode(response.data.idToken).sub, 'google-stable-subject');
    assert.equal((await f.poll(flow.state)).code, 404);
    assert.equal((await f.complete(flow)).code, 400);
    assert.equal(f.exchanges(), 1);
});
for (const [label, options] of Object.entries({
    'invalid signature': { wrongSignature: true }, 'wrong audience': { claims: { aud: 'another-client' } },
    'wrong issuer': { claims: { iss: 'https://attacker.invalid' } }, 'wrong nonce': { claims: { nonce: 'other-flow' } },
    'expired token': { claims: { exp: 1699999000 } }, 'missing token': { noToken: true },
    'wrong authorized party': { claims: { azp: 'another-client' } }, 'missing stable subject': { claims: { sub: '' } },
    'provider failure': { exchangeError: true }
})) test(label + ' never returns an identity credential', async () => {
    const f = fixture(options), flow = await f.start();
    const callback = await f.complete(flow);
    assert.equal(callback.code, 502);
    assert.ok(!callback.data.includes('provider-code') && !callback.data.includes('test-secret'));
    const response = await f.poll(flow.state);
    assert.equal(response.data.status, 'failed'); assert.equal(response.data.idToken, undefined);
});
test('OAuth cancellation is recoverable and exposes no credential', async () => {
    const f = fixture(), flow = await f.start();
    await f.call('GET', '/auth/google/callback', { query: { state: flow.state, error: 'access_denied' }, cookie: flow.cookie });
    assert.equal((await f.poll(flow.state)).data.status, 'failed'); assert.equal(f.exchanges(), 0);
});
test('expired handoffs cannot be polled or completed', async () => {
    const f = fixture(), flow = await f.start(); f.advance(300001);
    assert.equal((await f.poll(flow.state)).code, 404); assert.equal((await f.complete(flow)).code, 400);
});
test('cancellation requires the polling verifier', async () => {
    const f = fixture(), flow = await f.start();
    await f.call('POST', '/auth/google/cancel', { body: { state: flow.state, verifier: 'z'.repeat(43) } });
    assert.equal((await f.poll(flow.state)).data.status, 'pending');
    await f.call('POST', '/auth/google/cancel', { body: { state: flow.state, verifier: f.verifier } });
    assert.equal((await f.poll(flow.state)).code, 404);
});
test('old profile-only handoff is retired', async () => {
    assert.equal((await fixture().call('GET', '/getProfile')).code, 410);
});
test('start requests are rate limited', async () => {
    const f = fixture();
    for (let i = 0; i < 30; i++) assert.equal((await f.call('POST', '/auth/google/start', { body: { challenge: hash(f.verifier) } })).code, 200);
    assert.equal((await f.call('POST', '/auth/google/start', { body: { challenge: hash(f.verifier) } })).code, 429);
});
