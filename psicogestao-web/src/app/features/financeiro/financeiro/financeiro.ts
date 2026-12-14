import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  FinanceiroService,
  MovimentacaoItem,
  ResumoFinanceiro
} from '../../../core/services/financeiro';

@Component({
  selector: 'app-financeiro',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './financeiro.html',
  styleUrl: './financeiro.scss'
})
export class Financeiro implements OnInit {
  private financeiroService = inject(FinanceiroService);

  // Signals reativos para o modo zoneless do Angular v22
  resumo = signal<ResumoFinanceiro>({
    receitasPagas: 0,
    receitasPendentes: 0,
    despesas: 0,
    saldoLiquido: 0
  });
  movimentacoes = signal<MovimentacaoItem[]>([]);
  carregando = signal(false);
  salvando = signal(false);
  mensagemSucesso = signal('');
  mensagemErro = signal('');

  // Campos vinculados ao formulário de novo lançamento
  tipo = 'DESPESA';
  categoria = '';
  descricao = '';
  valor: number | null = null;
  dataVencimento = '';
  pago = true;

  ngOnInit(): void {
    this.carregarDados();
  }

  // Busca o resumo e a tabela de lançamentos na API .NET
  carregarDados(): void {
    this.carregando.set(true);

    this.financeiroService.listarMovimentacoes().subscribe({
      next: (dados) => {
        this.resumo.set(dados.resumo);
        this.movimentacoes.set(dados.movimentacoes);
        this.carregando.set(false);
      },
      error: () => {
        this.mensagemErro.set('Não foi possível carregar os dados financeiros.');
        this.carregando.set(false);
      }
    });
  }

  // Envia um novo lançamento manual (despesa ou receita extra)
  registrarMovimentacao(): void {
    if (!this.categoria || !this.descricao || !this.valor || !this.dataVencimento) {
      this.mensagemErro.set('Preencha todos os campos obrigatórios do lançamento.');
      return;
    }

    this.salvando.set(true);
    this.mensagemErro.set('');
    this.mensagemSucesso.set('');

    this.financeiroService.criarMovimentacao({
      tipo: this.tipo,
      categoria: this.categoria,
      descricao: this.descricao,
      valor: Number(this.valor),
      dataVencimento: `${this.dataVencimento}T00:00:00`,
      pago: this.pago
    }).subscribe({
      next: () => {
        this.salvando.set(false);
        this.mensagemSucesso.set('Lançamento registrado com sucesso!');
        // Limpa os campos após salvar
        this.categoria = '';
        this.descricao = '';
        this.valor = null;
        this.carregarDados();
      },
      error: () => {
        this.salvando.set(false);
        this.mensagemErro.set('Erro ao salvar lançamento financeiro.');
      }
    });
  }

  // Dá baixa (marca como pago) em uma cobrança gerada pela agenda ou lançamento pendente
  darBaixa(id: number): void {
    this.financeiroService.marcarComoPago(id).subscribe({
      next: () => {
        this.mensagemSucesso.set('Pagamento confirmado com sucesso!');
        this.carregarDados();
      },
      error: () => this.mensagemErro.set('Não foi possível confirmar o pagamento.')
    });
  }
}