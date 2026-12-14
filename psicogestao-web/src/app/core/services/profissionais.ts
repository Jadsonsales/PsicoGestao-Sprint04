import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

export interface FinanceiroPlanejamento {
  id?: number;
  profissionalId?: number;
  metaProLaboreMensal: number;
  custoFixoClinicaMensal: number;
  percentualReserva13Ferias: number;
  percentualImpostosPj: number;
  sessoesPrevistasMes: number;
  atualizadoEm?: string;
}

export interface ProfissionalPerfil {
  id: number;
  nomeCompleto: string;
  crp: string;
  email: string;
  planejamentoFinanceiro?: FinanceiroPlanejamento;
}

export interface ResultadoPlanejamentoResponse {
  mensagem: string;
  faturamentoBrutoNecessario: number;
  valorSugeridoPorSessao: number;
}

@Injectable({ providedIn: 'root' })
export class ProfissionaisService {
  private http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/Profissionais`;

  obterPerfil(id: number) {
    return this.http.get<ProfissionalPerfil>(`${this.apiUrl}/${id}`);
  }

  salvarPlanejamento(id: number, planejamento: FinanceiroPlanejamento) {
    return this.http.put<ResultadoPlanejamentoResponse>(
      `${this.apiUrl}/${id}/planejamento-financeiro`,
      planejamento
    );
  }
}