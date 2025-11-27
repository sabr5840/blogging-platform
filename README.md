# Task 01 – MongoDB Data Model for Blogging Platform

## Introduction

I denne opgave designer jeg en datamodel til en blogging-platform i MongoDB. Platformen har brugere, blogs, posts og comments. Jeg bruger MongoDBs dokument-baserede model og følger best practices som at designe efter access patterns, bruge embedded documents til tæt relaterede data og references til data, der kan vokse meget eller genbruges mange steder.

## Collections overview

Jeg bruger fire collections:

- `users` – information om brugere
- `blogs` – brugerens blogs
- `posts` – blogindlæg
- `comments` – kommentarer til posts

Relationerne er:

- En `user` kan have flere `blogs`.
- En `blog` kan have flere `posts`.
- En `post` kan have mange `comments`.
- En `user` kan også være forfatter til `posts` og `comments`.

## users collection

Eksempel på dokument i `users`:

```json
{
  "_id": ObjectId("..."),
  "username": "sabrina",
  "email": "sabrina@example.com",
  "passwordHash": "hashed-password-here",
  "displayName": "Sabrina H.",
  "bio": "I write about tech and study CS.",
  "createdAt": ISODate("2025-11-24T10:00:00Z")
}
```

`_id` bruges som primær nøgle og refereres fra `blogs`, `posts` og `comments` via `ownerId` / `authorId`. Jeg embedder ikke blogs eller posts inde i `users`, fordi der potentielt kan være mange, og de typisk loades separat.

## blogs collection

Eksempel på dokument i `blogs`:

```json
{
  "_id": ObjectId("..."),
  "ownerId": ObjectId("..."),
  "title": "Sabrinas Tech Blog",
  "description": "My thoughts on code and study life.",
  "createdAt": ISODate("2025-11-24T11:00:00Z"),
  "isPublic": true,
  "tags": ["tech", "cs", "student"],
  "stats": {
    "postCount": 12,
    "followerCount": 150
  }
}
```

Her gemmer jeg en reference til blog-ejeren via `ownerId`. Jeg embedder et lille `stats`-subdokument med aggregerede tal, fordi det læses ofte og er hurtigt at opdatere.

## posts collection

Eksempel på dokument i `posts`:

```json
{
  "_id": ObjectId("..."),
  "blogId": ObjectId("..."),
  "authorId": ObjectId("..."),
  "title": "How I use MongoDB in my projects",
  "slug": "how-i-use-mongodb",
  "content": "Long text...",
  "summary": "Short intro...",
  "tags": ["mongodb", "backend", "nosql"],
  "status": "published",
  "createdAt": ISODate("2025-11-24T12:00:00Z"),
  "updatedAt": ISODate("2025-11-24T13:00:00Z"),
  "stats": {
    "viewCount": 245,
    "likeCount": 18,
    "commentCount": 7
  },
  "recentComments": [
    {
      "commentId": ObjectId("..."),
      "authorId": ObjectId("..."),
      "authorName": "Another User",
      "text": "This was super helpful, thanks!",
      "createdAt": ISODate("2025-11-24T13:30:00Z")
    }
  ]
}
```

Jeg refererer til både `blogs` og `users` i stedet for at embedde dem. Samtidig denormaliserer jeg lidt ved at have `stats` og `recentComments` direkte på posten, så UI’et hurtigt kan vise antal kommentarer og de seneste få kommentarer uden ekstra queries.

## comments collection

Eksempel på dokument i `comments`:

```json
{
  "_id": ObjectId("..."),
  "postId": ObjectId("..."),
  "authorId": ObjectId("..."),
  "text": "Great post! Thanks for sharing.",
  "createdAt": ISODate("2025-11-24T13:20:00Z"),
  "updatedAt": ISODate("2025-11-24T13:25:00Z"),
  "isDeleted": false
}
```

Jeg lægger comments i en separat collection, fordi antallet pr. post kan være meget højt, og fordi man typisk vil paginere dem (fx 20 ad gangen). Det ville ikke være hensigtsmæssigt at have et kæmpe embedded array med alle kommentarer inde i `posts`.

## Relationships & access patterns

Typiske queries, som min datamodel understøtter:

- Find alle blogs for en bruger:

```js
db.blogs.find({ ownerId: <userId> })
```

- Find alle posts for en blog:

```js
db.posts.find({ blogId: <blogId> }).sort({ createdAt: -1 })
```

- Find én post og vis de seneste kommentarer:

