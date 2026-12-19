import { Component, OnInit, OnDestroy, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PacientesService, PacienteResponse } from '../../core/services/pacientes';
import {
  ClinicoService,
  SessaoClinica,
  AnamneseClinica,
  AnexoPdf
} from '../../core/services/clinico';

/**
 * Componente responsável pela gestão do Prontuário Clínico:
 * - Seleção do paciente e verificação de consentimento ético (TCLE)
 * - Gravação e transcrição de áudio via IA (com descarte automático da mídia)
 * - Registro, edição, exclusão e exportação em PDF de evoluções clínicas
 * - Preenchimento e atualização da Ficha de Anamnese
 * - Upload, listagem, visualização e exclusão de Documentos PDF (Supabase Storage privado)
 */
@Component({
  selector: 'app-prontuario',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './prontuario.html',
  styleUrl: './prontuario.scss'
})
export class Prontuario implements OnInit, OnDestroy {
  private pacientesService = inject(PacientesService);
  private clinicoService = inject(ClinicoService);

  // Estado reativo do paciente selecionado e controle de abas
  pacientes = signal<PacienteResponse[]>([]);
  pacienteSelecionadoId = signal<number | null>(null);
  abaAtiva = signal<'sessoes' | 'anamnese' | 'documentos'>('sessoes');

  // Retorna os dados completos do paciente atualmente selecionado
  pacienteAtual = computed(() =>
    this.pacientes().find(p => p.id === this.pacienteSelecionadoId()) ?? null
  );

  // Estado da lista de sessões e indicadores de carregamento
  sessoes = signal<SessaoClinica[]>([]);
  carregandoSessoes = signal(false);
  processandoAudio = signal(false);
  salvandoSessao = signal(false);

  // Controle de gravação de áudio via microfone do navegador
  gravando = signal(false);
  tempoGravacaoSegundos = signal(0);
  private mediaRecorder: MediaRecorder | null = null;
  private audioChunks: BlobPart[] = [];
  private timerInterval: any = null;

  // Campos do formulário de nova evolução manual
  novaEvolucaoTexto = '';
  novaHipoteseTexto = '';

  // Estado de edição inline de uma sessão existente
  sessaoEmEdicaoId = signal<number | null>(null);
  edicaoResumoTexto = '';
  edicaoHipoteseTexto = '';

  // Estado e formulário da Ficha de Anamnese
  carregandoAnamnese = signal(false);
  salvandoAnamnese = signal(false);
  anamneseForm: AnamneseClinica = {
    pacienteId: 0,
    queixaPrincipal: '',
    historicoClinico: '',
    historicoFamiliar: '',
    expectativasTerapia: '',
    observacoesGerais: ''
  };

  // Estado da aba de Documentos PDF (anexos externos no Supabase Storage)
  anexosPdf = signal<AnexoPdf[]>([]);
  carregandoAnexos = signal(false);
  enviandoPdf = signal(false);

  // Mensagens de feedback visual para o usuário
  mensagemSucesso = signal('');
  mensagemErro = signal('');

  ngOnInit(): void {
    this.carregarPacientes();
  }

  // Garante o encerramento do microfone e do timer caso o usuário saia da tela
  ngOnDestroy(): void {
    this.limparTimerGravacao();
    if (this.mediaRecorder && this.mediaRecorder.state !== 'inactive') {
      this.mediaRecorder.stop();
    }
  }

  // Busca os pacientes cadastrados e seleciona o primeiro automaticamente
  carregarPacientes(): void {
    this.pacientesService.listarPacientes().subscribe({
      next: (lista) => {
        this.pacientes.set(lista);
        if (lista.length > 0 && !this.pacienteSelecionadoId()) {
          this.selecionarPaciente(lista[0].id);
        }
      },
      error: () => this.mensagemErro.set('Erro ao carregar lista de pacientes.')
    });
  }

  // Atualiza o paciente ativo e carrega suas sessões, anamnese e anexos PDF
  selecionarPaciente(id: number): void {
    this.pacienteSelecionadoId.set(Number(id));
    this.sessaoEmEdicaoId.set(null);
    this.limparMensagens();
    this.carregarSessoes();
    this.carregarAnamnese();
    this.carregarAnexosPdf();
  }

