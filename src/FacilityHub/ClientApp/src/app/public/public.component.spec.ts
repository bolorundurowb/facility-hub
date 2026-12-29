import { TestBed } from '@angular/core/testing';
import { PublicComponent } from './public.component';
import { PublicModule } from './public.module';
import { AuthService } from '../services';
import { provideTestHttp } from '../../testing/providers';

describe('PublicComponent', () => {
  const render = (loggedIn: boolean) => {
    TestBed.configureTestingModule({ imports: [ PublicModule ], providers: provideTestHttp() });
    const auth = TestBed.inject(AuthService);
    vi.spyOn(auth, 'isLoggedIn').mockReturnValue(loggedIn);
    vi.spyOn(auth, 'getUser').mockReturnValue(loggedIn ? { firstName: 'Ada', lastName: 'Lovelace' } : null);

    const fixture = TestBed.createComponent(PublicComponent);
    fixture.detectChanges();
    return fixture;
  };

  const links = (fixture: ReturnType<typeof render>) =>
    Array.from(fixture.nativeElement.querySelectorAll('.actions a') as NodeListOf<HTMLAnchorElement>)
      .map(a => [ a.textContent?.trim(), a.getAttribute('href') ]);

  it('offers sign in and registration to visitors', () => {
    const fixture = render(false);

    expect(links(fixture)).toEqual([
      [ 'Sign in', '/auth/login' ],
      [ 'Get started', '/auth/register' ],
    ]);
    expect(fixture.nativeElement.querySelector('[aria-label="Sign out"]')).toBeNull();
  });

  it('offers the profile, dashboard and sign out when signed in', () => {
    const fixture = render(true);

    expect(links(fixture)).toEqual([
      [ 'Ada Lovelace', '/dashboard/profile' ],
      [ 'Dashboard', '/dashboard' ],
    ]);
    expect(fixture.nativeElement.querySelector('[aria-label="Sign out"]')).not.toBeNull();
  });

  it('shows the theme switcher', () => {
    const fixture = render(false);

    expect(fixture.nativeElement.querySelector('fh-theme-switcher button')).not.toBeNull();
  });
});
