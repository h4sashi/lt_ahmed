-- Run as the database owner. Runtime credentials must use the economy_runtime role.
CREATE SCHEMA IF NOT EXISTS economy;
REVOKE ALL ON SCHEMA economy FROM PUBLIC;
DO $$ BEGIN
 IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname='economy_runtime') THEN CREATE ROLE economy_runtime NOLOGIN; END IF;
END $$;
CREATE TABLE economy.games (
 game_id text PRIMARY KEY, title_id text NOT NULL UNIQUE,
 name text NOT NULL, authority text NOT NULL DEFAULT 'disabled' CHECK(authority IN ('disabled','staging','active')),
 default_items text[] NOT NULL DEFAULT '{}', new_accounts_after timestamptz, signup_coins bigint NOT NULL DEFAULT 400 CHECK(signup_coins>=0),
 max_balance bigint NOT NULL DEFAULT 2147483647 CHECK(max_balance>0)
);
CREATE TABLE economy.players (
 player_id uuid PRIMARY KEY DEFAULT gen_random_uuid(), game_id text NOT NULL REFERENCES economy.games,
 playfab_id text NOT NULL, entity_id text, public_id text,
 ready boolean NOT NULL DEFAULT false, created_at timestamptz NOT NULL DEFAULT now(),
 UNIQUE(game_id,playfab_id), UNIQUE(game_id,player_id)
);
CREATE UNIQUE INDEX player_public_id ON economy.players(game_id,lower(public_id)) WHERE public_id IS NOT NULL;
CREATE TABLE economy.wallets (
 game_id text NOT NULL, player_id uuid NOT NULL, currency_code text NOT NULL DEFAULT 'COIN' CHECK(currency_code='COIN'),
 balance bigint NOT NULL DEFAULT 0 CHECK(balance>=0), version bigint NOT NULL DEFAULT 0 CHECK(version>=0),
 PRIMARY KEY(game_id,player_id,currency_code), FOREIGN KEY(game_id,player_id) REFERENCES economy.players(game_id,player_id)
);
CREATE TABLE economy.items (
 game_id text NOT NULL REFERENCES economy.games, item_id text NOT NULL, kind text NOT NULL CHECK(kind IN ('character','weapon','takedown','bundle')),
 PRIMARY KEY(game_id,item_id)
);
CREATE TABLE economy.inventory (
 game_id text NOT NULL, player_id uuid NOT NULL, item_id text NOT NULL, operation_id text NOT NULL, created_at timestamptz NOT NULL DEFAULT now(),
 PRIMARY KEY(game_id,player_id,item_id), FOREIGN KEY(game_id,player_id) REFERENCES economy.players(game_id,player_id),
 FOREIGN KEY(game_id,item_id) REFERENCES economy.items(game_id,item_id)
);
CREATE TABLE economy.reward_state (
 game_id text NOT NULL, player_id uuid NOT NULL, total_claims bigint NOT NULL DEFAULT 0 CHECK(total_claims>=0), last_claim_day date,
 PRIMARY KEY(game_id,player_id), FOREIGN KEY(game_id,player_id) REFERENCES economy.players(game_id,player_id)
);
CREATE TABLE economy.products (
 game_id text NOT NULL REFERENCES economy.games, sku text NOT NULL, name text NOT NULL, category text NOT NULL, description text NOT NULL, art text NOT NULL,
 price_kobo bigint CHECK(price_kobo>0), preview_price_kobo bigint NOT NULL CHECK(preview_price_kobo>0), currency text NOT NULL DEFAULT 'NGN' CHECK(currency='NGN'),
 coin_grant bigint NOT NULL DEFAULT 0 CHECK(coin_grant>=0), item_grants text[] NOT NULL DEFAULT '{}',
 store_visible boolean NOT NULL DEFAULT true, coin_cost bigint CHECK(coin_cost>=0), enabled boolean NOT NULL DEFAULT false, mapping_approved boolean NOT NULL DEFAULT false,
 PRIMARY KEY(game_id,sku), CHECK(NOT enabled OR (mapping_approved AND price_kobo IS NOT NULL AND (coin_grant>0 OR cardinality(item_grants)>0)))
);
CREATE TABLE economy.orders (
 order_id uuid PRIMARY KEY DEFAULT gen_random_uuid(), game_id text NOT NULL, player_id uuid NOT NULL,
 reference text NOT NULL UNIQUE, checkout_key uuid NOT NULL UNIQUE, checkout_digest text NOT NULL,
 receipt_token_hash text NOT NULL, receipt_email text NOT NULL, sku text NOT NULL, quantity integer NOT NULL CHECK(quantity BETWEEN 1 AND 10),
 amount_kobo bigint NOT NULL CHECK(amount_kobo>0), currency text NOT NULL CHECK(currency='NGN'),
 coin_grant bigint NOT NULL CHECK(coin_grant>=0), item_grants text[] NOT NULL,
 payment_mode text NOT NULL CHECK(payment_mode IN ('test','live')),
 payment_state text NOT NULL DEFAULT 'pending' CHECK(payment_state IN ('pending','verified','failed','review')),
 delivery_state text NOT NULL DEFAULT 'pending' CHECK(delivery_state IN ('pending','delivered','review')),
 initialization_state text NOT NULL DEFAULT 'pending' CHECK(initialization_state IN ('pending','started','ready','uncertain','failed')),
 authorization_url text, transaction_id text, receipt jsonb, created_at timestamptz NOT NULL DEFAULT now(), delivered_at timestamptz,
 UNIQUE(game_id,order_id), FOREIGN KEY(game_id,player_id) REFERENCES economy.players(game_id,player_id), FOREIGN KEY(game_id,sku) REFERENCES economy.products(game_id,sku)
);
CREATE UNIQUE INDEX payment_transaction_unique ON economy.orders(payment_mode,transaction_id) WHERE transaction_id IS NOT NULL;
CREATE INDEX orders_player ON economy.orders(game_id,player_id,created_at);
CREATE INDEX orders_undelivered ON economy.orders(created_at) WHERE payment_state='verified' AND delivery_state!='delivered';
CREATE TABLE economy.item_reservations (
 game_id text NOT NULL, player_id uuid NOT NULL, item_id text NOT NULL, order_id uuid NOT NULL,
 PRIMARY KEY(game_id,player_id,item_id), FOREIGN KEY(game_id,order_id) REFERENCES economy.orders(game_id,order_id),
 FOREIGN KEY(game_id,player_id) REFERENCES economy.players(game_id,player_id), FOREIGN KEY(game_id,item_id) REFERENCES economy.items(game_id,item_id)
);
CREATE TABLE economy.wallet_transactions (
 game_id text NOT NULL, operation_id text NOT NULL, player_id uuid NOT NULL, request_digest text NOT NULL,
 source text NOT NULL CHECK(source IN ('signup','daily','spend','store','gameplay','migration','support')),
 delta bigint NOT NULL, balance_after bigint NOT NULL CHECK(balance_after>=0), receipt jsonb NOT NULL,
 created_at timestamptz NOT NULL DEFAULT now(), PRIMARY KEY(game_id,operation_id), FOREIGN KEY(game_id,player_id) REFERENCES economy.players(game_id,player_id)
);
CREATE INDEX wallet_ledger_player ON economy.wallet_transactions(game_id,player_id,created_at);
CREATE TABLE economy.reward_claims (
 game_id text NOT NULL, player_id uuid NOT NULL, claim_day date NOT NULL, operation_id text NOT NULL,
 PRIMARY KEY(game_id,player_id,claim_day), FOREIGN KEY(game_id,operation_id) REFERENCES economy.wallet_transactions(game_id,operation_id),
 FOREIGN KEY(game_id,player_id) REFERENCES economy.players(game_id,player_id)
);
CREATE TABLE economy.webhook_events (
 event_key text PRIMARY KEY, event_type text NOT NULL, reference text NOT NULL, body_hash text NOT NULL,
 payload jsonb NOT NULL, received_at timestamptz NOT NULL DEFAULT now(), processed_at timestamptz, review_required boolean NOT NULL DEFAULT false
);
CREATE TABLE economy.jobs (
 job_id uuid PRIMARY KEY DEFAULT gen_random_uuid(), game_id text NOT NULL REFERENCES economy.games, kind text NOT NULL CHECK(kind IN ('initialize','verify','fulfill','event')),
 job_key text NOT NULL UNIQUE, order_id uuid, event_key text REFERENCES economy.webhook_events,
 state text NOT NULL DEFAULT 'pending' CHECK(state IN ('pending','working','done','review')),
 attempts integer NOT NULL DEFAULT 0, lease_until timestamptz, lease_token uuid, next_attempt_at timestamptz NOT NULL DEFAULT now(), error_code text,
 created_at timestamptz NOT NULL DEFAULT now(), FOREIGN KEY(game_id,order_id) REFERENCES economy.orders(game_id,order_id)
);
CREATE INDEX pending_jobs ON economy.jobs(next_attempt_at) WHERE state IN ('pending','working');
CREATE TABLE economy.admin_audit (
 audit_id uuid PRIMARY KEY DEFAULT gen_random_uuid(), actor text NOT NULL, reason text NOT NULL, action text NOT NULL,
 game_id text, player_id uuid, before_state jsonb, after_state jsonb, created_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE economy.migration_runs (
 game_id text NOT NULL, playfab_id text NOT NULL, snapshot_hash text NOT NULL, mapping_version text NOT NULL,
 status text NOT NULL CHECK(status IN ('imported','quarantined')), created_at timestamptz NOT NULL DEFAULT now(), PRIMARY KEY(game_id,playfab_id)
);
CREATE FUNCTION economy.protect_order_snapshot() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
 IF (NEW.game_id,NEW.player_id,NEW.reference,NEW.checkout_key,NEW.checkout_digest,NEW.receipt_token_hash,NEW.receipt_email,NEW.sku,NEW.quantity,NEW.amount_kobo,NEW.currency,NEW.coin_grant,NEW.item_grants,NEW.payment_mode)
 IS DISTINCT FROM (OLD.game_id,OLD.player_id,OLD.reference,OLD.checkout_key,OLD.checkout_digest,OLD.receipt_token_hash,OLD.receipt_email,OLD.sku,OLD.quantity,OLD.amount_kobo,OLD.currency,OLD.coin_grant,OLD.item_grants,OLD.payment_mode)
 THEN RAISE EXCEPTION 'immutable_order'; END IF; RETURN NEW;
END $$;
CREATE TRIGGER order_snapshot BEFORE UPDATE ON economy.orders FOR EACH ROW EXECUTE FUNCTION economy.protect_order_snapshot();
CREATE FUNCTION economy.immutable_record() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'immutable_ledger'; END $$;
CREATE TRIGGER immutable_wallet_ledger BEFORE UPDATE OR DELETE ON economy.wallet_transactions FOR EACH ROW EXECUTE FUNCTION economy.immutable_record();
CREATE TRIGGER immutable_audit BEFORE UPDATE OR DELETE ON economy.admin_audit FOR EACH ROW EXECUTE FUNCTION economy.immutable_record();
DO $$ DECLARE t record; BEGIN
 FOR t IN SELECT tablename FROM pg_tables WHERE schemaname='economy' LOOP
  EXECUTE format('ALTER TABLE economy.%I ENABLE ROW LEVEL SECURITY',t.tablename);
  EXECUTE format('CREATE POLICY backend_access ON economy.%I TO economy_runtime USING (true) WITH CHECK (true)',t.tablename);
 END LOOP;
END $$;
REVOKE ALL ON ALL TABLES IN SCHEMA economy FROM PUBLIC;
REVOKE ALL ON ALL FUNCTIONS IN SCHEMA economy FROM PUBLIC;
GRANT USAGE ON SCHEMA economy TO economy_runtime;
GRANT SELECT ON ALL TABLES IN SCHEMA economy TO economy_runtime;
GRANT INSERT,UPDATE ON economy.players,economy.orders,economy.jobs,economy.webhook_events TO economy_runtime;
GRANT INSERT,DELETE ON economy.item_reservations TO economy_runtime;
ALTER DEFAULT PRIVILEGES IN SCHEMA economy REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC;
