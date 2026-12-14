import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { AgendaService, AgendamentoItem } from '../../../core/services/agenda';
import { environment } from '../../../../environments/environment';

// Interface resumida para popular o campo <select> de pacientes
interface PacienteOpcao {
  id: number;
  nomeCompleto: string;
  iniciaisAgenda?: string;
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

  // Signals reativos (atualizam a tela automaticamente no modo zoneless)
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

  // Executado automaticamente quando a tela abre
  ngOnInit(): void {
    this.carregarDados();
  }

  // Carrega a lista de agendamentos e a lista de pacientes para o select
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

  // Redireciona o psicólogo para a tela de permissão do Google Calendar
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

  // Calcula a data/hora final somando a duração e envia para o backend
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

  // Cancela a sessão selecionada
  cancelar(id: number): void {
    this.agendaService.cancelarAgendamento(id).subscribe({
      next: () => {
        this.mensagemSucesso.set('Agendamento cancelado com sucesso.');
        this.carregarDados();
      },
      error: () => this.mensagemErro.set('Não foi possível cancelar o agendamento.')
    });
  }
}