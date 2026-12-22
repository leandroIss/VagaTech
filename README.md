# VagaTech

Marketplace de espaços comerciais ociosos (corredores, halls, praças de circulação, quiosques, salas e coworkings).
Proprietários anunciam o espaço e recebem pedidos de reserva por **2 a 4 meses**. Empreendedores comparam fluxo de
pessoas, metragem, valor e disponibilidade antes de reservar. A plataforma ganha com **assinatura (Pro)**, **taxa sobre
as reservas** e **destaques**.

Projeto Final (TCC) evoluído de front-end Angular para **aplicação full stack** e entregue como **Desafio Sprint 04
(Implantação e Documentação de Sistemas)**.

```
vagatech/
├─ backend/    API ASP.NET Core 8 + PostgreSQL (Docker)
├─ frontend/   Angular (SPA)
└─ docs/       documentação funcional e coleção do Postman
```

## Tecnologias

| Camada | Tecnologia |
|---|---|
| API | ASP.NET Core Web API (.NET 8, C# 12), Entity Framework Core 8, FluentValidation, Swagger/OpenAPI |
| Banco | PostgreSQL 16 (Npgsql). Neon ou Supabase em produção |
| Segurança | JWT (HS256), BCrypt (work factor 12), RBAC, proteção contra IDOR, rate limiting, CORS restrito |
| Front-end | Angular (standalone components, signals, lazy loading), RxJS |
| Infra | Docker, Docker Compose, Render/Railway (API), Vercel/Netlify (front) |
| Testes | xUnit (regras de negócio), coleção do Postman |

## Arquitetura do back-end

```
backend/src
├─ VagaTech.Domain          entidades, enums e exceção de regra de negócio (sem dependências)
├─ VagaTech.Application     DTOs, validadores, serviços e regras puras (CalculoFinanceiro, Disponibilidade)
├─ VagaTech.Infrastructure  EF Core (AppDbContext), JWT, BCrypt, gateway de pagamento simulado, seed
└─ VagaTech.Api             controllers, middleware de erros (ProblemDetails), Program.cs, Dockerfile
```

Pontos de projeto que valem destaque:

- **Anti-overbooking em duas camadas**: validação no serviço (transação `Serializable`) e uma constraint `EXCLUDE USING gist`
  no PostgreSQL que impede, no próprio banco, dois períodos sobrepostos para o mesmo espaço.
- **Snapshot financeiro**: cada reserva grava valor bruto, percentual e valor da taxa e líquido do proprietário no momento
  da criação, então mudanças futuras de plano ou de taxa não alteram o histórico.
- **Soft delete** em usuários e espaços (`Ativo = false`): o histórico financeiro nunca se perde.
- **Disponibilidade calculada** a partir das reservas (`disponivel`, `poucos-dias`, `ocupado`), nunca digitada.
- **Anti-IDOR**: o `UsuarioId` vem sempre do token. Recurso de outra pessoa responde `404`.
- **Erros padronizados** (RFC 7807) com um campo `codigo` estável, como `LIMITE_PLANO_FREE` e `PERIODO_INDISPONIVEL`.

## Rodar no Visual Studio (passo a passo rápido)

Requisitos: Visual Studio 2022 (17.8+) com a carga **ASP.NET e desenvolvimento para a Web**, Docker Desktop e Node.js LTS.

1. Dê dois cliques em `1-iniciar-banco.bat` (sobe o PostgreSQL no Docker).
2. Abra `backend\VagaTech.sln` no Visual Studio, defina **VagaTech.Api** como projeto de inicialização e aperte **F5**.
   O Swagger abre em `http://localhost:8080/swagger` e a API cria as tabelas e os dados de demonstração sozinha.
3. Dê dois cliques em `2-iniciar-front.bat` e acesse `http://localhost:4200`.

Login de teste: `proprietario@vagatech.com.br` (Pro) ou `empreendedor@vagatech.com.br` (Free), senha `vaga123`.

## Executar localmente

### Opção A: Docker (API + banco)

```bash
cd backend
docker compose up --build
# Swagger: http://localhost:8080/swagger
```

Sobe PostgreSQL e a API com dados de demonstração (`Seed__Habilitado=true`, senha `vaga123`).

### Opção B: .NET SDK 8 + PostgreSQL próprio

```bash
cd backend/src/VagaTech.Api
# ajuste ConnectionStrings:Default em appsettings.Development.json
dotnet run
```

### Front-end

```bash
cd frontend
npm install
npm start          # http://localhost:4200  (usa a API em http://localhost:8080)
```

### Contas de demonstração (quando o seed está ativo)

| E-mail | Perfil |
|---|---|
| `proprietario@vagatech.com.br` | Plano Pro, dono dos 7 espaços de exemplo |
| `empreendedor@vagatech.com.br` | Plano Free (use para testar o limite de 1 espaço e as reservas) |
| `admin@vagatech.com.br` | Admin (pode apagar qualquer anúncio) |

A senha é a definida em `Seed__SenhaDemo` (padrão local: `vaga123`).

## Variáveis de ambiente (API)

| Variável | Obrigatória | Descrição |
|---|---|---|
| `DATABASE_URL` | sim (produção) | URL `postgresql://usuario:senha@host/banco?sslmode=require` (Neon/Supabase). Alternativa: `ConnectionStrings__Default` |
| `Jwt__Key` | sim | Segredo do JWT, mínimo de 32 caracteres (`openssl rand -base64 48`) |
| `Cors__Origins` | sim (produção) | Origens do front separadas por vírgula |
| `Seed__Habilitado` / `Seed__SenhaDemo` | não | Cria contas e espaços de demonstração se o banco estiver vazio |
| `DB_TRUST_SERVER_CERTIFICATE` | não | `true` se o SSL do Supabase falhar |
| `Webhook__Secret` | não | Segredo HMAC do webhook do gateway de pagamento |
| `Plataforma__*` | não | Taxas, limites, prazo da reserva, preços (padrões em `appsettings.json`) |

Veja `backend/.env.example`. **Nunca versione segredos.**

## Deploy em produção (gratuito)

1. **Banco**: crie um projeto no [Neon](https://neon.tech) (ou Supabase) e copie a connection string para `DATABASE_URL`.
2. **API no Render**: *New > Web Service* > repositório do GitHub > **Root Directory** `backend` > Runtime **Docker**.
   Cadastre as variáveis acima, com **Health Check Path** `/health`. A API cria as tabelas e a constraint na primeira
   inicialização. No plano gratuito ela dorme após inatividade, então a primeira requisição pode levar alguns segundos.
   (Há também um `render.yaml` opcional.)
3. **Front na Vercel/Netlify**: edite `frontend/src/environments/environment.production.ts` com a URL pública da API e
   publique (`npm run build`, saída em `dist/TCC-Ford-Enter/browser`). O fallback de SPA já está configurado
   (`vercel.json` e `public/_redirects`).
4. **CORS**: volte na API e inclua a URL do front em `Cors__Origins`.
5. **Validação online**: abra `https://SUA-API/swagger`, importe `docs/VagaTech.postman_collection.json` e rode
   *Auth > Login*, *Espaços > Listar* e *Reservas > Criar*.

## Endpoints

Autenticação por `Authorization: Bearer <token>`. Documentação interativa em `/swagger`.

| Verbo e rota | Acesso | Descrição |
|---|---|---|
| `POST /api/auth/registro` | anônimo | Cria conta (plano Free) e devolve o token |
| `POST /api/auth/login` | anônimo | Login |
| `GET /api/auth/me` | logado | Perfil e plano |
| `GET /api/espacos` | anônimo | Lista com filtros e paginação. Destacados primeiro (Pro antes de Free) |
| `GET /api/espacos/{id}` | anônimo | Detalhe e períodos ocupados |
| `GET /api/espacos/sugestao-valor` | anônimo | Valor mensal sugerido (área e fluxo) |
| `GET /api/espacos/meus` | logado | Meus espaços |
| `POST /api/espacos` | logado | Cria espaço. Free: 1 ativo, o 2º retorna `403 LIMITE_PLANO_FREE` |
| `PUT /api/espacos/{id}` | dono | Atualiza |
| `DELETE /api/espacos/{id}` | dono ou admin | Soft delete (`409 RESERVAS_FUTURAS` se houver reserva em andamento) |
| `POST /api/espacos/{id}/destaque` | dono | Pro: incluso (até 3 ao mesmo tempo). Free: avulso simulado (1 por vez) |
| `DELETE /api/espacos/{id}/destaque` | dono | Remove o destaque |
| `POST /api/reservas` | logado | Cria reserva (2 a 4 meses). `409 PERIODO_INDISPONIVEL` se sobrepor |
| `GET /api/reservas/minhas` · `/recebidas` · `/{id}` | logado | Listagens e detalhe |
| `POST /api/reservas/{id}/confirmar` · `/recusar` | dono do espaço | Responde ao pedido |
| `POST /api/reservas/{id}/cancelar` | locatário | Cancela |
| `GET /api/planos` | anônimo | Planos, preços, taxas e limites |
| `GET /api/assinaturas/minha` | logado | Plano e uso |
| `POST /api/assinaturas/upgrade` | logado | Checkout simulado para o Pro (mensal ou anual) |
| `POST /api/assinaturas/cancelar` | logado | Cancela a renovação (Pro vale até o fim do período pago) |
| `POST /api/assinaturas/webhook` | gateway (HMAC) | Esqueleto para Stripe, Mercado Pago ou Asaas |
| `GET /api/painel/resumo` | logado | Faturamento líquido, taxas, reservas ativas, uso do plano |
| `GET /api/estatisticas/publicas` | anônimo | Números da plataforma (Home) |
| `POST /api/contato` | anônimo | Mensagem de contato |
| `GET /health` | anônimo | Health check |

## Testes

```bash
cd backend && dotnet test
```

Cobrem o cálculo da taxa (Free 10%, Pro 7%), a sugestão de valor e a disponibilidade derivada das reservas.
Os demais fluxos podem ser exercitados pela coleção do Postman em `docs/`.

## Limitações conhecidas

- O pagamento é **simulado** (`GatewaySimulado`). A integração real entra implementando `IGatewayPagamento` e tratando
  o webhook.
- O token JWT fica no `localStorage` do navegador (simples, mas exposto a XSS). Cookie HttpOnly seria o próximo passo.
- Não há refresh token nem recuperação de senha. Não há upload de imagens: o anúncio recebe o link `https://` da foto.
- O schema é criado por `EnsureCreated` mais SQL idempotente. Para versionar o schema, rode
  `dotnet ef migrations add Inicial`: o inicializador passa a usar `Migrate()` automaticamente.

## Documentação funcional

Veja [`docs/documentacao-funcional.md`](docs/documentacao-funcional.md).
