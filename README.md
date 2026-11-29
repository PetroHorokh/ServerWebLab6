# Cinema 101 Microservices

The [ServerWebLab](https://github.com/PetroHorokh/ServerWebLab) WebAPI ("Cinema 101": movies, actors, cast, users and movie chats) rebuilt as a microservice system in C# and .NET 8. Each main entity has its own service in its own container, with its own SQL Server in a separate container that only that service can reach. The services talk to each other only through RabbitMQ events, and an API gateway is the single entry point. Everything runs locally in Docker.

## Services

| Service | Owns | Database container (database) | Publishes | Consumes |
|---|---|---|---|---|
| `identity` | User accounts, roles, profiles, JWT sign-in | `identity-db` (`CinemaIdentity`) | `UserChanged`, `UserDeleted` | `UserMessageCountChanged` |
| `movies` | Movies | `movies-db` (`CinemaMovies`) | `MovieChanged`, `MovieDeleted` | `RoleChanged`, `RoleDeleted` |
| `actors` | Actors | `actors-db` (`CinemaActors`) | `ActorChanged`, `ActorDeleted` | `RoleChanged`, `RoleDeleted` |
| `cast` | Roles (which actor plays whom in which movie) | `cast-db` (`CinemaCast`) | `RoleChanged`, `RoleDeleted` | `MovieChanged`, `MovieDeleted`, `ActorChanged`, `ActorDeleted` |
| `chat` | Chat messages, private messages, attachments, SignalR hub | `chat-db` (`CinemaChat`) | `UserMessageCountChanged` | `MovieChanged`, `MovieDeleted`, `UserChanged`, `UserDeleted` |
| `gateway` | Routing (YARP) and one Swagger UI for all services | none | none | none |

Every service also publishes and consumes `SyncRequested` (see below).

```
                    http://localhost:5100
                            |
                        [gateway]   YARP: /api/account, /api/users -> identity
                            |             /api/movies -> movies, /api/actors -> actors
                            |             /api/movie-actors -> cast, /api/chat, /hubs/chat -> chat
   +-----------+-----------+---+-------+-----------+          network: gateway
   |           |           |           |           |
identity     movies      actors       cast        chat
   |           |           |           |           |
   +-----------+------ [rabbitmq] -----+-----------+          network: messaging
   |           |           |           |           |
identity-db  movies-db   actors-db    cast-db     chat-db      networks: <service>-data
```

### Containers and networks

There are 12 containers: the gateway, five services, five SQL Server instances (one per service) and RabbitMQ. Docker networks keep them apart:

| Network | Members | Purpose |
|---|---|---|
| `gateway` | gateway and the five services | HTTP and WebSocket traffic from the gateway |
| `messaging` | RabbitMQ and the five services | Events |
| `identity-data`, `movies-data`, `actors-data`, `cast-data`, `chat-data` | one service and its database | Database access |

A service can only resolve its own database, so no service can read another service's data directly, and the gateway reaches neither the databases nor RabbitMQ. Each database container has its own volume (`<service>-db-data`). Each SQL Server is capped at 1 GB (`MSSQL_MEMORY_LIMIT_MB`) and uses about 650 MB when idle, so the whole stack needs about 4 GB of Docker memory.

### How the services stay consistent

- **Event-carried state.** Each event carries the current state that its consumers need, and consumers keep their own copy (a replica table). For example, `cast` keeps the title and year of every movie and the name of every actor, and `RoleChanged` carries those names, so `movies` can show a movie's cast and `actors` an actor's movies without calling another service.
- **Cascades.** Deleting a movie publishes `MovieDeleted`. `cast` then removes the movie's roles and publishes a `RoleDeleted` for each one, and `chat` removes the movie's chat. Deleting an actor removes their roles the same way, and deleting a user removes their chat messages.
- **Permissions.** `chat` re-checks every sender's current role and admin lock in its copy of the users, so a lock or a role change takes effect in the chat as soon as `UserChanged` arrives.
- **Ordering.** Each service has one queue (`cinema-<service>`) and processes it one message at a time, so the events for one record are applied in the order they were published. Failed messages are retried and then moved to an `_error` queue.
- **Startup sync.** When a service starts, it publishes `SyncRequested`, and every service answers by republishing all of its records. A service that was down, or started after the others, fills its copies this way. Queues are durable, so events published while a consumer is down wait for it.
- **Eventual consistency.** A replica is updated a few milliseconds after the change. For example, a movie added a moment ago can be cast or chatted about once its `MovieChanged` event has reached `cast` or `chat`.

## Running

Prerequisite: Docker Desktop with about 4 GB of free memory.

1. Create `.env` from `.env.example` and set at least `SQL_SA_PASSWORD` (8+ characters with upper and lower case letters, digits and symbols), `RABBITMQ_PASSWORD`, `JWT_KEY` (32+ characters) and `ADMIN_PASSWORD`. `.env` is git-ignored.
2. `docker compose up -d --build`
3. Open the gateway's Swagger UI at http://localhost:5100/swagger and pick a service in the top-right dropdown.

| URL | What |
|---|---|
| http://localhost:5100/swagger | Swagger UI of all services, through the gateway |
| http://localhost:5100/api/... | The REST API |
| ws://localhost:5100/hubs/chat | SignalR chat hub (`access_token` query parameter) |
| http://localhost:15673 | RabbitMQ management UI (`RABBITMQ_USER` / `RABBITMQ_PASSWORD`) |
| `localhost,14331` … `localhost,14335` | SQL Servers of identity, movies, actors, cast and chat (in that order), user `sa` (`SQL_SA_PASSWORD`), bound to 127.0.0.1 for inspection only |

On the first start each service creates its database through EF Core migrations. `movies`, `actors` and `cast` load the sample catalog (5 movies, 10 actors, 14 roles), and `identity` creates the Admin and Member roles and the default admin (`ADMIN_EMAIL` / `ADMIN_PASSWORD`). Data lives in Docker volumes; `docker compose down -v` deletes it.

## Authentication

`POST /api/account/login` (or `/api/account/register`) returns a JWT `accessToken`. Send it as `Authorization: Bearer <token>`; in Swagger UI, click **Authorize** and paste it. Every service validates the token with the shared `JWT_KEY`. The roles are the same as in ServerWebLab: guests read movies and public chat messages, members also post, and admins manage everything.

A token is valid for `JWT_LIFETIME_MINUTES` (60 by default). There is no logout endpoint; the client discards the token.

## Differences from the ServerWebLab WebAPI

- Movies and actors are created and edited without `actorIds` / `movieIds`. Roles are managed only through the `cast` service (`/api/movie-actors`), which owns them. Movies still list their actors and cast, and actors their movies.
- Sign-in uses JWT bearer tokens instead of the Identity cookie, so `logout` is gone and `register` / `login` return the token.
- Only `chat` reacts to a role change or lock right away. The other services trust the token's role until it expires.
- The users list's message count comes from the `chat` service's `UserMessageCountChanged` events.

## Tests

The Postman collection in `postman/` runs through the gateway and covers every service, the permissions and the cross-service events. It creates temporary records and deletes them at the end:

```bash
npx newman run postman/Cinema101.Microservices.postman_collection.json --env-var "adminPassword=<ADMIN_PASSWORD>"
```

Requests that depend on an event reaching another service first wait `propagationDelayMs` (1500 ms).

## Development

- Build: `dotnet build ServerWebLabMicroservices.slnx` (needs .NET SDK 9.0.200 or newer for `.slnx`; the projects target `net8.0`).
- Layout: `src/BuildingBlocks/Cinema.Contracts` (event records shared by all services), `src/BuildingBlocks/Cinema.ServiceDefaults` (JWT, Swagger, MassTransit, EF Core setup, `ServiceResult`, auditing, sample data), `src/Services/Cinema.*` (one project per service) and `src/Gateway/Cinema.Gateway`.
- Package versions are central, in `Directory.Packages.props`. MassTransit stays on 8.x, the last Apache-2.0 version.
- Add a migration (the connection string is only needed for the tooling to start; nothing connects):

  ```bash
  dotnet tool restore
  ConnectionStrings__Default="Server=localhost,14333;Database=Design;User Id=sa;Password=x;TrustServerCertificate=True" \
    dotnet ef migrations add <Name> --project src/Services/Cinema.<Service> --output-dir Data/Migrations
  ```

## Known limitations

- Events are published right after the database save, without a transactional outbox. If RabbitMQ fails at that moment, a replica can miss the change until the next startup sync. A deletion missed this way is not repaired by the sync.
- The five SQL Server containers share one `sa` password (`SQL_SA_PASSWORD`), and each service connects as `sa` to its own server.
