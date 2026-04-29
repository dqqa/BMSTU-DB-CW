COMPOSE ?= docker-compose
PSQL ?= psql

.PHONY: db-up db-down db-test-up db-test-down db-psql db-test-psql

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
