# Starman

API REST que integra com a [Astronomy API](https://docs.astronomyapi.com/) para informar quais corpos celestes estão visíveis no céu a partir de uma localização e horário. Autenticação via JWT e histórico de avistamentos por usuário.

## Arquitetura

Clean Architecture organizada por feature (vertical slice). As dependências apontam para dentro: a Application define as interfaces, a Infrastructure as implementa.

```
Starman.Domain/          Entidades (User, Sighting)
Starman.Application/      Contratos e DTOs por feature (Auth, Sky, History)
Starman.Infrastructure/   Implementações: EF Core, Astronomy API, JWT, BCrypt
Starman.API/             Controllers e composição (Program.cs)
```

## Stack

- .NET 8 / ASP.NET Core
- PostgreSQL 18 + EF Core 8 (Npgsql)
- JWT (HS256) + BCrypt
- IMemoryCache

## Setup

### 1. Banco

PostgreSQL rodando em `localhost:5432`. Criar o banco:

```bash
createdb starman_db
```

### 2. Configuração

Credenciais ficam em `Starman.API/appsettings.Development.json` (fora do controle de versão). O `appsettings.json` contém apenas placeholders. Estrutura esperada:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=starman_db;Username=postgres;Password=postgres"
  },
  "Jwt": {
    "Secret": "chave-com-no-minimo-32-caracteres"
  },
  "Astronomy": {
    "ApplicationId": "seu-application-id",
    "ApplicationSecret": "seu-application-secret"
  }
}
```

### 3. Migrations

```bash
dotnet ef database update -p Starman.Infrastructure -s Starman.API
```

Os usuários não são criados por seed; são inseridos diretamente no banco. O hash da senha é gerado com BCrypt.

### 4. Executar

```bash
cd Starman.API
dotnet run
```

API em `http://localhost:5075`. Swagger em `http://localhost:5075/swagger`.

## Endpoints

Todos os endpoints de `/sky` exigem o header `Authorization: Bearer <token>`.

### POST /login

Autentica e retorna um JWT (validade 24h).

Request:
```json
{ "name": "Eduardo", "password": "senha123" }
```

Response:
```json
{ "token": "eyJhbGc...", "name": "Eduardo" }
```

### GET /sky

Corpos celestes visíveis no momento, ordenados por brilho.

Query params: `latitude`, `longitude` (graus decimais), `elevation` (metros, opcional, default 0).

Response:
```json
{
  "visibleBodies": [
    {
      "bodyName": "Lua",
      "altitude": 76.5,
      "azimuth": 55.09,
      "cardinalDirection": "NE",
      "magnitude": -10.86,
      "visibilityStart": "03:56",
      "visibilityEnd": "07:56"
    }
  ],
  "mainMessage": "Boa noite, Eduardo. Se você olhar para o céu entre 03:56 e 07:56, ao seu nordeste, poderá ver Lua."
}
```

### GET /sky/forecast

Próximo horário de visibilidade de cada corpo celeste nos próximos 15 dias. Internamente consulta a Astronomy API em vários horários da noite.

Query params: `latitude`, `longitude`, `elevation` (opcional).

Response:
```json
{
  "bodies": [
    {
      "bodyName": "Vênus",
      "date": "2026-06-06",
      "time": "19:00",
      "altitude": 23.15,
      "azimuth": 311.36,
      "cardinalDirection": "NO",
      "magnitude": -3.97,
      "message": "Você poderá ver Vênus hoje, às 19:00, olhando para o noroeste."
    }
  ]
}
```

### POST /sky/history

Marca um avistamento como visto. O corpo da requisição é um item retornado por `/sky/forecast`.

Request:
```json
{
  "bodyName": "Vênus",
  "date": "2026-06-06",
  "time": "19:00",
  "altitude": 23.15,
  "azimuth": 311.36,
  "cardinalDirection": "NO",
  "magnitude": -3.97,
  "message": "Você poderá ver Vênus hoje, às 19:00, olhando para o noroeste."
}
```

Response: o registro persistido, com `id` e `seenAt`.

### GET /sky/history

Lista os avistamentos marcados pelo usuário autenticado, mais recentes primeiro. O histórico é isolado por usuário.

## Lógica de visibilidade

Um corpo é considerado visível quando:

- Altitude maior que 5 graus (acima do horizonte)
- Altitude do Sol menor que -6 graus (céu escuro, após o crepúsculo civil)
- Magnitude menor ou igual a 4 (brilho perceptível a olho nu)

O azimute (0–360 graus) é convertido em ponto cardeal (N, NNE, NE, ..., NO, NNO). As respostas são cacheadas em memória por localização e horário para reduzir chamadas à Astronomy API.

## Banco de dados

```
Users(Id, Name, PasswordHash)
Sightings(Id, UserId, BodyName, ObservationDate, Altitude, Azimuth,
          CardinalDirection, Magnitude, Message, SeenAt)
```

`Sightings.UserId` é chave estrangeira para `Users.Id`.

## Autenticação

- JWT HS256, validade de 24h
- Issuer `Starman`, Audience `StarmanClient`
- Claims: `NameIdentifier` (id do usuário), `Name` (nome)
- Senhas armazenadas como hash BCrypt
