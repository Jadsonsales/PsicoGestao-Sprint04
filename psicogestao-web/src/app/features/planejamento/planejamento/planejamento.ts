import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/services/auth';
import {
  ProfissionaisService,
  ProfissionalPerfil,
  ResultadoPlanejamentoResponse
} from '../../../core/services/profissionais';

@Component({
  selector: 'app-planejamento',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './planejamento.html',
  styleUrl: './planejamento.scss'
})
export class Planejamento implements OnInit {
  private authService = inject(AuthService);
  private profissionaisService = inject(ProfissionaisService);

  perfil = signal<ProfissionalPerfil | null>(null);
  resultadoCalculo = signal<ResultadoPlanejamentoResponse | null>(null);
  carregando = signal(false);
  salvando = signal(false);
  mensagemErro = signal('');

  metaProLaboreMensal = 5000;
  custoFixoClinicaMensal = 1200;
  percentualReserva13Ferias = 16.67;
  percentualImpostosPj = 6;
  sessoesPrevistasMes = 60;

  private profissionalId: number | null = null;

  ngOnInit(): void {
    this.profissionalId = this.authService.obterProfissionalId();

    if (this.profissionalId) {
      this.carregarDados(this.profissionalId);
    } else {
      this.mensagemErro.set('Não foi possível identificar o profissional logado.');
    }
  }

  carregarDados(id: number): void {
    this.carregando.set(true);

    this.profissionaisService.obterPerfil(id).subscribe({
      next: (dados) => {
        this.perfil.set(dados);

        if (dados.planejamentoFinanceiro) {
          const p = dados.planejamentoFinanceiro;
          this.metaProLaboreMensal = p.metaProLaboreMensal;
          this.custoFixoClinicaMensal = p.custoFixoClinicaMensal;
          this.percentualReserva13Ferias = p.percentualReserva13Ferias;
          this.percentualImpostosPj = p.percentualImpostosPj;
          this.sessoesPrevistasMes = p.sessoesPrevistasMes;
        }

        this.carregando.set(false);
      },
      error: () => {
        this.mensagemErro.set('Erro ao carregar dados do perfil profissional.');
        this.carregando.set(false);
      }
    });
  }

  calcularESalvar(): void {
    if (!this.profissionalId) return;

    this.salvando.set(true);
    this.mensagemErro.set('');

    this.profissionaisService.salvarPlanejamento(this.profissionalId, {
      metaProLaboreMensal: Number(this.metaProLaboreMensal),
      custoFixoClinicaMensal: Number(this.custoFixoClinicaMensal),
      percentualReserva13Ferias: Number(this.percentualReserva13Ferias),
      percentualImpostosPj: Number(this.percentualImpostosPj),
      sessoesPrevistasMes: Number(this.sessoesPrevistasMes)
    }).subscribe({
      next: (res) => {
        this.salvando.set(false);
        this.resultadoCalculo.set(res);
      },
      error: () => {
        this.salvando.set(false);
        this.mensagemErro.set('Erro ao salvar planejamento financeiro.');
      }
    });
  }
}