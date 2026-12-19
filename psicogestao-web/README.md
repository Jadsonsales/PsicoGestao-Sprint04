# PsicoGestão

![Angular](https://img.shields.io/badge/Angular-22.3.1-DD0031?style=flat-square&logo=angular&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/Supabase-PostgreSQL-3ECF8E?style=flat-square&logo=supabase&logoColor=white)
![Render](https://img.shields.io/badge/Deploy-Render-46E3B7?style=flat-square&logo=render&logoColor=black)

Sistema de gestão clínica para psicólogos desenvolvido com foco em **sigilo ético (Resolução CFP)**, produtividade e isolamento de dados por profissional (**arquitetura multi-tenant**).

O frontend (`psicogestao-web`) foi construído com [Angular CLI](https://github.com/angular/angular-cli) `22.3.1`, utilizando *standalone components* e **Angular Signals**.

---

## 🌐 Ambientes em Produção

| Serviço | URL | Hospedagem |
| :--- | :--- | :--- |
| **Frontend (`psicogestao-web`)** | `https://psicogestao-web.onrender.com` | Render |
| **Backend (`PsicoGestao.Api`)** | `https://psicogestao-api.onrender.com` | Render |
| **Banco de Dados & Storage** | PostgreSQL + Bucket | Supabase |

---

## 🚀 Funcionalidades Principais

### Agenda Clínica (`features/agenda`)
* **Calendário mensal interativo** com navegação entre meses e atalho *Hoje*.
* **Indicadores visuais por dia**, diferenciando atendimentos **Online (Meet)** e **Presencial**.
* **Filtro dinâmico** da lista de atendimentos ao clicar em um dia específico.
* **Proteção de sigilo** com exibição apenas das iniciais do paciente na agenda.
* **Integração OAuth 2.0 com Google Calendar**: criação automática de eventos, geração de link do Google Meet e cancelamento tolerante a falhas.
* **Gerenciamento completo**: opções de **Cancelar** e **Excluir definitivamente** (removendo também as movimentações financeiras vinculadas no backend).

### Pacientes (`features/pacientes`)
* Cadastro clínico privado com **geração automática de iniciais** para a agenda.
* Controle de **TCLE** (Termo de Consentimento Livre e Esclarecido) — status ativo ou pendente.
* **Exclusão definitiva** da base com confirmação de segurança e remoção em cascata de agendamentos e lançamentos financeiros vinculados.

### Prontuário, Financeiro e Precificação
* Módulos integrados para acompanhamento clínico e evolução de prontuário.
* Lançamento automático de receitas ao agendar sessões.
* Ferramentas de precificação e planejamento.

### Autenticação e Experiência do Usuário
* Acesso autenticado via **JWT** com isolamento estrito por `ProfissionalId`.
* Suporte a **modo claro/escuro** e personalização da cor do tema na interface.

---

## 🛠️ Stack Tecnológica

| Camada | Tecnologias |
| :--- | :--- |
| **Frontend** | Angular `22.3.1`, TypeScript, SCSS, Angular Signals, `HttpClient` |
| **Backend** | C#, ASP.NET Core (`.NET 10.0`), Entity Framework Core `9.0` |
| **Banco de Dados (Produção)** | Supabase / PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL` `9.0.4`) |
| **Banco de Dados (Local)** | SQLite (`Microsoft.EntityFrameworkCore.Sqlite` `9.0.3` — `psico_clinica.db`) com suporte opcional a MySQL (`Pomelo.EntityFrameworkCore.MySql` `9.0.0`) |
| **Infraestrutura** | Render (Backend + Frontend) e Supabase (DB + Storage) |

---

## 🔌 APIs, Integrações e Bibliotecas

* **Google Cloud Console / OAuth 2.0** — Gerenciamento de credenciais (`ClientId`, `ClientSecret`, `RedirectUri`) e autenticação segura com a conta Google do profissional.
* **Google Calendar API (`Google.Apis.Calendar.v3` `1.78.0.4320`)** — Sincronização de agendamentos, geração automática de links do Google Meet e cancelamento tolerante a falhas.
* **Gemini API** — Integração com IA para transcrição/processamento de áudio e apoio aos registros clínicos no prontuário (mediante consentimento ativo via TCLE).
* **QuestPDF (`2026.9.2`)** — Geração e exportação de documentos clínicos, relatórios e prontuários em PDF.
* **Resend (`0.33.0`)** — Envio de e-mails transacionais.
* **Supabase Storage** — Armazenamento em nuvem de arquivos e mídias (fotos de perfil, documentos) em bucket autenticado via `ServiceRoleKey`.
* **JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer` `10.0.0`)** — Autenticação e autorização com isolamento por `ProfissionalId`.
* **Swagger / OpenAPI (`Swashbuckle.AspNetCore` `11.0.1`)** — Documentação interativa dos endpoints da API.

---

## 🔐 Variáveis de Ambiente (Produção — Render)

Configure as chaves abaixo no painel **Environment** do serviço `psicogestao-api` no Render:

```env
# Banco de Dados (Supabase PostgreSQL)
ConnectionStrings__DefaultConnection=

# Inteligência Artificial (Transcrição / Prontuário)
Gemini__ApiKey=

# Google Calendar / Meet (OAuth 2.0)
GoogleCalendar__ClientId=
GoogleCalendar__ClientSecret=
GoogleCalendar__RedirectUri=

# E-mails Transacionais
RESEND_API_KEY=

# Armazenamento de Arquivos (Supabase Storage)
Supabase__Url=
Supabase__Bucket=
Supabase__ServiceRoleKey=
```

---

## 📂 Estrutura de Pastas (`psicogestao-web`)

```text
src/app/
├── core/
│   ├── guards/          # Proteção de rotas (auth-guard)
│   ├── interceptors/    # Envio automático do token JWT
│   └── services/        # Serviços de API (ex.: AgendaService)
├── features/
│   ├── agenda/          # Calendário mensal, formulário e ações da agenda
│   ├── auth/            # Login e autenticação
│   ├── financeiro/      # Movimentações e receitas
│   ├── pacientes/       # Cadastro, TCLE e exclusão de pacientes
│   ├── planejamento/    # Precificação e planejamento
│   └── prontuario/      # Registros clínicos
└── layout/
    └── shell/           # Menu lateral, tema e cabeçalho do profissional
```

---

## 💻 Como Rodar Localmente

### Frontend (`psicogestao-web`)

```bash
cd psicogestao-web
npm install
ng serve
```

Acesse `http://localhost:4200/` — a aplicação recarrega automaticamente ao salvar alterações.

### Build de Produção

```bash
npm run build
```

Os arquivos compilados serão gerados no diretório `dist/`.

### Testes Unitários

Execução com [Vitest](https://vitest.dev/): 

```bash
ng test
```

---

## 📚 Recursos Adicionais

* [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli)