import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

// Interface que espelha exatamente o retorno do GET /api/Agendamentos
export interface AgendamentoItem {
  id: number;
  pacienteId: number;
  iniciaisPaciente: string; // Exibido na agenda para manter o sigilo ético
  dataInicio: string;
  dataFim: string;
  modalidade: string;       // 'ONLINE' ou 'PRESENCIAL'
  status: string;           // 'AGENDADO', 'REALIZADO', etc.
  valorSessao: number;
  googleEventId?: string;
  googleMeetLink?: string;
  sincronizadoGoogle: boolean;
}

// Interface que espelha o CriarAgendamentoDto do backend .NET
export interface CriarAgendamentoRequest {
  pacienteId: number;
  dataInicio: string;
  dataFim: string;
  modalidade: string;
  valorSessao: number;
}

@Injectable({ providedIn: 'root' })
export class AgendaService {
  private http = inject(HttpClient);
  // Rota exata definida pelo [Route("api/[controller]")] no AgendamentosController
  private readonly apiUrl = `${environment.apiUrl}/Agendamentos`;

  // Busca todos os agendamentos ativos do profissional logado
  listarAgenda() {
    return this.http.get<AgendamentoItem[]>(this.apiUrl);
  }

  // Cria um novo agendamento (e sincroniza com Google Calendar/Meet no backend)
  criarAgendamento(dados: CriarAgendamentoRequest) {
    return this.http.post(this.apiUrl, dados);
  }

  // Solicita a URL de autorização OAuth2 do Google Calendar
  obterUrlConexaoGoogle() {
    return this.http.get<{ urlAutorizacao: string }>(`${this.apiUrl}/google-auth-url`);
  }

  // Cancela localmente e remove o evento do Google Calendar
  cancelarAgendamento(id: number) {
    return this.http.delete(`${this.apiUrl}/${id}`);
  }

  // Exclui definitivamente o agendamento e suas movimentações financeiras vinculadas
  excluirAgendamento(id: number) {
    return this.http.delete<{ mensagem: string }>(`${this.apiUrl}/${id}/excluir`);
  }
}