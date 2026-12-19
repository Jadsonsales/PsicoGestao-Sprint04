import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { AgendaService, AgendamentoItem } from '../../../core/services/agenda';
import { environment } from '../../../../environments/environment';

interface PacienteOpcao {
  id: number;
  nomeCompleto: string;
  iniciaisAgenda?: string;
}

interface DiaCalendario {
  data: Date;
  chave: string; // YYYY-MM-DD
  numero: number;
  noMesAtual: boolean;
  ehHoje: boolean;
  temOnline: boolean;
  temPresencial: boolean;
  total: number;
}

@Component({
  selector: 'app-agenda',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './agenda.html',
  styleUrl: './agenda.scss'
})
export class Agenda implements OnInit {
  private agendaService = inject(AgendaService);
  private http = inject(HttpClient);

  // Signals reativos
  agendamentos = signal<AgendamentoItem[]>([]);
  pacientes = signal<PacienteOpcao[]>([]);
  carregando = signal(false);
  salvando = signal(false);
  mensagemSucesso = signal('');
  mensagemErro = signal('');

  // Campos vinculados ao formulário HTML
  pacienteId: number | null = null;
  dataInicio = '';
  duracaoMinutos = 50;
  modalidade = 'ONLINE';
  valorSessao = 150;

  // Estado do Calendário
  readonly diasSemana = ['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb'];
  mesAtual = signal(new Date(new Date().getFullYear(), new Date().getMonth(), 1));
  diaSelecionado = signal<string | null>(null); // formato YYYY-MM-DD

  private formatarChaveData(data: Date | string): string {
    const d = typeof data === 'string' ? new Date(data) : data;
    const pad = (n: number) => n.toString().padStart(2, '0');
    return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
  }

  // Título do mês (ex.: "Dezembro 2026")
  tituloMes = computed(() => {
    const m = this.mesAtual();
    const texto = m.toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' });
    return texto.charAt(0).toUpperCase() + texto.slice(1);
  });

  // Grade completa do mês (42 células = 6 semanas)
  diasDoCalendario = computed<DiaCalendario[]>(() => {
    const ref = this.mesAtual();
    const ano = ref.getFullYear();
    const mes = ref.getMonth();
    const hojeChave = this.formatarChaveData(new Date());

    // Mapa rápido de agendamentos por dia (YYYY-MM-DD)
    const mapa = new Map<string, { online: boolean; presencial: boolean; total: number }>();
    for (const ag of this.agendamentos()) {
      const chave = this.formatarChaveData(ag.dataInicio);
      const atual = mapa.get(chave) ?? { online: false, presencial: false, total: 0 };
      if (ag.modalidade === 'ONLINE') atual.online = true;
      else atual.presencial = true;
      atual.total++;
      mapa.set(chave, atual);
    }

    const primeiroDiaSemana = new Date(ano, mes, 1).getDay();
    const inicioGrade = new Date(ano, mes, 1 - primeiroDiaSemana);

    const dias: DiaCalendario[] = [];
    for (let i = 0; i < 42; i++) {
      const data = new Date(inicioGrade.getFullYear(), inicioGrade.getMonth(), inicioGrade.getDate() + i);
      const chave = this.formatarChaveData(data);
      const info = mapa.get(chave);

      dias.push({
        data,
        chave,
        numero: data.getDate(),
        noMesAtual: data.getMonth() === mes,
        ehHoje: chave === hojeChave,
        temOnline: info?.online ?? false,
        temPresencial: info?.presencial ?? false,
        total: info?.total ?? 0
      });
    }

    return dias;
  });

  // Lista filtrada pelo dia clicado (ou todos se nenhum dia estiver selecionado)
  agendamentosFiltrados = computed(() => {
    const filtro = this.diaSelecionado();
    if (!filtro) return this.agendamentos();
    return this.agendamentos().filter(ag => this.formatarChaveData(ag.dataInicio) === filtro);
  });

  tituloDiaSelecionado = computed(() => {
    const filtro = this.diaSelecionado();
    if (!filtro) return '';
    const [ano, mes, dia] = filtro.split('-').map(Number);
    return new Date(ano, mes - 1, dia).toLocaleDateString('pt-BR');
  });