```js
db.posts.findOne({ _id: <postId> })
db.comments.find({ postId: <postId> }).sort({ createdAt: -1 }).limit(20)
```

- Find alle kommentarer skrevet af en bestemt user:

```js
db.comments.find({ authorId: <userId> })
```

Jeg vil typisk oprette indexes på `blogs.ownerId`, `posts.blogId`, `posts.authorId`, `posts.createdAt`, `comments.postId` og `comments.authorId`.

## Design choices, trade-offs & benefits

Jeg har valgt at bruge en blanding af references og let denormalisering:

- **References** bruges mellem users, blogs, posts og comments (`ownerId`, `blogId`, `postId`, `authorId`), fordi:

  - Antallet af posts og comments kan vokse uden øvre grænse.
  - Det følger MongoDBs best practice om at embedde, når datasættet er begrænset, og at bruge references, når data kan vokse meget eller skal genbruges flere steder.
  - Jeg undgår meget store dokumenter, som ellers ville opstå, hvis alle posts lå inde i `blogs`, eller alle comments lå inde i `posts`.

- **Embedded subdocuments** bruges til små, tæt relaterede data:
  - `stats` på `blogs` og `posts` indeholder små aggregerede værdier, som ofte vises i UI’et.
  - `recentComments` på `posts` indeholder kun et lille udsnit (fx de seneste 3–5 kommentarer), så dokumentet ikke bliver for stort.

**Trade-offs:**

- Ulempen ved references er, at jeg nogle gange skal lave flere queries for at hente komplette data (fx post + alle comments). Det er en bevidst trade-off for at få mere fleksible og mindre dokumenter.
- Ved at denormalisere `commentCount` og `recentComments` tilføjer jeg risiko for inkonsistens, hvis data ikke opdateres korrekt begge steder. Til gengæld får jeg hurtigere læsninger til de mest brugte views, hvilket er vigtigt i en blogging-platform.

**Benefits:**

- Modellen er skalerbar, fordi antallet af posts og comments kan øges uden at ramme dokumentstørrelsesgrænserne.
- Den er designet efter forventede access patterns (vis blogs, posts, kommentarer) og udnytter MongoDBs styrker med dokumenter, embedded data og fleksibel schema.
- Ved at bruge references på tværs af collections kan jeg også nemt tilføje nye funktioner senere (fx likes, tags, følgerelationer) uden at skulle ændre en masse store embedded strukturer.

## Implementation and Architecture

I Task 02 har jeg implementeret datamodellen i C# med MongoDB .NET Driver.
Løsningen er delt op i tre lag:

- **Domain**: indeholder POCO-klasserne `User`, `Blog` og `Post`. Disse klasser bruger MongoDBs Bson-attributter til at mappe til dokumenter i MongoDB.
- **Infrastructure**: indeholder `MongoDbSettings` og `MongoDbContext`, som kapsler oprettelsen af `MongoClient` og `IMongoDatabase` væk.
  Derudover findes repository-interfaces (`IBlogRepository`, `IPostRepository`) og deres MongoDB-implementeringer (`MongoBlogRepository`, `MongoPostRepository`).
- **API (Program.cs)**: eksponerer en minimal Web API med endpoints til CRUD på blogs og posts. Endpoints afhænger kun af repository-interfaces og kender ikke til MongoDB direkte.

Denne arkitektur gør det muligt at skifte database ved kun at ændre infrastructure-laget. Hvis jeg fx ville bruge en SQL-database i stedet for MongoDB, kunne jeg beholde domænemodeller og endpoints uændret og blot implementere nye repositories og en anden DbContext, og registrere dem i dependency injection.

# Redis features in the blogging platform

This document briefly describes how I use Redis in my blogging platform for the course tasks.

## Task 01 – Caching blog posts

**Goal:** Make fetching posts faster and reduce load on MongoDB by using Redis as a cache.

### How it works

- When a post is requested via `GET /posts/{id}`, the API:

  1. Tries to get the post from Redis.
  2. If not found, reads it from MongoDB.
  3. Stores the post in Redis for next time.

- When a post is created or updated, the cache is kept in sync.

### Relevant components

- `IPostCache` (interface)
- `RedisPostCache` (implementation using StackExchange.Redis)
- `MongoPostRepository` (MongoDB access)
- Endpoints in `Program.cs`:
  - `POST /blogs/{blogId}/posts` (creates post and writes it to cache)
  - `GET /posts/{id}` (reads through cache)
  - `PUT /posts/{id}/content` (updates post and invalidates cache)
  - `DELETE /posts/{id}` (deletes post and invalidates cache)

