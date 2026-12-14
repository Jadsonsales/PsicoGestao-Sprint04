import { Injectable, signal, effect } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly STORAGE_KEY = 'psico_theme';

  isDark = signal<boolean>(this.carregarTemaInicial());

  constructor() {
    effect(() => {
      const dark = this.isDark();
      document.documentElement.setAttribute('data-theme', dark ? 'dark' : 'light');
      localStorage.setItem(this.STORAGE_KEY, dark ? 'dark' : 'light');
    });
  }

  toggleTheme(): void {
    this.isDark.update(v => !v);
  }

  private carregarTemaInicial(): boolean {
    const salvo = localStorage.getItem(this.STORAGE_KEY);
    if (salvo) return salvo === 'dark';
    return window.matchMedia('(prefers-color-scheme: dark)').matches;
  }
}