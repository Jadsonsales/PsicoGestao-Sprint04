import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth';
import { ThemeService } from '../../../core/services/theme';

/**
 * Componente responsável pela autenticação e cadastro de profissionais:
 * - Alterna entre o modo de Login e Criação de Conta (Cadastro)
 * - Valida o aceite obrigatório dos Termos de Uso e LGPD no cadastro
 * - Realiza login automático após o cadastro (via token retornado pelo AuthService)
 */
@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './login.html',
  styleUrl: './login.scss'
})
export class Login {
  private authService = inject(AuthService);
  private router = inject(Router);

  // Serviço público para controlar o tema claro/escuro no botão flutuante do HTML
  theme = inject(ThemeService);

  // Controla se o formulário está em modo de Cadastro (true) ou Login (false)
  isRegister = signal(false);

  // Indicador de carregamento e mensagens de alerta na interface
  loading = signal(false);
  erro = signal('');
  sucesso = signal('');

  // Controla a visibilidade da senha no campo (olho aberto/fechado)
  mostrarSenha = signal(false);

  // Campos vinculados ao formulário via [(ngModel)]
  nome = '';
  crp = '';
  email = '';
  senha = '';
  aceiteLgpd = false;

  /**
   * Alterna entre as telas de Login e Cadastro,
   * limpando alertas anteriores, o aceite da LGPD e a visibilidade da senha.
   */
  toggleMode(): void {
    this.isRegister.update(atual => !atual);
    this.erro.set('');
    this.sucesso.set('');
    this.aceiteLgpd = false;
    this.mostrarSenha.set(false);
  }

  /**
   * Processa o envio do formulário conforme o modo ativo (Cadastro ou Login).
   */
  onSubmit(): void {
    this.erro.set('');
    this.sucesso.set('');

    if (this.isRegister()) {
      // Validação obrigatória do consentimento LGPD e sigilo profissional (CFP)
      if (!this.aceiteLgpd) {
        this.erro.set('É necessário aceitar os Termos de Uso e a Política de Privacidade (LGPD) para criar sua conta.');
        return;
      }

      if (!this.nome.trim() || !this.crp.trim() || !this.email.trim() || !this.senha.trim()) {
        this.erro.set('Preencha todos os campos obrigatórios para o cadastro.');
        return;
      }

      this.loading.set(true);

      this.authService.register({
        nomeCompleto: this.nome.trim(),
        crp: this.crp.trim(),
        email: this.email.trim(),
        senha: this.senha
      }).subscribe({
        next: (res) => {
          this.loading.set(false);
          if (res?.token) {
            this.router.navigate(['/']);
          } else {
            this.isRegister.set(false);
            this.aceiteLgpd = false;
            this.senha = '';
            this.mostrarSenha.set(false);
            this.sucesso.set('Conta criada com sucesso! Faça login para acessar o consultório.');
          }
        },
        error: (err: any) => {
          this.loading.set(false);
          // Evita exibir stack trace técnico caso o servidor retorne erro 500 em texto puro
          const msgCurta = typeof err?.error === 'string' && err.error.length < 150
            ? err.error
            : err?.error?.mensagem;

          this.erro.set(msgCurta || 'Não foi possível criar a conta. Verifique se o e-mail ou CRP já estão cadastrados.');
        }
      });

    } else {
      // Fluxo de Login
      if (!this.email.trim() || !this.senha.trim()) {
        this.erro.set('Informe o seu e-mail profissional e senha.');
        return;
      }

      this.loading.set(true);

      this.authService.login({
        email: this.email.trim(),
        senha: this.senha
      }).subscribe({
        next: () => {
          this.loading.set(false);
          this.router.navigate(['/']);
        },
        error: (err: any) => {
          this.loading.set(false);
          this.erro.set(err?.error?.mensagem || 'E-mail ou senha inválidos.');
        }
      });
    }
  }
}