## Rate limiting comments

**Goal:** Avoid spam comments by limiting how many comments a user can post.

### How it works

- For each comment attempt, Redis keeps a counter per user: `comments:{userId}`.
- When the user posts a comment:
  1. The API increments the counter in Redis.
  2. If the new value is within the limit (e.g. ≤ 10), the comment is accepted.
  3. If the limit is exceeded, the API returns HTTP 429 (Too Many Requests), and the comment is rejected.

### Relevant components

- `ICommentRateLimiter` (interface)
- `RedisCommentRateLimiter` (implementation using StackExchange.Redis)
- `CreateCommentRequest` (request DTO)
- Endpoint in `Program.cs`:
  - `POST /posts/{postId}/comments` (checks rate limit and either creates or rejects the comment)

---

Both features share the same Redis connection, configured in `Program.cs` via `IConnectionMultiplexer` and a connection string in `appsettings.Development.json` (`ConnectionStrings:Redis`).

## Caching af blog posts med Redis

Formålet er at hente blog‑indlæg hurtigere og aflaste MongoDB.  
Jeg har introduceret et dedikeret cache‑lag:

- **IPostCache** (interface) definerer tre metoder:
  - `GetPostAsync(postId)` – læser et enkelt post fra cachen.
  - `SetPostAsync(post, expiration)` – gemmer et post i cachen med evt. TTL.
  - `InvalidatePostAsync(postId)` – fjerner et post fra cachen.
- **RedisPostCache** implementerer IPostCache og bruger `StackExchange.Redis`:
  - Posts gemmes som JSON‑serialiserede strings i Redis (`StringSetAsync`).
  - Der sættes TTL via `KeyExpireAsync`, fx 5 minutter.
- I **Program.cs** er IPostCache registreret som `Singleton`, og cache bruges direkte i endpoints:
  - Ved **GET `/posts/{id}`** prøver API’et først at hente fra cache; hvis miss, læser den fra MongoDB og gemmer resultatet i cachen.
  - Ved **POST `/blogs/{blogId}/posts`** bliver det nyoprettede post lagt i cache.
  - Ved **PUT `/posts/{id}/content`** og **DELETE `/posts/{id}`** bliver cachen invalidated for det pågældende post.

På den måde fungerer Redis som et simpelt, gennemsigtigt cache‑lag rundt om Mongo‑repositoriet, uden at resten af applikationen skal vide noget om Redis.

---

## Rate limiting af comments med Redis

Her er målet at undgå comment‑spam ved at begrænse, hvor mange kommentarer en bruger kan poste.

Jeg har tilføjet et lille rate‑limit‑lag:

- **ICommentRateLimiter** (interface) med metoden:
  - `CanPostCommentAsync(userId)` – returnerer `true/false` afhængig af, om brugeren stadig er inden for grænsen.
- **RedisCommentRateLimiter** implementerer interfacet og bruger `StringIncrementAsync` i Redis:
  - Nøgler ser fx sådan ud: `comments:{userId}`.
  - Hver gang en bruger poster en kommentar, incrementer vi tælleren i Redis.
  - Hvis tallet overstiger en simpel grænse (fx 10), returneres `false`.
- I **Program.cs** injiceres `ICommentRateLimiter` i kommentars‑endpointet:
  - Ved **POST `/posts/{postId}/comments`** kaldes `CanPostCommentAsync(userId)`.
  - Hvis brugeren **har overskredet** grænsen, returnerer API’et HTTP **429 (Too Many Requests)** med en passende fejlbesked.
  - Ellers “gemmes” kommentaren (simuleret objekt) og returneres med HTTP 201.

Løsningen viser, hvordan Redis kan bruges som hurtigt in‑memory lager til tællere og rate‑limiting uden at komplicere domænelaget.

---

## Full‑text search med Redis Stack (RediSearch)

Her er målet at tilbyde en hurtig søgefunktion, der kan finde posts ud fra søgeord i titel og content, ved at bruge Redis’ FT‑modul (RediSearch).

Jeg har lavet et dedikeret søge‑lag:

- **IPostSearchService** (interface) med metoder:
  - `IndexPostAsync(post)` – indexerer et post i Redis.
  - `RemovePostAsync(postId)` – fjerner et post fra søge‑indekset.
  - `SearchPostsAsync(query, offset, limit)` – returnerer en liste af posts, der matcher søgningen.
