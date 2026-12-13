const express = require('express');
const axios = require('axios');
const jwt = require('jsonwebtoken');
const { randomBytes, createHash, timingSafeEqual, createPublicKey } = require('node:crypto');
const hash = value => createHash('sha256').update(value).digest('base64url');
const equal = (a, b) => typeof a === 'string' && typeof b === 'string' && a.length === b.length && timingSafeEqual(Buffer.from(a), Buffer.from(b));
const safe = value => String(value).replace(/[&<>"']/g, char => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[char]));
const message = 'Google could not complete sign-in. Return to Cold State and try again.';
const opaque = value => typeof value === 'string' && /^[A-Za-z0-9_-]{43}$/.test(value);

function environmentConfig() {
    return {
        clientId: process.env.CLIENT_ID, clientSecret: process.env.CLIENT_SECRET,
        redirectUri: process.env.REDIRECT_URI, connectionId: process.env.PLAYFAB_GOOGLE_CONNECTION_ID
    };
}

// Return fixed diagnostic text only. Never include credential values in logs or responses.
function getConfigurationIssues(config = environmentConfig()) {
    const issues = [];
    const cleanValue = value => typeof value === 'string' && value.length > 0 && value === value.trim();
    if (!cleanValue(config.clientId)) issues.push('CLIENT_ID: missing, empty, or surrounding whitespace');
    if (!cleanValue(config.clientSecret)) issues.push('CLIENT_SECRET: missing, empty, or surrounding whitespace');
    if (!cleanValue(config.connectionId) || !/^[A-Za-z0-9_-]{1,100}$/.test(config.connectionId))
        issues.push('PLAYFAB_GOOGLE_CONNECTION_ID: missing or invalid; use letters, numbers, underscores, or hyphens');
    let validRedirect = false;
    try {
        const redirect = new URL(config.redirectUri);
        validRedirect = cleanValue(config.redirectUri) && redirect.protocol === 'https:' &&
            redirect.pathname === '/auth/google/callback' && !redirect.search && !redirect.hash &&
            !redirect.username && !redirect.password;
    } catch { /* Report the variable name without echoing its value. */ }
    if (!validRedirect)
        issues.push('REDIRECT_URI: use a plain HTTPS URL ending in /auth/google/callback, without Markdown, whitespace, credentials, query, or fragment');
    return issues;
}

function page(res, success, text) {
    return res.type('html').send(`<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Cold State sign-in</title><style>body{margin:0;min-height:100vh;display:grid;place-items:center;background:#101313;color:#f4f2eb;font:18px system-ui}main{max-width:420px;margin:24px;padding:32px;background:#191c1c}h1{font-size:28px}p{color:#b0b4b1;line-height:1.5}a{display:inline-block;color:#ffcf14;padding:12px 0}</style><main><h1>${success ? 'Google verified' : 'Sign-in not completed'}</h1><p>${safe(text)}</p><a href="mygame://auth">Return to Cold State</a></main></html>`);
}

function createTokenVerifier({ clientId, transport, now }) {
    let keys = [], expires = 0, lastFetch = -Infinity;
    return async (token, nonce) => {
        if (typeof token !== 'string' || token.length > 16384) throw Error('Invalid identity token');
        const decoded = jwt.decode(token, { complete: true });
        if (!decoded || decoded.header.alg !== 'RS256' || typeof decoded.header.kid !== 'string') throw Error('Invalid identity token');
        let key = keys.find(item => item.kid === decoded.header.kid && item.kty === 'RSA');
        if (!key || now() >= expires) {
            // Bound refreshes even if a caller supplies unrecognised key identifiers.
            if (now() - lastFetch < 1000) throw Error('Signing key unavailable');
            lastFetch = now();
            const response = await transport.get('https://www.googleapis.com/oauth2/v3/certs', { timeout: 10000 });
            if (!Array.isArray(response.data.keys)) throw Error('Signing key unavailable');
            keys = response.data.keys; expires = now() + 300000;
            key = keys.find(item => item.kid === decoded.header.kid && item.kty === 'RSA');
        }
        if (!key) throw Error('Signing key unavailable');
        const claims = jwt.verify(token, createPublicKey({ key, format: 'jwk' }), {
            algorithms: ['RS256'], audience: clientId, issuer: ['https://accounts.google.com', 'accounts.google.com'],
            nonce, clockTimestamp: Math.floor(now() / 1000), clockTolerance: 30
        });
        if (!claims.sub || typeof claims.sub !== 'string' || claims.sub.length > 255 ||
            !Number.isFinite(claims.exp) || !Number.isFinite(claims.iat) || claims.iat > now() / 1000 + 30 ||
            (claims.azp && claims.azp !== clientId) || (Array.isArray(claims.aud) && claims.aud.length > 1 && !claims.azp))
            throw Error('Invalid identity token');
        return claims;
    };
}

function createAuthApp(options = {}) {
    const config = options.config || environmentConfig();
    const transport = options.transport || axios;
    const now = options.now || Date.now;
    const random = options.random || (() => randomBytes(32).toString('base64url'));
    const logger = options.logger || console;
    const verify = createTokenVerifier({ clientId: config.clientId, transport, now });
    const flows = new Map(), limits = new Map();
    const app = express();
    app.disable('x-powered-by');
    // Log only fixed routes: callback queries, bodies and headers contain credentials.
    const loggedRoutes = new Set(['/auth/google/start', '/auth/google/authorize', '/auth/google/callback',
        '/auth/google/poll', '/auth/google/cancel', '/getProfile']);
    app.use((req, res, next) => {
        if (loggedRoutes.has(req.path) && ['GET', 'POST'].includes(req.method)) {
            const route = req.path, method = req.method, started = now();
            res.once('finish', () => logger.log(`[GoogleAuth] ${method} ${route} HTTP=${res.statusCode} elapsed=${Math.max(0, now() - started)}ms`));
        }
        next();
    });
    app.use((req, res, next) => {
        res.set({ 'Cache-Control': 'no-store', 'Referrer-Policy': 'no-referrer', 'X-Content-Type-Options': 'nosniff',
            'Content-Security-Policy': "default-src 'none'; style-src 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'" });
        next();
    });
    app.use(express.json({ limit: '4kb', strict: true }));
    const configured = () => getConfigurationIssues(config).length === 0;
    const clean = () => {
        for (const [key, flow] of flows) if (flow.expires <= now()) flows.delete(key);
        for (const [key, limit] of limits) if (limit.until <= now()) limits.delete(key);
    };
    const flowFor = state => opaque(state) ? flows.get(state) : null;
    const browserMatches = (req, flow) => {
        const cookie = (req.headers.cookie || '').split(';').map(value => value.trim()).find(value => value.startsWith('cold_state_google='));
        return cookie && equal(hash(cookie.slice('cold_state_google='.length)), flow.browserHash);
    };
    app.get('/', (req, res) => res.json({ service: 'Cold State Google authentication', ready: Boolean(configured()) }));
    let lastConfigurationLog = -Infinity;
    app.post('/auth/google/start', (req, res) => {
        clean();
        const issues = getConfigurationIssues(config);
        if (issues.length) {
            // Repeat startup guidance on a failed attempt; bound duplicate diagnostics.
            if (now() - lastConfigurationLog >= 60000) {
                lastConfigurationLog = now();
                logger.error('[GoogleAuth] Sign-in blocked by backend configuration. Fix these environment variables and redeploy:');
                for (const issue of issues) logger.error('[GoogleAuth] ' + issue);
            }
            return res.status(503).json({ message: 'Google sign-in is not configured. Please use email sign-in.' });
        }
        if (!opaque(req.body?.challenge)) return res.status(400).json({ message: 'Invalid sign-in request.' });
        const ip = req.ip || 'unknown';
        const limit = limits.get(ip) || { count: 0, until: now() + 60000 };
        if (limit.count >= 30 || flows.size >= 2000 || limits.size >= 5000) return res.status(429).json({ message: 'Please wait before trying again.' });
        limit.count++; limits.set(ip, limit);
        const state = random();
        flows.set(state, { challenge: req.body.challenge, nonce: random(), pkce: random(), expires: now() + 300000, status: 'pending', started: false });
        const browserUrl = new URL('/auth/google/authorize', config.redirectUri);
        browserUrl.searchParams.set('state', state);
        return res.json({ state, authorizationUrl: browserUrl.href });
    });
    app.get('/auth/google/authorize', (req, res) => {
        clean();
        const flow = flowFor(req.query.state);
        if (!flow || flow.started) return page(res.status(400), false, message);
        flow.started = true;
        const browser = random(); flow.browserHash = hash(browser);
        res.cookie('cold_state_google', browser, { secure: true, httpOnly: true, sameSite: 'lax', path: '/auth/google', maxAge: 300000 });
        const url = new URL('https://accounts.google.com/o/oauth2/v2/auth');
        for (const [key, value] of Object.entries({ client_id: config.clientId, redirect_uri: config.redirectUri,
            response_type: 'code', scope: 'openid email profile', state: req.query.state, nonce: flow.nonce,
            code_challenge: hash(flow.pkce), code_challenge_method: 'S256', prompt: 'select_account' })) url.searchParams.set(key, value);
        return res.redirect(303, url.href);
    });
    app.get('/auth/google/callback', async (req, res) => {
        clean();
        const flow = flowFor(req.query.state);
        if (!flow || !flow.started || flow.processing || flow.status !== 'pending' || !browserMatches(req, flow)) return page(res.status(400), false, message);
        flow.processing = true;
        res.clearCookie('cold_state_google', { secure: true, httpOnly: true, sameSite: 'lax', path: '/auth/google' });
        if (req.query.error || typeof req.query.code !== 'string' || !req.query.code || req.query.code.length > 4096) {
            flow.status = 'failed'; return page(res.status(400), false, message);
        }
        try {
            const response = await transport.post('https://oauth2.googleapis.com/token', new URLSearchParams({ code: req.query.code,
                client_id: config.clientId, client_secret: config.clientSecret, redirect_uri: config.redirectUri,
                grant_type: 'authorization_code', code_verifier: flow.pkce }), {
                timeout: 10000, headers: { 'Content-Type': 'application/x-www-form-urlencoded' }
            });
            const claims = await verify(response.data.id_token, flow.nonce);
            if (flow.expires <= now() || flows.get(req.query.state) !== flow) throw Error('Flow expired');
            flow.result = { idToken: response.data.id_token, connectionId: config.connectionId,
                email: claims.email_verified === true ? claims.email || '' : '', name: claims.name || '', picture: claims.picture || '' };
            flow.status = 'complete';
            flow.expires = Math.min(flow.expires, now() + 120000);
            return page(res, true, 'Return to Cold State to finish signing in or connect your existing account.');
        } catch {
            // Never log OAuth codes, tokens, provider responses or account profile data.
            flow.status = 'failed';
            return page(res.status(502), false, message);
        }
    });
    app.post('/auth/google/poll', (req, res) => {
        clean();
        const flow = flowFor(req.body?.state);
        if (!flow || !opaque(req.body?.verifier) || !equal(hash(req.body.verifier), flow.challenge))
            return res.status(404).json({ message: 'Sign-in expired. Please try again.' });
        if (flow.status === 'pending') return res.json({ status: 'pending' });
        flows.delete(req.body.state);
        if (flow.status === 'failed') return res.json({ status: 'failed', message });
        return res.json({ status: 'complete', ...flow.result });
    });
    app.post('/auth/google/cancel', (req, res) => {
        const flow = flowFor(req.body?.state);
        if (flow && opaque(req.body?.verifier) && equal(hash(req.body.verifier), flow.challenge)) flows.delete(req.body.state);
        return res.status(204).end();
    });
    app.get('/getProfile', (req, res) => res.status(410).json({ message: 'Update Cold State to use secure Google sign-in.' }));
    app.use((error, req, res, next) => res.status(400).json({ message: 'Invalid sign-in request.' }));
    return app;
}
module.exports = { createAuthApp, createTokenVerifier, getConfigurationIssues, hash };
