import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth';
import { ThemeService } from '../../../core/services/theme';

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

  theme = inject(ThemeService);

  // Modos da tela: Login, Cadastro ou Recuperar Senha
  isRegister = signal(false);
  isForgotPassword = signal(false);

  loading = signal(false);
  erro = signal('');
  sucesso = signal('');

  // Controla a visibilidade da senha no campo (olho aberto/fechado)
  mostrarSenha = signal(false);

  nome = '';
  crp = '';
  email = '';
  senha = '';
  aceiteLgpd = false;

  toggleMode(): void {
    this.isForgotPassword.set(false);
    this.isRegister.update(atual => !atual);
    this.limparFeedback();
    this.aceiteLgpd = false;
    this.mostrarSenha.set(false);
  }

  abrirRecuperarSenha(): void {
    this.isRegister.set(false);
    this.isForgotPassword.set(true);
    this.limparFeedback();
    this.mostrarSenha.set(false);
  }

  voltarParaLogin(): void {
    this.isForgotPassword.set(false);
    this.isRegister.set(false);
    this.limparFeedback();
    this.mostrarSenha.set(false);
  }

  private limparFeedback(): void {
    this.erro.set('');
    this.sucesso.set('');
  }

  onSubmit(): void {
    this.limparFeedback();

    // Fluxo de Recuperação de Senha (real via API/Resend)
    if (this.isForgotPassword()) {
      if (!this.email.trim()) {
        this.erro.set('Informe o seu e-mail profissional para recuperar a senha.');
        return;
      }

      this.loading.set(true);

      this.authService.recuperarSenha(this.email.trim()).subscribe({
        next: (res) => {
          this.loading.set(false);
          this.sucesso.set(
            res?.mensagem || 'Se o e-mail informado estiver cadastrado, enviaremos as instruções para redefinir sua senha.'
          );
        },
        error: (err: any) => {
          this.loading.set(false);
          this.erro.set(
            err?.error?.mensagem || 'Não foi possível enviar o e-mail de recuperação. Tente novamente.'
          );
        }
      });
      return;
    }

    if (this.isRegister()) {
      if (!this.aceiteLgpd) {
        this.erro.set('É necessário aceitar os Termos de Uso e a Política de Privacidade (LGPD) para criar sua conta.');
        return;
      }

      if (!this.nome.trim() || !this.crp.trim() || !this.email.trim() || !this.senha.trim()) {
        this.erro.set('Preencha todos os campos obrigatórios para o cadastro.');
        return;
      }

      if (this.senha.length < 6) {
        this.erro.set('A senha deve ter no mínimo 6 caracteres.');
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

          const errosValidacao = err?.error?.errors;
          if (errosValidacao) {
            this.erro.set(Object.values(errosValidacao).flat().join(' '));
            return;
          }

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