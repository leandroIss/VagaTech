# VagaTech: front-end (Angular)

SPA em Angular (standalone components, signals e lazy loading) que consome a API em `../backend`.

```bash
npm install
npm start        # http://localhost:4200 (API esperada em http://localhost:8080)
npm run build    # produção: dist/TCC-Ford-Enter/browser
```

## Configuração

- `src/environments/environment.ts`: URL da API em desenvolvimento.
- `src/environments/environment.production.ts`: **troque `apiUrl` pela URL pública da API** antes do build de produção
  (o `angular.json` já faz a substituição automática).
- A API precisa liberar a origem do front em `Cors__Origins`.

## Estrutura

```
src/app
├─ core/        auth, interceptor JWT (401 leva ao login), serviços HTTP (espaços, reservas, planos, painel)
├─ pages/       home, espacos, espaco-detalhe, planos, login, registro, painel, anunciar-espaco, contato, termos, privacidade
└─ shared/      header, footer, carrossel, espaco-card, models da API e utilitários (formatação, erros)
```

Mais detalhes (endpoints, regras de negócio e deploy) no [README da raiz](../README.md).
