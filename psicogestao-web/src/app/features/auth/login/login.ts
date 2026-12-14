import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth';
import { ThemeService } from '../../../core/services/theme';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './login.html',
  styleUrl: './login.scss'
})
export class Login {
  private auth = inject(AuthService);
  private router = inject(Router);
  theme = inject(ThemeService);

  isRegister = signal(false);
  loading = signal(false);
  erro = signal('');
  sucesso = signal('');

  nome = '';
  crp = '';
  email = '';
  senha = '';

  toggleMode() {
    this.isRegister.update(v => !v);
    this.erro.set('');
    this.sucesso.set('');
  }

  onSubmit() {
    this.loading.set(true);
    this.erro.set('');
    this.sucesso.set('');

    if (this.isRegister()) {
      this.auth.register({
        nomeCompleto: this.nome,
        crp: this.crp,
        email: this.email,
        senha: this.senha
      }).subscribe({
        next: () => {
          this.loading.set(false);
          this.router.navigate(['/agenda']);
        },
        error: (err) => {
          this.loading.set(false);
          this.erro.set(err?.error?.mensagem || 'Erro ao cadastrar. Verifique os dados informados.');
        }
      });
    } else {
      this.auth.login({ email: this.email, senha: this.senha }).subscribe({
        next: () => {
          this.loading.set(false);
          this.router.navigate(['/agenda']);
        },
        error: (err) => {
          this.loading.set(false);
          this.erro.set(err?.error?.mensagem || 'E-mail ou senha inválidos.');
        }
      });
    }
  }
}