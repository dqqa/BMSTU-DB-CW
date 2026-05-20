COMPOSE ?= docker-compose
PSQL ?= psql
REDIS_CLI ?= redis-cli

.PHONY: db-up db-down db-test-up db-test-down db-psql db-test-psql db-redis db-test-redis db-drop db-test-drop db-seed-admin db-test-seed-admin db-generate-data db-generate-products benchmark-catalog benchmark-catalog-products benchmark-aggregate benchmark-plots benchmark-report-assets

db-up:
	$(COMPOSE) -f docker/docker-compose.postgres.yml up -d

db-down:
	$(COMPOSE) -f docker/docker-compose.postgres.yml down

db-test-up:
	$(COMPOSE) -f docker/docker-compose.integration.yml up -d

db-test-down:
	$(COMPOSE) -f docker/docker-compose.integration.yml down -v --remove-orphans

db-psql:
	PGPASSWORD=supermarket $(PSQL) -h 127.0.0.1 -p 54320 -U supermarket -d supermarket

db-test-psql:
	PGPASSWORD=supermarket $(PSQL) -h 127.0.0.1 -p 55432 -U supermarket -d supermarket_integration

db-redis:
	$(REDIS_CLI) -h 127.0.0.1 -p 63790

db-test-redis:
	$(REDIS_CLI) -h 127.0.0.1 -p 63890

db-drop:
	PGPASSWORD=supermarket $(PSQL) -h 127.0.0.1 -p 54320 -U supermarket -d supermarket -c "DROP SCHEMA public CASCADE; CREATE SCHEMA public;"

db-test-drop:
	PGPASSWORD=supermarket $(PSQL) -h 127.0.0.1 -p 55432 -U supermarket -d supermarket_integration -c "DROP SCHEMA public CASCADE; CREATE SCHEMA public;"

db-seed-admin:
	PGPASSWORD=supermarket $(PSQL) -h 127.0.0.1 -p 54320 -U supermarket -d supermarket -f sql/seed_admin.sql

db-test-seed-admin:
	PGPASSWORD=supermarket $(PSQL) -h 127.0.0.1 -p 55432 -U supermarket -d supermarket_integration -f sql/seed_admin.sql

db-generate-data:
	$(REDIS_CLI) -h 127.0.0.1 -p 63790 FLUSHDB
	python3 scripts/generate_data.py

db-generate-products:
	$(REDIS_CLI) -h 127.0.0.1 -p 63790 FLUSHDB
	python3 scripts/generate_data.py --mode catalog-only --products $${PRODUCTS:-1000}

benchmark-catalog:
	dotnet build src/Supermarket/Benchmarks/Supermarket.Benchmarks.csproj -maxcpucount:2
	dotnet run --no-build --project src/Supermarket/Benchmarks/Supermarket.Benchmarks.csproj

benchmark-catalog-products:
	$(MAKE) db-generate-products PRODUCTS=$${PRODUCTS:-1000}
	$(MAKE) benchmark-catalog

benchmark-aggregate:
	python3 scripts/aggregate_benchmark_results.py

benchmark-plots:
	python3 scripts/plot_benchmark_results.py

benchmark-report-assets:
	$(MAKE) benchmark-aggregate
	$(MAKE) benchmark-plots