  ngOnInit(): void {
    this.carregarDados();
  }

  mudarMes(delta: number): void {
    const m = this.mesAtual();
    this.mesAtual.set(new Date(m.getFullYear(), m.getMonth() + delta, 1));
  }

  irParaHoje(): void {
    const hoje = new Date();
    this.mesAtual.set(new Date(hoje.getFullYear(), hoje.getMonth(), 1));
    this.diaSelecionado.set(this.formatarChaveData(hoje));
  }

  selecionarDia(dia: DiaCalendario): void {
    if (!dia.noMesAtual) {
      this.mesAtual.set(new Date(dia.data.getFullYear(), dia.data.getMonth(), 1));
    }

    if (this.diaSelecionado() === dia.chave) {
      this.diaSelecionado.set(null);
    } else {
      this.diaSelecionado.set(dia.chave);
    }
  }

  limparFiltroDia(): void {
    this.diaSelecionado.set(null);
  }

  carregarDados(): void {
    this.carregando.set(true);

    this.agendaService.listarAgenda().subscribe({
      next: (lista) => {
        this.agendamentos.set(lista);
        this.carregando.set(false);
      },
      error: () => {
        this.mensagemErro.set('Não foi possível carregar os agendamentos.');
        this.carregando.set(false);
      }
    });

    this.http.get<PacienteOpcao[]>(`${environment.apiUrl}/Pacientes`).subscribe({
      next: (lista) => this.pacientes.set(lista),
      error: () => console.warn('Erro ao carregar lista de pacientes.')
    });
  }

  conectarGoogleCalendar(): void {
    this.agendaService.obterUrlConexaoGoogle().subscribe({
      next: (res) => {
        if (res?.urlAutorizacao) {
          window.open(res.urlAutorizacao, '_blank');
        }
      },
      error: () => {
        this.mensagemErro.set('Erro ao obter link de autorização do Google Calendar.');
      }
    });
  }

  salvarAgendamento(): void {
    if (!this.pacienteId || !this.dataInicio) {
      this.mensagemErro.set('Selecione o paciente e o horário de início da sessão.');
      return;
    }

    this.salvando.set(true);
    this.mensagemErro.set('');
    this.mensagemSucesso.set('');

    const inicio = new Date(this.dataInicio);
    const fim = new Date(inicio.getTime() + Number(this.duracaoMinutos) * 60000);

    const formatarIsoLocal = (data: Date) => {
      const pad = (n: number) => n.toString().padStart(2, '0');
      return `${data.getFullYear()}-${pad(data.getMonth() + 1)}-${pad(data.getDate())}T${pad(data.getHours())}:${pad(data.getMinutes())}:00`;
    };

    this.agendaService.criarAgendamento({
      pacienteId: Number(this.pacienteId),
      dataInicio: formatarIsoLocal(inicio),
      dataFim: formatarIsoLocal(fim),
      modalidade: this.modalidade,
      valorSessao: Number(this.valorSessao)
    }).subscribe({
      next: () => {
        this.salvando.set(false);
        this.mensagemSucesso.set('Sessão agendada com sucesso! (Receita lançada no Financeiro)');
        this.carregarDados();
      },
      error: (err) => {
        this.salvando.set(false);
        this.mensagemErro.set(err?.error?.mensagem || 'Erro ao agendar sessão.');
      }
    });
  }

  cancelar(id: number): void {
    this.agendaService.cancelarAgendamento(id).subscribe({
      next: () => {
        this.mensagemSucesso.set('Agendamento cancelado com sucesso.');
        this.carregarDados();
      },
      error: () => this.mensagemErro.set('Não foi possível cancelar o agendamento.')
    });
  }

  excluir(id: number): void {
    const confirmou = window.confirm('Deseja excluir este agendamento definitivamente? Essa ação não pode ser desfeita.');
    if (!confirmou) return;

    this.agendaService.excluirAgendamento(id).subscribe({
      next: () => {
        this.mensagemSucesso.set('Agendamento excluído definitivamente.');
        this.carregarDados();
      },
      error: () => this.mensagemErro.set('Não foi possível excluir o agendamento.')
    });
  }
}