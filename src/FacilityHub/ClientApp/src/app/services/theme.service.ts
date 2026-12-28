import { Injectable, OnDestroy, signal } from '@angular/core';

export type ThemeMode = 'light' | 'dark' | 'system';

const STORAGE_KEY = 'fh-theme';

@Injectable({ providedIn: 'root' })
export class ThemeService implements OnDestroy {
  readonly mode = signal<ThemeMode>(this.readMode());
  readonly isDark = signal(false);

  private readonly media = window.matchMedia?.('(prefers-color-scheme: dark)');
  private readonly onSystemChange = () => this.apply();

  constructor() {
    this.media?.addEventListener?.('change', this.onSystemChange);
    this.apply();
  }

  ngOnDestroy() {
    this.media?.removeEventListener?.('change', this.onSystemChange);
  }

  setMode(mode: ThemeMode) {
    this.mode.set(mode);
    localStorage.setItem(STORAGE_KEY, mode);
    this.apply();
  }

  nextMode() {
    const order: ThemeMode[] = [ 'light', 'dark', 'system' ];
    this.setMode(order[(order.indexOf(this.mode()) + 1) % order.length]);
  }

  private apply() {
    const dark = this.mode() === 'dark' || (this.mode() === 'system' && !!this.media?.matches);
    const theme = dark ? 'dark' : 'light';
    this.isDark.set(dark);
    document.documentElement.setAttribute('data-fh-theme', theme);
    document.documentElement.setAttribute('data-coreui-theme', theme);
  }

  private readMode(): ThemeMode {
    const stored = localStorage.getItem(STORAGE_KEY);
    return stored === 'light' || stored === 'dark' ? stored : 'system';
  }
}
