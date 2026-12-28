import { Component, EnvironmentProviders, Provider } from '@angular/core';
import { provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Routes } from '@angular/router';

export const BASE_URL = 'http://localhost/';

@Component({ template: '' })
export class BlankComponent {
}

// The feature modules are loaded the way AppRoutingModule loads them, without the layout components and guard,
// and every other URL resolves so a test can assert on router.url after a navigation.
const routes: Routes = [
  { path: 'auth', loadChildren: () => import('../app/auth/auth.module').then(m => m.AuthModule) },
  { path: 'dashboard', loadChildren: () => import('../app/dashboard/dashboard.module').then(m => m.DashboardModule) },
  { path: '**', component: BlankComponent },
];

export const provideTestHttp = (): Array<Provider | EnvironmentProviders> => [
  provideHttpClient(withInterceptorsFromDi()),
  provideHttpClientTesting(),
  { provide: 'BASE_URL', useValue: BASE_URL },
  provideRouter(routes),
];
