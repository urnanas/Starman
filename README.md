# Starman - API de Visibilidade Celeste

Mini-API que integra com a [Astronomy API](https://docs.astronomyapi.com/) para fornecer informações sobre quais corpos celestes estão visíveis no céu, dado uma localização geográfica e hora.

**Arquitetura:** Clean Architecture com Domain-Driven Design (entidades anêmicas em Domain, orquestração em Application, implementações em Infrastructure).

## Setup

### 1. Postgres 18 (local)

Certifique-se de que o PostgreSQL está rodando em `localhost:5432`.

```bash
# Criar banco de dados
createdb starman_db

# Testar conexão
psql -h localhost -U postgres -d starman_db
```

**⚠️ ATENÇÃO:** Ajuste a connection string em `appsettings.json` com suas credenciais Postgres reais se a senha não for `postgres`.

### 2. Aplicar migrations

```bash
cd d:\Git\Starman
dotnet ef database update -p Starman.Infrastructure -s Starman.API
```

Isso criará as tabelas e inserirá 3 usuários seed:
- **João** / senha: `senha123`
- **Yohana** / senha: `senha123`
- **Eduardo** / senha: `senha123`

### 3. Rodar a API

```bash
cd Starman.API
dotnet run
```

A API estará em `https://localhost:7042` (ou `http://localhost:5118`).

Swagger disponível em `https://localhost:7042/swagger`.

## Endpoints

### `POST /api/auth/login`

Autentica um usuário e retorna JWT.

**Request:**
```json
{
  "nome": "João",
  "senha": "senha123"
}
```

**Response:**
```json
{
  "token": "eyJhbGc...",
  "nome": "João"
}
```

Use o token no header: `Authorization: Bearer {token}`

---

### `GET /api/sky?latitude=X&longitude=Y&elevation=Z`

Retorna os corpos celestes visíveis agora, ranqueados por brilho, com:
- Altitude (graus acima do horizonte; >0 = visível)
- Azimute (0–360°; pra qual direção apontar)
- Magnitude (brilho)
- Direção cardinal (N, NO, O, OSO, etc.)
- Janela de visibilidade (tempo até desaparecer)
- Uma frase em português descrevendo o melhor corpo visível

**Query params:**
- `latitude` (float): em graus decimais, ex.: -23.5505 (São Paulo)
- `longitude` (float): em graus decimais, ex.: -46.6333 (São Paulo)
- `elevation` (float, optional): em metros; default = 0

**Exemplo:**
```
GET /api/sky?latitude=-23.5505&longitude=-46.6333&elevation=760
Authorization: Bearer {token}
```

**Response:**
```json
{
  "visibleBodies": [
    {
      "bodyName": "Venus",
      "altitude": 22.95,
      "azimuth": 311.13,
      "cardinalDirection": "NO",
      "magnitude": -3.97,
      "visibilityWindow": "até 20:15 (aprox.)",
      "descrition": ""
    },
    {
      "bodyName": "Jupiter",
      "altitude": 26.23,
      "azimuth": 320.12,
      "cardinalDirection": "NO",
      "magnitude": -1.86,
      "visibilityWindow": "até 20:45 (aprox.)",
      "descrition": ""
    }
  ],
  "mainMessage": "Boa noite, João. Se você olhar para o NO (Noroeste) nos próximos minutos, poderá ver Venus brilhando no céu (magnitude -3.97). até 20:15 (aprox.)."
}
```

---

## Configuração (secrets)

As credenciais da Astronomy API estão em `appsettings.json` — **NUNCA commite credenciais reais em produção**. Use `dotnet user-secrets` pra dev:

```bash
# Set secrets localmente
dotnet user-secrets set "Astronomy:ApplicationId" "976ceef0-2366-496a-8cc6-3074ab9e4b3d" -p Starman.API
dotnet user-secrets set "Astronomy:ApplicationSecret" "..." -p Starman.API
dotnet user-secrets set "Jwt:Secret" "sua-chave-secreta-min-32-chars" -p Starman.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..." -p Starman.API
```

A `appsettings.json` já tem valores padrão de dev, mas **mude a senha do Postgres** se a sua for diferente de `postgres`.

---

## Lógica de Visibilidade

O endpoint `/sky` chama a Astronomy API e:

1. Busca **todas** as posições dos corpos (Sun, Moon, Mercury, Venus, Earth, Mars, Jupiter, Saturn, Uranus, Neptune, Pluto) no instante atual.
2. Filtra:
   - **Altitude > 5°** (acima do horizonte, evitando refração perto da borda)
   - **Sol < -6°** (céu escuro o bastante; crepúsculo civil já passou)
   - **Magnitude ≤ ~4** (brilho visível a olho nu em cidade)
3. Ranqueia por brilho (menor magnitude = mais brilhante).
4. Estima o tempo de visibilidade (taxa: ~2.5 min por grau de altitude até o horizonte).
5. Converte azimute (0–360°) para ponto cardeal português (N, NNE, NE, ..., NO, NNO).

---

## Detalhes técnicos

### Auth
- JWT com HS256
- Validade: 24h
- Issuer: "Starman"
- Audience: "StarmanClient"
- Claims: `NameIdentifier` (userId), `Name` (nome do usuário)

### Database
- **EF Core 8.0** com **Npgsql**
- **BCrypt** para hash de senha (workfactor: default)
- Tabela `Users(Id, Nome, PasswordHash)`

### Cache
- **IMemoryCache** por (lat, lon, hora arredondada) — TTL 30 min
- Evita spam à Astronomy API

### Astronomy API
- **Basic Auth** (base64 de `appId:appSecret`)
- Endpoint principal: `GET /api/v2/bodies/positions`
- Rate limit: 429 por IP (sem quota oficial documentada)

---

## ⚠️ Avisos de segurança

1. **Credenciais expostas**: O `applicationSecret` da Astronomy API está versionado em `appsettings.json` (por ser um trabalho de faculdade). **Nunca faça isso em produção** — use `user-secrets`, variáveis de ambiente ou Azure Key Vault.

2. **JWT Secret**: Mude o `Jwt:Secret` em produção para uma chave forte (≥32 caracteres).

3. **HTTPS obrigatório**: Em produção, force HTTPS e configure CORS corretamente (`AllowedHosts`).

4. **Postgres**: Mude a senha padrão `postgres` e configure autenticação de rede (`pg_hba.conf`).

5. **Validation**: Os endpoints aceitam qualquer latitude/longitude — em produção, valide se estão dentro de ranges válidos (-90..90 lat, -180..180 lon).

---

## Desenvolvimento

### Estrutura

```
Starman.sln
├─ Starman.Domain/           Entidade User (anêmica)
├─ Starman.Application/       Interfaces, DTOs, Services (orquestração)
├─ Starman.Infrastructure/    EF Core, Astronomy API, Auth, Hash
└─ Starman.API/              Controllers, Program.cs, appsettings
```

### Build & Test

```bash
dotnet build
dotnet run -p Starman.API
```

Swagger em: `https://localhost:7042/swagger`

---

## Trabalho de Faculdade

**Objetivo:** Mini-API com autenticação JWT, integração com API externa (Astronomy), persistência em Postgres e lógica de negócio em Clean Architecture.

**Componentes:**
- ✅ Clean Architecture (Domain, Application, Infrastructure, API)
- ✅ Domínio anêmico (User sem lógica)
- ✅ JWT com 24h
- ✅ Astronomy API (altitude + azimute)
- ✅ Postgres + EF Core + migrations
- ✅ Cache em memória
- ✅ 3 usuários seed
- ✅ Swagger/OpenAPI

**Features bônus não implementados:**
- Star Chart (mapa do céu em PNG)
- Moon Phase (imagem da fase da lua)
- Eventos de eclipse

---

**Autor:** Gerado com Claude Code + Astronomy API  
**Data:** 2026-06-06  
**Status:** ✅ Compilado, pronto pra testar
