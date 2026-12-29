import { TestBed } from '@angular/core/testing';
import { LogoComponent } from './logo.component';
import { SharedModule } from './shared.module';
import { ThemeService } from '../services/theme.service';

describe('LogoComponent', () => {
  beforeEach(() => localStorage.clear());

  const render = () => {
    TestBed.configureTestingModule({ imports: [ SharedModule ] });
    const fixture = TestBed.createComponent(LogoComponent);
    fixture.detectChanges();
    return fixture;
  };

  const image = (fixture: ReturnType<typeof render>) =>
    fixture.nativeElement.querySelector('img') as HTMLImageElement;

  it('sizes the mark by height so the portrait logo is not squeezed into a square', () => {
    const fixture = render();
    const logo = image(fixture);

    expect(logo.style.height).toBe('32px');
    expect(logo.style.width).toBe('');
  });

  it('uses the colour logo on a light background', () => {
    const fixture = render();
    TestBed.inject(ThemeService).setMode('light');
    fixture.detectChanges();

    expect(image(fixture).getAttribute('src')).toBe('/assets/logo/main-transparent.svg');
  });

  it('uses the white logo on a dark background', () => {
    const fixture = render();
    TestBed.inject(ThemeService).setMode('dark');
    fixture.detectChanges();

    expect(image(fixture).getAttribute('src')).toBe('/assets/logo/white-transparent.svg');
  });
});
