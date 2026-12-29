import { TestBed } from '@angular/core/testing';
import { ThemeSwitcherComponent } from './theme-switcher.component';
import { SharedModule } from './shared.module';
import { ThemeService } from '../services/theme.service';

describe('ThemeSwitcherComponent', () => {
  beforeEach(() => localStorage.clear());

  const render = () => {
    TestBed.configureTestingModule({ imports: [ SharedModule ] });
    const fixture = TestBed.createComponent(ThemeSwitcherComponent);
    fixture.detectChanges();
    return fixture;
  };

  const button = (fixture: ReturnType<typeof render>) =>
    fixture.nativeElement.querySelector('button') as HTMLButtonElement;

  it('cycles through light, dark and system with one button', () => {
    const fixture = render();
    const theme = TestBed.inject(ThemeService);
    theme.setMode('light');
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelectorAll('button').length).toBe(1);
    expect(button(fixture).getAttribute('aria-label')).toBe('Theme: Light. Switch to Dark');

    button(fixture).click();
    fixture.detectChanges();
    expect(theme.mode()).toBe('dark');
    expect(button(fixture).getAttribute('aria-label')).toBe('Theme: Dark. Switch to System');

    button(fixture).click();
    fixture.detectChanges();
    expect(theme.mode()).toBe('system');
    expect(button(fixture).getAttribute('aria-label')).toBe('Theme: System. Switch to Light');

    button(fixture).click();
    expect(theme.mode()).toBe('light');
  });
});
