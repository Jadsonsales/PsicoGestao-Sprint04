# PsicoGestão API — Sistema de Gestão Clínica para Psicólogos

- **URL de Produção (Swagger Online):** `https://psicogestao-api.onrender.com/swagger/index.html`
- **Repositório GitHub:** `https://github.com/Jadsonsales/PsicoGestao-Sprint04`

## 1. Descrição do Projeto
A **PsicoGestão API** é um serviço back-end RESTful desenvolvido em **ASP.NET Core (.NET 10)** projetado para apoiar a gestão clínica, prontuário eletrônico, agendamento e controle financeiro de consultórios de psicologia. O sistema permite o gerenciamento completo (CRUD) de profissionais, pacientes, sessões e movimentações financeiras, garantindo a conformidade com as diretrizes éticas do Conselho Federal de Psicologia (CFP) e a Lei Geral de Proteção de Dados (LGPD).

## 2. Tecnologias Utilizadas
- **Linguagem:** C#
- **Framework:** ASP.NET Core Web API (.NET 10)
- **ORM:** Entity Framework Core
- **Banco de Dados:** SQLite (execução local multiplataforma em Windows e macOS) e MySQL via Pomelo (ambiente relacional dedicado)
- **Documentação de API:** Swagger / OpenAPI (Swashbuckle)
- **Infraestrutura e Deploy:** Docker + Render Cloud
- **Versionamento:** Git & GitHub

## 3. Instruções de Execução
Para rodar o projeto localmente (Windows ou macOS), siga os passos abaixo:

1. **Clone o repositório utilizando o comando:**
   ```bash
   git clone https://github.com/Jadsonsales/PsicoGestao-Sprint04
   ```

2. **Navegue até a pasta do projeto da API:**
   ```bash
   cd PsicoGestao-Sprint04/PsicoGestao.Api
   ```

3. **Restaure as dependências do projeto:**
   ```bash
   dotnet restore
   ```

4. **Inicie a aplicação com o comando:**
   ```bash
   dotnet run
   ```
   *(Nota: Por padrão, a API utiliza o banco portátil **SQLite** `psico_clinica.db` e cria automaticamente as tabelas e os dados iniciais de CID-10 e modelos de documentos na inicialização. Caso deseje utilizar **MySQL**, basta ajustar a Connection String no arquivo `appsettings.json`.)*

5. **Acesse a interface do Swagger para testar a API no navegador:**
   `http://localhost:5117/swagger`

## 4. Endpoints da API
Abaixo estão os principais endpoints disponíveis no sistema, organizados por módulo:

### Profissionais (`/api/Profissionais`)
- `GET /api/Profissionais`: Lista todos os profissionais cadastrados e seus planejamentos financeiros.
- `GET /api/Profissionais/{id}`: Busca um profissional específico por ID.
- `POST /api/Profissionais`: Cadastra um novo profissional.
- `PUT /api/Profissionais/{id}/planejamento-financeiro`: Salva metas financeiras e calcula o valor sugerido por sessão.

### Pacientes (`/api/Pacientes`)
- `GET /api/Pacientes?profissionalId={id}`: Lista pacientes (com filtro opcional por profissional).
- `GET /api/Pacientes/{id}`: Retorna dados cadastrais do paciente, ficha de anamnese e histórico de sessões.
- `POST /api/Pacientes`: Cadastra um novo paciente e registra a data de aceite do TCLE, se ativo.
- `PUT /api/Pacientes/{id}`: Atualiza os dados cadastrais de um paciente.
- `PUT /api/Pacientes/{id}/anamnese`: Cria ou atualiza a ficha de anamnese do paciente.
- `DELETE /api/Pacientes/{id}`: Remove o cadastro de um paciente.

### Sessões e Documentos (`/api/Sessoes`)
- `GET /api/Sessoes/paciente/{pacienteId}`: Lista o prontuário de sessões de um paciente.
- `GET /api/Sessoes/catalogo-cid`: Retorna o catálogo de diagnósticos CID-10 disponíveis.
- `GET /api/Sessoes/modelos-documentos`: Lista os templates HTML de documentos clínicos (padrão CFP).
- `POST /api/Sessoes`: Registra uma nova sessão (valida o consentimento TCLE em caso de gravação).
- `GET /api/Sessoes/{sessaoId}/gerar-documento/{modeloId}`: Renderiza um documento clínico preenchido com os dados da sessão.

### Agendamentos (`/api/Agendamentos`)
- `GET /api/Agendamentos?profissionalId={id}`: Lista agendamentos exibindo apenas as iniciais do paciente (privacidade LGPD).
- `POST /api/Agendamentos`: Cria um agendamento, gera link de sala online e lança a receita automaticamente.
- `PATCH /api/Agendamentos/{id}/status`: Atualiza o status do atendimento (`AGENDADO`, `REALIZADO`, `CANCELADO`).

### Financeiro (`/api/Financeiro`)
- `GET /api/Financeiro/resumo/{profissionalId}`: Retorna o consolidado de receitas, despesas e saldo líquido.
- `POST /api/Financeiro/movimentacao`: Registra uma nova receita ou despesa manual.
- `PATCH /api/Financeiro/movimentacao/{id}/pagar`: Confirma o pagamento ou recebimento de uma movimentação.
