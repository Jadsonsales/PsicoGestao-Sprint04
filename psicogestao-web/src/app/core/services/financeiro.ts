import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

// Espelha o objeto Resumo retornado pelo GET /api/Financeiro
export interface ResumoFinanceiro {
  receitasPagas: number;
  receitasPendentes: number;
  despesas: number;
  saldoLiquido: number;
}

// Espelha cada item da lista Movimentacoes retornado pelo GET /api/Financeiro
export interface MovimentacaoItem {
  id: number;
  agendamentoId?: number;
  tipo: string;           // 'RECEITA' ou 'DESPESA'
  categoria: string;      // Ex: 'Sessão Clínica', 'Aluguel', 'Supervisão'
  descricao: string;
  valor: number;
  dataVencimento: string;
  pago: boolean;
}

// Espelha a resposta completa do GET /api/Financeiro
export interface DashboardFinanceiroResponse {
  resumo: ResumoFinanceiro;
  movimentacoes: MovimentacaoItem[];
}

// Espelha o CriarMovimentacaoDto esperado pelo POST /api/Financeiro
export interface CriarMovimentacaoRequest {
  tipo: string;
  categoria: string;
  descricao: string;
  valor: number;
  dataVencimento: string;
  pago: boolean;
}

@Injectable({ providedIn: 'root' })
export class FinanceiroService {
  private http = inject(HttpClient);
  // Rota definida pelo [Route("api/[controller]")] no FinanceiroController.cs
  private readonly apiUrl = `${environment.apiUrl}/Financeiro`;

  // Busca o resumo financeiro (cards) e todas as movimentações do profissional
  listarMovimentacoes() {
    return this.http.get<DashboardFinanceiroResponse>(this.apiUrl);
  }

  // Registra uma nova receita avulsa ou despesa do consultório
  criarMovimentacao(dados: CriarMovimentacaoRequest) {
    return this.http.post<MovimentacaoItem>(this.apiUrl, dados);
  }

  // Dá baixa (marca como pago) em uma receita pendente ou despesa
  marcarComoPago(id: number) {
    return this.http.patch<MovimentacaoItem>(`${this.apiUrl}/${id}/pagar`, {});
  }

  // Exclui definitivamente um lançamento financeiro (pago ou pendente)
  excluirMovimentacao(id: number) {
    return this.http.delete<{ mensagem: string }>(`${this.apiUrl}/${id}`);
  }
}