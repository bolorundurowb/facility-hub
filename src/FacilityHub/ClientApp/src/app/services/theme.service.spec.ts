import { TestBed } from '@angular/core/testing';
import { ThemeService } from './theme.service';

describe('ThemeService', () => {
  const root = document.documentElement;

  beforeEach(() => {
    localStorage.clear();
    root.removeAttribute('data-fh-theme');
    root.removeAttribute('data-coreui-theme');
  });

  it('follows the system theme when nothing is stored', () => {
    const service = TestBed.inject(ThemeService);

    expect(service.mode()).toBe('system');
    expect(root.getAttribute('data-fh-theme')).toBe(service.isDark() ? 'dark' : 'light');
  });

  it('applies and remembers a chosen theme', () => {
    const service = TestBed.inject(ThemeService);

    service.setMode('dark');

    expect(localStorage.getItem('fh-theme')).toBe('dark');
    expect(root.getAttribute('data-fh-theme')).toBe('dark');
    expect(root.getAttribute('data-coreui-theme')).toBe('dark');
    expect(service.isDark()).toBe(true);
  });

  it('restores the stored theme', () => {
    localStorage.setItem('fh-theme', 'light');

    const service = TestBed.inject(ThemeService);

    expect(service.mode()).toBe('light');
    expect(root.getAttribute('data-fh-theme')).toBe('light');
  });

  it('cycles light, dark and system', () => {
    localStorage.setItem('fh-theme', 'light');
    const service = TestBed.inject(ThemeService);

    service.nextMode();
    expect(service.mode()).toBe('dark');
    service.nextMode();
    expect(service.mode()).toBe('system');
    service.nextMode();
    expect(service.mode()).toBe('light');
  });
});
