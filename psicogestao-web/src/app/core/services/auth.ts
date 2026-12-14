import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs/operators';
import { environment } from '../../../environments/environment';

// Espelha o AuthResponseDto retornado tanto no /login quanto no /cadastro
export interface AuthResponse {
  token: string;
  expiraEm: string;
  profissionalId: number;
  nomeCompleto: string;
  crp: string;
  email: string;
}

// Espelha o CadastroProfissionalDto esperado pelo POST /api/Auth/cadastro
export interface CadastroRequest {
  nomeCompleto: string;
  crp: string;
  email: string;
  senha: string;
  abordagemTeorica?: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private readonly TOKEN_KEY = 'psico_token';

  isAuthenticated = signal<boolean>(!!this.getToken());

  // Realiza login no endpoint POST /api/Auth/login
  login(credentials: { email: string; senha: string }) {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/Auth/login`, credentials).pipe(
      tap(res => {
        localStorage.setItem(this.TOKEN_KEY, res.token);
        this.isAuthenticated.set(true);
      })
    );
  }

  // Realiza cadastro no endpoint POST /api/Auth/cadastro e já salva o token retornado
  register(dados: CadastroRequest) {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/Auth/cadastro`, dados).pipe(
      tap(res => {
        if (res?.token) {
          localStorage.setItem(this.TOKEN_KEY, res.token);
          this.isAuthenticated.set(true);
        }
      })
    );
  }

  getToken(): string | null {
    return localStorage.getItem(this.TOKEN_KEY);
  }

  // Extrai o ID numérico do profissional logado a partir do payload do token JWT
  obterProfissionalId(): number | null {
    const token = this.getToken();
    if (!token) return null;

    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      const id =
        payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ||
        payload['nameid'] ||
        payload['sub'];

      return id ? Number(id) : null;
    } catch {
      return null;
    }
  }

  logout(): void {
    localStorage.removeItem(this.TOKEN_KEY);
    this.isAuthenticated.set(false);
    this.router.navigate(['/login']);
  }
}