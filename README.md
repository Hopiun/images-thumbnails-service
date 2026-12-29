# Image & Thumbnail Processing Service

A laboratory project for the **Microservice Architecture** course, implemented in **three progressive stages** (each represented by its own branch in this repository).

The system provides a REST API for uploading, storing, and serving images along with automatically generated WebP thumbnails (`small`, `medium`, `large`) powered by **NetVips**.

---

## Project Stages (Branches)

| Branch | Stage | Architecture Highlights |
| :--- | :--- | :--- |
| **`monolith`** | Stage 1 | Single ASP.NET Core Web API (`images_service`) with PostgreSQL, EF Core, NetVips, Scalar API docs, and Docker Compose. |
| **`microservices-rabbitmq`** | Stage 2 | Extracted `thumbnails_service` worker and `shared_library` with a custom RabbitMQ abstraction (`RabbitMqManager`, `RabbitMqPublisher`, `RabbitMqConsumer`, `RabbitMqBackgroundService`) and correlated RPC (`TaskCompletionSource`). |
| **`kubernetes`** / **`main`** | Stage 3 | Added `BackgroundServiceHealthCheck` and HTTP health endpoints, plus full Kubernetes manifests (`Deployments`, `Services`, `ConfigMap`, `Secrets`, `PersistentVolumeClaims`). |

---

## Tech Stack

- **.NET 10 / ASP.NET Core** (Controllers, BackgroundService, HealthChecks, Scalar OpenAPI)
- **PostgreSQL 18** + **Entity Framework Core** (Npgsql, SnakeCaseNamingConvention)
- **RabbitMQ 4** (`RabbitMQ.Client` v7)
- **NetVips** (`libvips` native image inspection and WebP thumbnail generation)
- **Docker / Docker Compose** & **Kubernetes**

---

## Architecture Overview (Final Stage)

```
Client (HTTP)
   │
   ▼
images_service (ASP.NET Core API + EF Core + PostgreSQL)
   │  1. Saves original image to shared volume (/app/storage)
   │  2. Publishes Inspect / Create RPC requests
   ▼
RabbitMQ (Direct Exchanges: Inspect, Create)
   │
   ▼
thumbnails_service (BackgroundService + NetVips)
   │  3. Reads from /app/storage, inspects & generates .webp thumbnails
   │  4. Publishes CorrelatedResponse back to images_service
   ▼
images_service saves metadata to PostgreSQL & returns 201 Created
```

---

## Running Locally

### Option 1: Docker Compose

Create a `.env` file in the repository root with your local credentials:

```env
DB_NAME=images_service
DB_USER=postgres
DB_PASSWORD=postgres
RABBITMQ_USERNAME=guest
RABBITMQ_PASSWORD=guest
```

Then build and start the stack:

```bash
docker compose up -d --build
```

Open Scalar API Reference at: `http://localhost:8080/scalar/v1`  
Open RabbitMQ Management at: `http://localhost:15672`

### Option 2: Kubernetes

Apply the manifests in `k8s/`:

```bash
kubectl apply -f k8s/environment/
kubectl apply -f k8s/secrets/
kubectl apply -f k8s/volumes/
kubectl apply -f k8s/postgres/
kubectl apply -f k8s/rabbit_mq/
kubectl apply -f k8s/thumbnails_service/
kubectl apply -f k8s/images_service/
```
