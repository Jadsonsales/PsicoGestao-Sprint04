import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  FinanceiroService,
  MovimentacaoItem,
  ResumoFinanceiro,
  CriarMovimentacaoRequest,
} from '../../../core/services/financeiro';

@Component({
  selector: 'app-financeiro',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './financeiro.html',
  styleUrl: './financeiro.scss',
})
export class Financeiro implements OnInit {
  private financeiroService = inject(FinanceiroService);

  carregando = signal(false);
  salvando = signal(false);
  mensagemSucesso = signal('');
  mensagemErro = signal('');

  movimentacoes = signal<MovimentacaoItem[]>([]);
  resumo = signal<ResumoFinanceiro>({
    receitasPagas: 0,
    receitasPendentes: 0,
    despesas: 0,
    saldoLiquido: 0,
  });

  // Campos do formulário de novo lançamento
  tipo: 'DESPESA' | 'RECEITA' = 'DESPESA';
  categoria = '';
  descricao = '';
  valor: number | null = null;
  dataVencimento = new Date().toISOString().split('T')[0];
  pago = true;

  ngOnInit(): void {
    this.carregarDados();
  }

  carregarDados(): void {
    this.carregando.set(true);
    this.financeiroService.listarMovimentacoes().subscribe({
      next: (res) => {
        this.resumo.set(res.resumo);
        this.movimentacoes.set(res.movimentacoes);
        this.carregando.set(false);
      },
      error: () => {
        this.mensagemErro.set('Não foi possível carregar as movimentações financeiras.');
        this.carregando.set(false);
      },
    });
  }

  registrarMovimentacao(): void {
    if (!this.valor || this.valor <= 0) return;

    this.salvando.set(true);
    this.mensagemErro.set('');
    this.mensagemSucesso.set('');

    const payload: CriarMovimentacaoRequest = {
      tipo: this.tipo,
      categoria: this.categoria.trim(),
      descricao: this.descricao.trim(),
      valor: this.valor,
      dataVencimento: this.dataVencimento,
      pago: this.pago,
    };

    this.financeiroService.criarMovimentacao(payload).subscribe({
      next: () => {
        this.mensagemSucesso.set('Lançamento registrado com sucesso!');
        this.categoria = '';
        this.descricao = '';
        this.valor = null;
        this.salvando.set(false);
        this.carregarDados();
      },
      error: (err) => {
        this.mensagemErro.set(err?.error?.mensagem || 'Erro ao registrar lançamento.');
        this.salvando.set(false);
      },
    });
  }

  darBaixa(id: number): void {
    this.financeiroService.marcarComoPago(id).subscribe({
      next: () => {
        this.mensagemSucesso.set('Pagamento confirmado!');
        this.carregarDados();
      },
      error: () => {
        this.mensagemErro.set('Não foi possível dar baixa neste lançamento.');
      },
    });
  }

  excluirMovimentacao(m: MovimentacaoItem): void {
    const confirmado = confirm(
      `Deseja realmente excluir o lançamento "${m.descricao}"? Esta ação não poderá ser desfeita.`
    );
    if (!confirmado) return;

    this.mensagemErro.set('');
    this.mensagemSucesso.set('');

    this.financeiroService.excluirMovimentacao(m.id).subscribe({
      next: () => {
        this.mensagemSucesso.set('Lançamento excluído com sucesso!');
        this.carregarDados();
      },
      error: (err) => {
        this.mensagemErro.set(err?.error?.mensagem || 'Não foi possível excluir este lançamento.');
      },
    });
  }

  // Abre a janela de impressão/PDF limpa configurada via @media print no CSS
  exportarExtratoPdf(): void {
    window.print();
  }
}