- **RedisPostSearchService** implementerer interfacet og bruger `NRedisStack`:
  - Der oprettes et FT‑index én gang via `FT.CREATE`:
    - Index‑navn: `idx:blogposts`.
    - Data‑type: `JSON` med prefix `post:`.
    - Felter: `$.Content` (alias `content`) og `$.Title` (alias `title`) som tekstfelter.
  - Hvert post gemmes i Redis som JSON under nøglen `post:{postId}` via `JSON().SetAsync`.
  - Ved søgning bruges `FT.SEARCH` til at finde matchende keys, hvorefter de tilhørende posts hentes igen fra MongoDB via `IPostRepository` (Mongo forbliver “source of truth”).
- I **Program.cs** integreres søgetjenesten i endpoints:
  - Ved **POST `/blogs/{blogId}/posts`**:
    - Posten gemmes først i MongoDB.
    - Derefter indexeres den i Redis via `IndexPostAsync` (write‑through‑strategi).
  - Ved **PUT `/posts/{id}/content`**:
    - Mongo‑dokumentet opdateres.
    - Cachen invaliders.
    - Det opdaterede post reindexeres i Redis.
  - Ved **DELETE `/posts/{id}`**:
    - Posten slettes fra MongoDB.
    - Cachen invaliders.
    - Posten fjernes fra FT‑indekset via `RemovePostAsync`.
  - Endpointet **GET `/posts/search?q=...`** kalder `SearchPostsAsync(q, 0, 10)` og returnerer en liste af matchende posts.

Dette viser hvordan Redis Stack kan bruges som et hurtigt søgelag oven på MongoDB, hvor Mongo er den primære database, og Redis holdes løbende i sync gennem write‑through og re‑indeksering ved ændringer.

### CQRS og adskillelse af læse-/skriveoperationer

I denne del har jeg implementeret **CQRS** i min blogging platform ved at adskille læse- og skriveoperationer for _posts_.  
Læsninger (f.eks. “Get post by id”) går via et **query-lag**, som bruger **MongoDB** som read-model og udnytter **Redis** som cache for hurtigere opslag.  
Skrivninger (**Create/Update/Delete post**) går via **command-handlers**, der skriver til både **MongoDB** (for at holde read-modellen opdateret) og en **SQL-database** via et særskilt `IPostWriteRepository`.

Samtidig bliver cachen opdateret eller invalidéret, og Redis full-text søgeindekset holdes synkroniseret, så data er konsistent på tværs af systemet.  
På den måde udnytter løsningen styrkerne fra både en dokumentdatabase (MongoDB) og en relationel database (SQL), samtidig med at der er en klar adskillelse mellem reads og writes.

## Synkronisering mellem write- og read-side (CQRS + events)

Efter vi havde separeret **write**- og **read**-operationer i Task 01, har jeg i Task 02 implementeret en simpel synkroniseringsmekanisme, så data på read-siden (Mongo + Redis) automatisk følger med ændringerne på write-siden (SQL).

**Hovedidé:**

- **Write-side**: skriver til en relationsdatabase via `IPostWriteRepository` og `PostCommandService`.
- **Read-side**: læser fra MongoDB og bruger Redis til cache og full-text search.
- **Synkronisering** sker via _domain events_ og en lokal in-memory _event bus_.

**Domain events:**

- `IDomainEvent` (fælles interface)
- `PostCreatedEvent(Post Post)`
- `PostContentUpdatedEvent(string PostId, string NewContent)`
- `PostDeletedEvent(string PostId)`

**Event bus (lokal message queue):**

- `InMemoryDomainEventBus` bruger en  
  `ConcurrentDictionary<Type, List<Func<IDomainEvent, Task>>>`  
  til at mappe en event-type til en liste af handlers.
- `PublishAsync` kører alle registrerede handlers for den givne event-type.

**Flow (eksempler):**

- Når en post oprettes via `PostCommandService.CreatePostAsync`:

  1. Der skrives til SQL (write-model).
  2. Der publiseres et `PostCreatedEvent`.
  3. En handler (registreret i `Program.cs`) opdaterer read-siden:
     - Opretter posten i Mongo (`IPostRepository`),
     - opdaterer Redis-cache (`IPostCache`),
     - og indexerer posten i RediSearch (`IPostSearchService`).

- Når indholdet opdateres eller en post slettes:
  - SQL opdateres/sletter via command service,
  - der publiseres hhv. `PostContentUpdatedEvent` eller `PostDeletedEvent`,
  - handlers sørger for at Mongo, cache og search holdes i sync med write-siden.