  // Lista o histórico de sessões clínicas do paciente selecionado
  carregarSessoes(): void {
    const id = this.pacienteSelecionadoId();
    if (!id) return;

    this.carregandoSessoes.set(true);
    this.clinicoService.listarSessoes(id).subscribe({
      next: (lista) => {
        this.sessoes.set(lista);
        this.carregandoSessoes.set(false);
      },
      error: () => {
        this.mensagemErro.set('Erro ao carregar histórico de sessões.');
        this.carregandoSessoes.set(false);
      }
    });
  }

  // Inicia a captura de áudio pelo microfone após validar o TCLE
  async iniciarGravacao(): Promise<void> {
    const paciente = this.pacienteAtual();
    if (!paciente || !paciente.consentimentoGravacaoAtivo) {
      this.mensagemErro.set('Bloqueio Ético (CFP/LGPD): Paciente sem TCLE ativo para gravação.');
      return;
    }

    this.limparMensagens();

    try {
      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      this.audioChunks = [];
      this.mediaRecorder = new MediaRecorder(stream);

      this.mediaRecorder.ondataavailable = (event) => {
        if (event.data.size > 0) {
          this.audioChunks.push(event.data);
        }
      };

      // Ao finalizar a gravação, encerra a faixa de áudio e envia para transcrição
      this.mediaRecorder.onstop = () => {
        stream.getTracks().forEach(track => track.stop());
        const audioBlob = new Blob(this.audioChunks, { type: 'audio/webm' });
        this.enviarAudioParaTranscricao(audioBlob, `sessao_${paciente.iniciaisAgenda}.webm`);
      };

      this.mediaRecorder.start();
      this.gravando.set(true);
      this.tempoGravacaoSegundos.set(0);

      this.timerInterval = setInterval(() => {
        this.tempoGravacaoSegundos.update(s => s + 1);
      }, 1000);
    } catch {
      this.mensagemErro.set('Não foi possível acessar o microfone. Verifique as permissões do navegador.');
    }
  }

  // Interrompe a gravação em andamento
  pararGravacao(): void {
    if (this.mediaRecorder && this.gravando()) {
      this.mediaRecorder.stop();
      this.gravando.set(false);
      this.limparTimerGravacao();
    }
  }

  // Captura um arquivo de áudio selecionado pelo usuário via input file
  aoSelecionarArquivoAudio(event: Event): void {
    const input = event.target as HTMLInputElement;
    const arquivo = input.files?.[0];
    if (!arquivo) return;

    this.enviarAudioParaTranscricao(arquivo, arquivo.name);
    input.value = '';
  }

  // Envia o áudio para transcrição via IA e abre o resultado para revisão clínica
  private enviarAudioParaTranscricao(blob: Blob, nomeArquivo: string): void {
    const paciente = this.pacienteAtual();
    if (!paciente) return;

    this.processandoAudio.set(true);
    this.limparMensagens();

    this.clinicoService.transcreverAudio(
      paciente.id,
      blob,
      nomeArquivo,
      this.novaHipoteseTexto
    ).subscribe({
      next: (novaSessao) => {
        this.processandoAudio.set(false);
        this.novaHipoteseTexto = '';
        this.mensagemSucesso.set('Áudio transcrito com sucesso e descartado da memória (CFP/LGPD). Revise o texto abaixo se desejar.');
        this.carregarSessoes();
        this.abrirEdicao(novaSessao);
      },
      error: (err) => {
        this.processandoAudio.set(false);
        this.mensagemErro.set(err?.error?.mensagem || 'Falha ao transcrever áudio.');
      }
    });
  }

  // Salva uma nova evolução clínica digitada manualmente
  registrarEvolucaoManual(): void {
    const paciente = this.pacienteAtual();
    if (!paciente || !this.novaEvolucaoTexto.trim()) return;

    this.salvandoSessao.set(true);
    this.limparMensagens();

    this.clinicoService.registrarSessaoManual({
      pacienteId: paciente.id,
      dataSessao: new Date().toISOString(),
      gravacaoAutorizada: false,
      relatorioResumo: this.novaEvolucaoTexto.trim(),
      hipoteseDiagnosticaLivre: this.novaHipoteseTexto.trim() || undefined
    }).subscribe({
      next: () => {
        this.salvandoSessao.set(false);
        this.novaEvolucaoTexto = '';
        this.novaHipoteseTexto = '';
        this.mensagemSucesso.set('Evolução clínica registrada no prontuário.');
        this.carregarSessoes();
      },
      error: (err) => {
        this.salvandoSessao.set(false);
        this.mensagemErro.set(err?.error?.mensagem || 'Erro ao registrar evolução.');
      }
    });
  }

