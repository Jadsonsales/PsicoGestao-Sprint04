// Importa Injectable e inject para injeção de dependência moderna no Angular
import { Injectable, inject } from '@angular/core';
// Importa o HttpClient para realizar chamadas GET, POST e DELETE para a API .NET
import { HttpClient } from '@angular/common/http';
// Importa a URL base da API configurada nos ambientes
import { environment } from '../../../environments/environment';

/**
 * Interface que espelha exatamente a classe PacienteResponseDto do backend .NET.
 */
export interface PacienteResponse {
  id: number;                         // Identificador único do paciente no banco
  nomeCompleto: string;               // Nome completo (visível apenas no cadastro privado do psicólogo)
  iniciaisAgenda: string;             // Iniciais exibidas na agenda pública/Google Calendar (sigilo ético)
  telefone: string;                   // Telefone de contato / WhatsApp
  email: string;                      // E-mail para envio do link do Google Meet
  consentimentoGravacaoAtivo: boolean;// Indica se o TCLE (Termo de Consentimento) foi assinado
  dataAssinaturaTcle?: string;        // Data UTC em que o consentimento foi registrado (opcional)
  ativo: boolean;                     // Indica se o paciente está ativo no consultório
}

/**
 * Interface que espelha o CriarPacienteDto enviado no corpo (Body) do POST /api/Pacientes.
 */
export interface CriarPacienteRequest {
  nomeCompleto: string;
  iniciaisAgenda: string;
  dataNascimento: string;
  telefone?: string;
  email?: string;
  consentimentoGravacaoAtivo: boolean;
}

@Injectable({ providedIn: 'root' })
export class PacientesService {
  private http = inject(HttpClient);
  // Rota definida por [Route("api/[controller]")] no PacientesController.cs
  private readonly apiUrl = `${environment.apiUrl}/Pacientes`;

  /**
   * Lista todos os pacientes ativos vinculados ao profissional logado.
   * Rota: GET /api/Pacientes
   */
  listarPacientes() {
    return this.http.get<PacienteResponse[]>(this.apiUrl);
  }

  /**
   * Cadastra um novo paciente com iniciais para sigilo na agenda e registro de TCLE.
   * Rota: POST /api/Pacientes
   */
  criarPaciente(dados: CriarPacienteRequest) {
    return this.http.post<PacienteResponse>(this.apiUrl, dados);
  }

  /**
   * Exclui definitivamente um paciente e suas dependências vinculadas no backend.
   * Rota: DELETE /api/Pacientes/{id}
   */
  excluirPaciente(id: number) {
    return this.http.delete<{ mensagem: string }>(`${this.apiUrl}/${id}`);
  }
}