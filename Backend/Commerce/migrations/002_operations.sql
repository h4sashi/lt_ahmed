CREATE FUNCTION economy.apply_operation(
 p_game text,p_player uuid,p_operation text,p_digest text,p_source text,p_delta bigint,
 p_items text[] DEFAULT '{}',p_order uuid DEFAULT NULL,p_metadata jsonb DEFAULT '{}'
) RETURNS jsonb LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,economy AS $$
DECLARE
 g economy.games; p economy.players; w economy.wallets; old economy.wallet_transactions; r economy.reward_state; o economy.orders;
 v_receipt jsonb; delta bigint:=p_delta; items text[]; today date:=(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')::date; reward bigint;
BEGIN
 SELECT * INTO g FROM economy.games WHERE game_id=p_game;
 IF NOT FOUND OR g.authority='disabled' THEN RAISE EXCEPTION 'economy_disabled'; END IF;
 SELECT * INTO p FROM economy.players WHERE game_id=p_game AND player_id=p_player FOR UPDATE;
 IF NOT FOUND THEN RAISE EXCEPTION 'player_not_found'; END IF;
 SELECT * INTO old FROM economy.wallet_transactions WHERE game_id=p_game AND operation_id=p_operation;
 IF FOUND THEN
  IF old.player_id!=p_player OR old.request_digest!=p_digest OR old.source!=p_source THEN RAISE EXCEPTION 'operation_conflict'; END IF;
  RETURN old.receipt;
 END IF;
 IF p_operation IS NULL OR length(p_operation) NOT BETWEEN 1 AND 160 OR p_digest !~ '^[a-f0-9]{64}$' THEN RAISE EXCEPTION 'invalid_operation'; END IF;
 IF NOT p.ready AND p_source NOT IN ('signup','migration') THEN RAISE EXCEPTION 'migration_required'; END IF;
 IF p_source IN ('signup','migration') AND p.ready THEN RAISE EXCEPTION 'player_already_initialized'; END IF;
 IF p_source='signup' AND p_delta!=g.signup_coins THEN RAISE EXCEPTION 'invalid_signup'; END IF;
 SELECT coalesce(array_agg(DISTINCT item ORDER BY item),'{}') INTO items FROM unnest(p_items) item;
 IF cardinality(items)!=cardinality(p_items) OR EXISTS(SELECT FROM unnest(items) i WHERE NOT EXISTS(SELECT FROM economy.items WHERE game_id=p_game AND item_id=i)) THEN RAISE EXCEPTION 'invalid_item'; END IF;
 INSERT INTO economy.wallets(game_id,player_id) VALUES(p_game,p_player) ON CONFLICT DO NOTHING;
 SELECT * INTO w FROM economy.wallets WHERE game_id=p_game AND player_id=p_player FOR UPDATE;
 INSERT INTO economy.reward_state(game_id,player_id) VALUES(p_game,p_player) ON CONFLICT DO NOTHING;
 SELECT * INTO r FROM economy.reward_state WHERE game_id=p_game AND player_id=p_player FOR UPDATE;
 IF p_source='daily' THEN
  IF r.last_claim_day>=today THEN RAISE EXCEPTION 'daily_already_claimed'; END IF;
  reward:=(ARRAY[20,25,30,35,40,50,100]::bigint[])[(r.total_claims % 7)::integer+1];
  IF p_delta!=0 OR cardinality(items)>0 THEN RAISE EXCEPTION 'invalid_daily_request'; END IF;
  delta:=reward;
 ELSIF p_source='spend' THEN
  IF p_delta>0 THEN RAISE EXCEPTION 'invalid_spend'; END IF;
 ELSIF p_source='store' THEN
  -- All callers lock the player before this order; initialization/verification never lock a player.
  SELECT * INTO o FROM economy.orders WHERE order_id=p_order AND game_id=p_game AND player_id=p_player FOR UPDATE;
  IF NOT FOUND OR o.payment_state!='verified' OR o.delivery_state!='pending' OR o.coin_grant!=p_delta OR o.item_grants!=items THEN RAISE EXCEPTION 'order_not_deliverable'; END IF;
 ELSIF p_order IS NOT NULL THEN RAISE EXCEPTION 'invalid_order_source';
 END IF;
 IF EXISTS(SELECT FROM economy.inventory WHERE game_id=p_game AND player_id=p_player AND item_id=ANY(items)) THEN RAISE EXCEPTION 'already_owned'; END IF;
 IF EXISTS(SELECT FROM economy.item_reservations WHERE game_id=p_game AND player_id=p_player AND item_id=ANY(items) AND order_id IS DISTINCT FROM p_order) THEN RAISE EXCEPTION 'item_reserved'; END IF;
 IF delta < -w.balance OR delta>g.max_balance-w.balance THEN RAISE EXCEPTION 'insufficient_or_excess_balance'; END IF;
 UPDATE economy.wallets SET balance=balance+delta,version=version+1 WHERE game_id=p_game AND player_id=p_player RETURNING * INTO w;
 INSERT INTO economy.inventory(game_id,player_id,item_id,operation_id) SELECT p_game,p_player,i,p_operation FROM unnest(items) i;
 IF p_source='daily' THEN
  UPDATE economy.reward_state SET total_claims=total_claims+1,last_claim_day=today WHERE game_id=p_game AND player_id=p_player RETURNING * INTO r;
 END IF;
 IF p_source='migration' THEN
  IF (p_metadata->>'totalClaims') IS NULL OR (p_metadata->>'totalClaims')::bigint<0 THEN RAISE EXCEPTION 'invalid_migration_rewards'; END IF;
  UPDATE economy.reward_state SET total_claims=(p_metadata->>'totalClaims')::bigint,last_claim_day=nullif(p_metadata->>'lastClaimDay','')::date WHERE game_id=p_game AND player_id=p_player RETURNING * INTO r;
  IF r.last_claim_day>today OR (r.total_claims>0 AND r.last_claim_day IS NULL) OR (r.total_claims=0 AND r.last_claim_day IS NOT NULL) THEN RAISE EXCEPTION 'invalid_migration_rewards'; END IF;
 END IF;
 UPDATE economy.players SET ready=true WHERE game_id=p_game AND player_id=p_player;
 v_receipt:=jsonb_build_object('operationId',p_operation,'balance',w.balance::text,'version',w.version::text,'delta',delta::text,'items',items,'totalClaims',r.total_claims::text,'lastClaimDay',r.last_claim_day,'metadata',p_metadata);
 INSERT INTO economy.wallet_transactions(game_id,operation_id,player_id,request_digest,source,delta,balance_after,receipt) VALUES(p_game,p_operation,p_player,p_digest,p_source,delta,w.balance,v_receipt);
 IF p_source='daily' THEN INSERT INTO economy.reward_claims VALUES(p_game,p_player,today,p_operation); END IF;
 IF p_source='store' THEN
  UPDATE economy.orders SET delivery_state='delivered',receipt=v_receipt,delivered_at=now() WHERE order_id=p_order;
  DELETE FROM economy.item_reservations WHERE order_id=p_order;
 END IF;
 IF p_source IN ('migration','support') THEN
  IF coalesce(p_metadata->>'actor','')='' OR coalesce(p_metadata->>'reason','')='' THEN RAISE EXCEPTION 'audit_reason_required'; END IF;
  INSERT INTO economy.admin_audit(actor,reason,action,game_id,player_id,before_state,after_state) VALUES(p_metadata->>'actor',p_metadata->>'reason',p_source,p_game,p_player,jsonb_build_object('balance',(w.balance-delta)::text),v_receipt);
 END IF;
 RETURN v_receipt;
END $$;
REVOKE ALL ON FUNCTION economy.apply_operation(text,uuid,text,text,text,bigint,text[],uuid,jsonb) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION economy.apply_operation(text,uuid,text,text,text,bigint,text[],uuid,jsonb) TO economy_runtime;