  // Habilita o modo de edição inline para uma sessão específica
  abrirEdicao(sessao: SessaoClinica): void {
    this.sessaoEmEdicaoId.set(sessao.id);
    this.edicaoResumoTexto = sessao.relatorioResumo;
    this.edicaoHipoteseTexto = sessao.hipoteseDiagnosticaLivre || '';
  }

  // Cancela a edição em andamento
  cancelarEdicao(): void {
    this.sessaoEmEdicaoId.set(null);
  }

  // Persiste as alterações editadas na síntese ou hipótese diagnóstica da sessão
  salvarEdicao(sessao: SessaoClinica): void {
    if (!this.edicaoResumoTexto.trim()) return;

    this.salvandoSessao.set(true);
    this.limparMensagens();

    this.clinicoService.atualizarSessao(sessao.id, {
      pacienteId: sessao.pacienteId,
      numeroSessao: sessao.numeroSessao,
      dataSessao: sessao.dataSessao,
      gravacaoAutorizada: sessao.gravacaoAutorizada,
      relatorioResumo: this.edicaoResumoTexto.trim(),
      hipoteseDiagnosticaLivre: this.edicaoHipoteseTexto.trim() || undefined
    }).subscribe({
      next: () => {
        this.salvandoSessao.set(false);
        this.sessaoEmEdicaoId.set(null);
        this.mensagemSucesso.set(`Sessão Nº ${sessao.numeroSessao} atualizada com sucesso.`);
        this.carregarSessoes();
      },
      error: () => {
        this.salvandoSessao.set(false);
        this.mensagemErro.set('Erro ao atualizar o registro da sessão.');
      }
    });
  }

  // Solicita confirmação e exclui o registro da sessão selecionada
  excluirSessao(sessao: SessaoClinica): void {
    const confirmado = confirm(
      `Deseja realmente excluir o registro da Sessão Nº ${sessao.numeroSessao}? Esta ação não poderá ser desfeita.`
    );
    if (!confirmado) return;

    this.limparMensagens();

    this.clinicoService.excluirSessao(sessao.id).subscribe({
      next: () => {
        this.sessoes.update(lista => lista.filter(item => item.id !== sessao.id));
        if (this.sessaoEmEdicaoId() === sessao.id) {
          this.cancelarEdicao();
        }
        this.mensagemSucesso.set(`Sessão Nº ${sessao.numeroSessao} excluída com sucesso.`);
      },
      error: (err) => {
        this.mensagemErro.set(err?.error?.mensagem || 'Não foi possível excluir a sessão.');
      }
    });
  }

  // Faz o download do documento PDF da sessão gerado pelo backend
  exportarPdf(sessao: SessaoClinica): void {
    const iniciais = this.pacienteAtual()?.iniciaisAgenda || 'Paciente';
    this.clinicoService.baixarPdfSessao(sessao.id).subscribe({
      next: (blob) => {
        const url = window.URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = `Prontuario_${iniciais}_Sessao_${String(sessao.numeroSessao).padStart(2, '0')}.pdf`;
        link.click();
        window.URL.revokeObjectURL(url);
      },
      error: () => this.mensagemErro.set('Erro ao gerar o arquivo PDF da sessão.')
    });
  }

  // Carrega apenas a data da última atualização e mantém o formulário em branco
  carregarAnamnese(): void {
    const id = this.pacienteSelecionadoId();
    if (!id) return;

    this.carregandoAnamnese.set(true);
    this.clinicoService.obterAnamnese(id).subscribe({
      next: (dados) => {
        this.anamneseForm = {
          pacienteId: id,
          queixaPrincipal: '',
          historicoClinico: '',
          historicoFamiliar: '',
          expectativasTerapia: '',
          observacoesGerais: '',
          atualizadoEm: dados?.atualizadoEm
        };
        this.carregandoAnamnese.set(false);
      },
      error: () => {
        this.carregandoAnamnese.set(false);
      }
    });
  }

