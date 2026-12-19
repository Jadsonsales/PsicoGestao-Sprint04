import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PacientesService, PacienteResponse } from '../../../core/services/pacientes';

@Component({
  selector: 'app-pacientes',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './pacientes.html',
  styleUrl: './pacientes.scss'
})
export class Pacientes implements OnInit {
  private pacientesService = inject(PacientesService);

  // Signals reativos para controle de estado no modo zoneless
  pacientes = signal<PacienteResponse[]>([]);
  carregando = signal(false);
  salvando = signal(false);
  mensagemSucesso = signal('');
  mensagemErro = signal('');

  // Campos vinculados ao formulário de cadastro
  nomeCompleto = '';
  iniciaisAgenda = '';
  dataNascimento = '';
  telefone = '';
  email = '';
  consentimentoGravacaoAtivo = false;

  ngOnInit(): void {
    this.carregarPacientes();
  }

  // Busca a lista de pacientes ativos na API .NET
  carregarPacientes(): void {
    this.carregando.set(true);

    this.pacientesService.listarPacientes().subscribe({
      next: (lista) => {
        this.pacientes.set(lista);
        this.carregando.set(false);
      },
      error: () => {
        this.mensagemErro.set('Não foi possível carregar a lista de pacientes.');
        this.carregando.set(false);
      }
    });
  }

  /**
   * Sugere automaticamente as iniciais conforme o psicólogo digita o nome completo
   * (Ex: "João Silva" -> "J. S."), garantindo agilidade e sigilo ético na agenda.
   */
  gerarIniciaisAutomaticamente(): void {
    const partes = this.nomeCompleto
      .trim()
      .split(/\s+/)
      .filter(p => p.length > 0 && !['da', 'de', 'do', 'das', 'dos', 'e'].includes(p.toLowerCase()));

    this.iniciaisAgenda = partes
      .map(p => `${p[0].toUpperCase()}.`)
      .join(' ');
  }

  // Envia os dados do novo paciente para o backend
  salvarPaciente(): void {
    if (!this.nomeCompleto || !this.iniciaisAgenda || !this.dataNascimento) {
      this.mensagemErro.set('Preencha o nome completo, as iniciais para agenda e a data de nascimento.');
      return;
    }

    this.salvando.set(true);
    this.mensagemErro.set('');
    this.mensagemSucesso.set('');

    this.pacientesService.criarPaciente({
      nomeCompleto: this.nomeCompleto.trim(),
      iniciaisAgenda: this.iniciaisAgenda.trim().toUpperCase(),
      dataNascimento: `${this.dataNascimento}T00:00:00`,
      telefone: this.telefone.trim(),
      email: this.email.trim(),
      consentimentoGravacaoAtivo: this.consentimentoGravacaoAtivo
    }).subscribe({
      next: () => {
        this.salvando.set(false);
        this.mensagemSucesso.set('Paciente cadastrado com sucesso!');
        // Limpa o formulário após salvar
        this.nomeCompleto = '';
        this.iniciaisAgenda = '';
        this.dataNascimento = '';
        this.telefone = '';
        this.email = '';
        this.consentimentoGravacaoAtivo = false;
        this.carregarPacientes();
      },
      error: () => {
        this.salvando.set(false);
        this.mensagemErro.set('Erro ao cadastrar paciente. Verifique os campos informados.');
      }
    });
  }

  // Exclui definitivamente o paciente da base (e suas dependências no backend)
  excluir(id: number, nome: string): void {
    const confirmou = window.confirm(
      `Deseja excluir o paciente "${nome}" da base definitivamente?\nIsso também removerá os agendamentos e lançamentos vinculados.`
    );
    if (!confirmou) return;

    this.mensagemErro.set('');
    this.mensagemSucesso.set('');

    this.pacientesService.excluirPaciente(id).subscribe({
      next: () => {
        this.mensagemSucesso.set('Paciente excluído da base com sucesso.');
        this.carregarPacientes();
      },
      error: (err) => {
        this.mensagemErro.set(err?.error?.mensagem || 'Não foi possível excluir o paciente.');
      }
    });
  }
}