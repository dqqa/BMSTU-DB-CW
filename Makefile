COMPOSE ?= docker-compose

.PHONY: db-up db-down db-test-up db-test-down

db-up:
	$(COMPOSE) -f docker/docker-compose.postgres.yml up -d

db-down:
	$(COMPOSE) -f docker/docker-compose.postgres.yml down

db-test-up:
	$(COMPOSE) -f docker/docker-compose.integration.yml up -d

db-test-down:
	$(COMPOSE) -f docker/docker-compose.integration.yml down -v --remove-orphans
