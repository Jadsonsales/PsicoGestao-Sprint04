# PsicoGestão API — Sistema de Gestão Clínica para Psicólogos

API RESTful desenvolvida em **ASP.NET Core (.NET 9)** para apoio à gestão clínica, prontuário eletrônico, agendamento e controle financeiro de consultórios de psicologia, em conformidade com as diretrizes do Conselho Federal de Psicologia (CFP) e LGPD.

> **Status do Projeto:** Em desenvolvimento (Sprint 04 — Implantação e Documentação de Sistemas).

## 🛠 Tecnologias Utilizadas
- **Linguagem / Framework:** C# / ASP.NET Core Web API
- **ORM:** Entity Framework Core
- **Banco de Dados:** SQLite (Desenvolvimento/Homologação) / Relacional em Nuvem (Produção)
- **Documentação Interativa:** Swagger / OpenAPI
- **Versionamento:** Git & GitHub

## 📁 Estrutura do Repositório
```text
PsicoGestao-Sprint04/
├── PsicoGestao.Api/       # Código-fonte da Web API ASP.NET
│   ├── Controllers/       # Endpoints REST da aplicação
│   ├── Data/              # DbContext e configurações de banco de dados
│   ├── Models/            # Entidades de domínio e regras de negócio
│   └── Program.cs         # Configuração de serviços, middleware e pipeline
├── .gitignore             # Arquivos ignorados pelo Git (.NET / SQLite)
└── README.md              # Documentação técnica e funcional