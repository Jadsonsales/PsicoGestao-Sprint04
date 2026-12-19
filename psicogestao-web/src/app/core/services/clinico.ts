import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

/**
 * Representa os dados retornados de uma sessão clínica registrada no prontuário.
 */
export interface SessaoClinica {
  id: number;
  pacienteId: number;
  numeroSessao: number;
  dataSessao: string;
  gravacaoAutorizada: boolean;
  audioDescartado: boolean;
  transcricaoBruta?: string;
  relatorioResumo: string;
  hipoteseDiagnosticaLivre?: string;
}

/**
 * Payload utilizado para registrar uma nova evolução manual ou atualizar uma sessão existente.
 */
export interface CriarOuEditarSessaoRequest {
  pacienteId: number;
  numeroSessao?: number;
  dataSessao: string;
  gravacaoAutorizada: boolean;
  transcricaoBruta?: string;
  relatorioResumo: string;
  hipoteseDiagnosticaLivre?: string;
}

/**
 * Estrutura dos dados clínicos da Ficha de Anamnese do paciente.
 */
export interface AnamneseClinica {
  id?: number;
  pacienteId: number;
  queixaPrincipal: string;
  historicoClinico?: string;
  historicoFamiliar?: string;
  expectativasTerapia?: string;
  observacoesGerais?: string;
  atualizadoEm?: string;
}

/**
 * Representa um documento PDF enviado manualmente para o Supabase Storage privado.
 */
export interface AnexoPdf {
  nome: string;
  caminho: string;
  criadoEm?: string | null;
}

/**
 * Serviço responsável pela comunicação com os endpoints clínicos da API (Sessões, Anamnese e PDFs).
 */
@Injectable({ providedIn: 'root' })
export class ClinicoService {
  private http = inject(HttpClient);
  private readonly sessoesUrl = `${environment.apiUrl}/Sessoes`;
  private readonly anamneseUrl = `${environment.apiUrl}/Anamnese`;

  // --- SESSÕES ---

  // Lista todas as sessões clínicas de um paciente específico
  listarSessoes(pacienteId: number) {
    return this.http.get<SessaoClinica[]>(`${this.sessoesUrl}/paciente/${pacienteId}`);
  }

  // Registra uma nova evolução clínica digitada manualmente
  registrarSessaoManual(dados: CriarOuEditarSessaoRequest) {
    return this.http.post<SessaoClinica>(this.sessoesUrl, dados);
  }

  // Atualiza a síntese ou hipótese diagnóstica de uma sessão existente
  atualizarSessao(sessaoId: number, dados: CriarOuEditarSessaoRequest) {
    return this.http.put<SessaoClinica>(`${this.sessoesUrl}/${sessaoId}`, dados);
  }

  // Exclui definitivamente o registro de uma sessão clínica do prontuário
  excluirSessao(sessaoId: number) {
    return this.http.delete<void>(`${this.sessoesUrl}/${sessaoId}`);
  }

  // Envia o áudio gravado ou anexado para transcrição via IA com descarte posterior da mídia
  transcreverAudio(pacienteId: number, arquivoAudio: Blob, nomeArquivo: string, hipotese?: string) {
    const formData = new FormData();
    formData.append('audio', arquivoAudio, nomeArquivo);
    if (hipotese && hipotese.trim()) {
      formData.append('hipoteseDiagnosticaLivre', hipotese.trim());
    }

    return this.http.post<SessaoClinica>(
      `${this.sessoesUrl}/${pacienteId}/transcrever-audio`,
      formData
    );
  }

  // Faz o download do relatório da sessão formatado em PDF (QuestPDF)
  baixarPdfSessao(sessaoId: number) {
    return this.http.get(`${this.sessoesUrl}/${sessaoId}/pdf`, {
      responseType: 'blob'
    });
  }

  // --- DOCUMENTOS PDF (SUPABASE STORAGE PRIVADO) ---

  // Faz upload manual de um arquivo PDF (TCLE assinado, laudos, prontuários externos)
  uploadPdfAnexo(pacienteId: number, arquivo: File) {
    const formData = new FormData();
    formData.append('arquivo', arquivo);

    return this.http.post<{ mensagem: string; caminho: string; url: string }>(
      `${this.sessoesUrl}/paciente/${pacienteId}/upload-pdf`,
      formData
    );
  }

  // Lista todos os PDFs enviados manualmente para o paciente
  listarAnexosPdf(pacienteId: number) {
    return this.http.get<AnexoPdf[]>(`${this.sessoesUrl}/paciente/${pacienteId}/anexos`);
  }

  // Gera um link assinado temporário (5 minutos) para abrir/visualizar o PDF
  obterUrlAnexo(pacienteId: number, caminho: string) {
    return this.http.get<{ url: string; expiraEmSegundos: number }>(
      `${this.sessoesUrl}/paciente/${pacienteId}/anexos/url`,
      { params: { caminho } }
    );
  }

  // Exclui um PDF anexo do paciente no Supabase Storage privado
  excluirAnexoPdf(pacienteId: number, caminho: string) {
    return this.http.delete<{ mensagem: string }>(
      `${this.sessoesUrl}/paciente/${pacienteId}/anexos`,
      { params: { caminho } }
    );
  }

  // --- ANAMNESE ---

  // Obtém a ficha de anamnese estruturada vinculada ao paciente
  obterAnamnese(pacienteId: number) {
    return this.http.get<AnamneseClinica | null>(`${this.anamneseUrl}/paciente/${pacienteId}`);
  }

  // Cria ou atualiza os dados da ficha de anamnese do paciente
  salvarAnamnese(pacienteId: number, anamnese: AnamneseClinica) {
    return this.http.put<AnamneseClinica>(`${this.anamneseUrl}/paciente/${pacienteId}`, anamnese);
  }
}