  // Salva ou atualiza a Ficha de Anamnese do paciente e limpa os campos após salvar
  salvarAnamnese(): void {
    const id = this.pacienteSelecionadoId();
    if (!id || !this.anamneseForm.queixaPrincipal.trim()) return;

    this.salvandoAnamnese.set(true);
    this.limparMensagens();

    this.anamneseForm.pacienteId = id;
    this.clinicoService.salvarAnamnese(id, this.anamneseForm).subscribe({
      next: (salva) => {
        this.salvandoAnamnese.set(false);
        this.anamneseForm = {
          pacienteId: id,
          queixaPrincipal: '',
          historicoClinico: '',
          historicoFamiliar: '',
          expectativasTerapia: '',
          observacoesGerais: '',
          atualizadoEm: salva.atualizadoEm
        };
        this.mensagemSucesso.set('Ficha de Anamnese salva com sucesso.');
      },
      error: () => {
        this.salvandoAnamnese.set(false);
        this.mensagemErro.set('Erro ao salvar a Anamnese.');
      }
    });
  }

  // Lista os PDFs enviados manualmente para o paciente
  carregarAnexosPdf(): void {
    const id = this.pacienteSelecionadoId();
    if (!id) return;

    this.carregandoAnexos.set(true);
    this.clinicoService.listarAnexosPdf(id).subscribe({
      next: (lista) => {
        this.anexosPdf.set(lista);
        this.carregandoAnexos.set(false);
      },
      error: () => {
        this.carregandoAnexos.set(false);
      }
    });
  }

  // Envia um arquivo PDF selecionado para o Supabase Storage privado
  aoSelecionarArquivoPdf(event: Event): void {
    const input = event.target as HTMLInputElement;
    const arquivo = input.files?.[0];
    const id = this.pacienteSelecionadoId();
    if (!arquivo || !id) return;

    if (arquivo.type !== 'application/pdf' && !arquivo.name.toLowerCase().endsWith('.pdf')) {
      this.mensagemErro.set('Apenas arquivos PDF são permitidos.');
      input.value = '';
      return;
    }

    this.enviandoPdf.set(true);
    this.limparMensagens();

    this.clinicoService.uploadPdfAnexo(id, arquivo).subscribe({
      next: () => {
        this.enviandoPdf.set(false);
        this.mensagemSucesso.set('PDF enviado com sucesso para o armazenamento seguro!');
        this.carregarAnexosPdf();
        input.value = '';
      },
      error: (err) => {
        this.enviandoPdf.set(false);
        this.mensagemErro.set(err?.error?.mensagem || 'Erro ao enviar o arquivo PDF.');
        input.value = '';
      }
    });
  }

  // Solicita link assinado (5 min) e abre o PDF em nova aba
  abrirAnexoPdf(anexo: AnexoPdf): void {
    const id = this.pacienteSelecionadoId();
    if (!id) return;

    this.limparMensagens();
    this.clinicoService.obterUrlAnexo(id, anexo.caminho).subscribe({
      next: (res) => {
        window.open(res.url, '_blank', 'noopener,noreferrer');
      },
      error: () => {
        this.mensagemErro.set('Não foi possível gerar o link seguro para visualizar o PDF.');
      }
    });
  }

  // Solicita confirmação e exclui um PDF anexo do paciente
  excluirAnexoPdf(anexo: AnexoPdf): void {
    const id = this.pacienteSelecionadoId();
    if (!id) return;

    const confirmado = confirm(
      `Deseja realmente excluir o documento "${anexo.nome}"? Esta ação não poderá ser desfeita.`
    );
    if (!confirmado) return;

    this.limparMensagens();

    this.clinicoService.excluirAnexoPdf(id, anexo.caminho).subscribe({
      next: () => {
        this.anexosPdf.update(lista => lista.filter(item => item.caminho !== anexo.caminho));
        this.mensagemSucesso.set('Documento PDF excluído com sucesso.');
      },
      error: (err) => {
        this.mensagemErro.set(err?.error?.mensagem || 'Não foi possível excluir o arquivo PDF.');
      }
    });
  }

  // Formata os segundos de gravação no padrão MM:SS
  formatarTempo(segundos: number): string {
    const min = Math.floor(segundos / 60);
    const seg = segundos % 60;
    return `${String(min).padStart(2, '0')}:${String(seg).padStart(2, '0')}`;
  }

  // Encerra o contador de tempo da gravação
  private limparTimerGravacao(): void {
    if (this.timerInterval) {
      clearInterval(this.timerInterval);
      this.timerInterval = null;
    }
  }

  // Limpa os alertas de sucesso e erro da tela
  private limparMensagens(): void {
    this.mensagemSucesso.set('');
    this.mensagemErro.set('');
  }
}