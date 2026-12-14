-- Run as database owner AFTER migrations. Replace the placeholder privately before executing.
-- Use a new generated database password; do not put a real password in this repository.
CREATE ROLE economy_app LOGIN INHERIT PASSWORD 'REPLACE_WITH_GENERATED_PASSWORD';
GRANT economy_runtime TO economy_app;
-- economy_runtime has no direct wallet/inventory/ledger/product mutation privileges.
-- Never run the web service as postgres, supabase_admin, or a service role with BYPASSRLS.
