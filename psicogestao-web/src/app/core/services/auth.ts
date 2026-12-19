import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs/operators';
import { environment } from '../../../environments/environment';

export interface AuthResponse {
  token: string;
  expiraEm: string;
  profissionalId: number;
  nomeCompleto: string;
  crp: string;
  email: string;
}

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
  fotoPerfil = signal<string | null>(this.carregarFotoSalva());

  login(credentials: { email: string; senha: string }) {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/Auth/login`, credentials).pipe(
      tap(res => {
        localStorage.setItem(this.TOKEN_KEY, res.token);
        this.isAuthenticated.set(true);
        this.fotoPerfil.set(this.carregarFotoSalva());
      })
    );
  }

  register(dados: CadastroRequest) {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/Auth/cadastro`, dados).pipe(
      tap(res => {
        if (res?.token) {
          localStorage.setItem(this.TOKEN_KEY, res.token);
          this.isAuthenticated.set(true);
          this.fotoPerfil.set(this.carregarFotoSalva());
        }
      })
    );
  }

  recuperarSenha(email: string) {
    return this.http.post<{ mensagem: string }>(`${environment.apiUrl}/Auth/esqueci-senha`, { email });
  }

  redefinirSenha(token: string, novaSenha: string) {
    return this.http.post<{ mensagem: string }>(`${environment.apiUrl}/Auth/redefinir-senha`, {
      token,
      novaSenha
    });
  }

  getToken(): string | null {
    return localStorage.getItem(this.TOKEN_KEY);
  }

  private lerPayloadJwt(): any | null {
    const token = this.getToken();
    if (!token) return null;

    try {
      const base64Url = token.split('.')[1];
      const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
      const jsonPayload = decodeURIComponent(
        atob(base64)
          .split('')
          .map(c => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
          .join('')
      );
      return JSON.parse(jsonPayload);
    } catch {
      return null;
    }
  }

  obterProfissionalId(): number | null {
    const payload = this.lerPayloadJwt();
    if (!payload) return null;

    const id =
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ||
      payload['nameid'] ||
      payload['sub'];

    return id ? Number(id) : null;
  }

  obterProfissionalLogado(): { nome: string; crp: string; iniciais: string } {
    const payload = this.lerPayloadJwt();
    if (!payload) return { nome: 'Profissional', crp: '', iniciais: 'PR' };

    const nome: string =
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ||
      payload['unique_name'] ||
      payload['name'] ||
      'Profissional';

    const crp: string = payload['crp'] || '';

    // Gera até 2 iniciais ignorando títulos como "Dr." ou "Dra."
    const partes = nome
      .replace(/^(dr\.?|dra\.?)\s+/i, '')
      .trim()
      .split(/\s+/)
      .filter(Boolean);

    const iniciais = partes.length >= 2
      ? (partes[0][0] + partes[partes.length - 1][0]).toUpperCase()
      : nome.substring(0, 2).toUpperCase();

    return { nome, crp, iniciais };
  }

  private getFotoStorageKey(): string {
    const id = this.obterProfissionalId() ?? 'default';
    return `psico_foto_${id}`;
  }

  private carregarFotoSalva(): string | null {
    return localStorage.getItem(this.getFotoStorageKey());
  }

  // Redimensiona a imagem no cliente para 160x160px e salva no localStorage
  salvarFotoPerfil(file: File): void {
    const reader = new FileReader();
    reader.onload = (e: any) => {
      const img = new Image();
      img.onload = () => {
        const canvas = document.createElement('canvas');
        const size = 160;
        canvas.width = size;
        canvas.height = size;

        const ctx = canvas.getContext('2d');
        if (!ctx) return;

        // Recorte centralizado quadrado (object-fit: cover)
        const minSide = Math.min(img.width, img.height);
        const sx = (img.width - minSide) / 2;
        const sy = (img.height - minSide) / 2;

        ctx.drawImage(img, sx, sy, minSide, minSide, 0, 0, size, size);
        const base64 = canvas.toDataURL('image/jpeg', 0.85);

        localStorage.setItem(this.getFotoStorageKey(), base64);
        this.fotoPerfil.set(base64);
      };
      img.src = e.target.result;
    };
    reader.readAsDataURL(file);
  }

  logout(): void {
    localStorage.removeItem(this.TOKEN_KEY);
    this.isAuthenticated.set(false);
    this.fotoPerfil.set(null);
    this.router.navigate(['/login']);
  }
}