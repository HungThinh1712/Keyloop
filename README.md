# Keyloop Unified Service Scheduler

Dealership service booking. A visit is confirmed only when one qualified technician and one suitable bay at that dealership are held together for the whole job. PostgreSQL is the authority for that hold. Redis is a cache. RabbitMQ delivers the confirmation to the notification service at least once.

Assumptions A1–A10 in `docs/phase-2/ARCHITECTURE.md` are the rules this code enforces.

## Run

```bash
docker compose up -d --build
```

Gateway: http://localhost:8080  
RabbitMQ management: http://localhost:15672 (guest / guest)  
Grafana: http://localhost:3000 (admin / admin)  
Jaeger: http://localhost:16686

Development tokens (gateway, Development only):

```bash
curl -s -X POST http://localhost:8080/dev/token -H "Content-Type: application/json" -d "{\"role\":\"SERVICE_ADVISOR\",\"subject\":\"00000000-0000-0000-0000-000000000099\"}"
```

Book the seeded oil change. Use a Monday-to-Friday start at 08:00 Asia/Ho_Chi_Minh, which is 01:00 UTC. The seeded visit is 60 minutes.

```bash
curl -s -X POST http://localhost:8080/api/v1/appointments \
  -H "Authorization: Bearer $TOKEN" \
  -H "Idempotency-Key: demo-1" \
  -H "Content-Type: application/json" \
  -d "{\"customerId\":\"11111111-1111-1111-1111-111111111111\",\"vehicleId\":\"22222222-2222-2222-2222-222222222222\",\"dealershipId\":\"33333333-3333-3333-3333-333333333333\",\"serviceTypeId\":\"44444444-4444-4444-4444-444444444441\",\"startTimeUtc\":\"2026-11-30T01:00:00Z\"}"
```

A second overlapping booking returns HTTP 409. The same idempotency key returns the first result.

## Tests

```bash
dotnet test Keyloop.sln
```

Unit tests cover the appointment lifecycle, qualification matching, and overlap boundaries. They do not start Docker. A concurrent booking run against PostgreSQL still needs the compose stack; that run has not been executed in this workspace because the Docker daemon was not available.
