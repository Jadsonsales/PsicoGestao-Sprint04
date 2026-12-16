import { Injectable, signal, effect } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly STORAGE_KEY = 'psico_theme';
  private readonly ACCENT_KEY = 'psico_accent';
  private readonly DEFAULT_ACCENT = '#14b8a6';

  readonly accentPresets = [
    { name: 'Teal', hex: '#14b8a6' },
    { name: 'Índigo', hex: '#6366f1' },
    { name: 'Lavanda', hex: '#8b5cf6' },
    { name: 'Azul', hex: '#3b82f6' },
    { name: 'Esmeralda', hex: '#10b981' },
    { name: 'Âmbar', hex: '#f59e0b' },
  ];

  isDark = signal<boolean>(this.carregarTemaInicial());
  accentColor = signal<string>(this.carregarCorInicial());

  constructor() {
    effect(() => {
      const dark = this.isDark();
      document.documentElement.setAttribute('data-theme', dark ? 'dark' : 'light');
      localStorage.setItem(this.STORAGE_KEY, dark ? 'dark' : 'light');
    });

    effect(() => {
      const cor = this.accentColor();
      document.documentElement.style.setProperty('--accent-base', cor);
      localStorage.setItem(this.ACCENT_KEY, cor);
    });
  }

  toggleTheme(): void {
    this.isDark.update(v => !v);
  }

  setAccent(hex: string): void {
    this.accentColor.set(hex);
  }

  private carregarTemaInicial(): boolean {
    const salvo = localStorage.getItem(this.STORAGE_KEY);
    if (salvo) return salvo === 'dark';
    return window.matchMedia('(prefers-color-scheme: dark)').matches;
  }

  private carregarCorInicial(): string {
    return localStorage.getItem(this.ACCENT_KEY) || this.DEFAULT_ACCENT;
  }
}
