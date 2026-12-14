import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import localePt from '@angular/common/locales/pt';
import { ApplicationConfig, LOCALE_ID, inject, provideAppInitializer } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';
import { AuthService, sessaoInterceptor } from './core/auth';

registerLocaleData(localePt);

export const appConfig: ApplicationConfig = {
  providers: [
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withFetch(), withInterceptors([sessaoInterceptor])),
    { provide: LOCALE_ID, useValue: 'pt-BR' },
    // Descobre se já existe sessão de admin antes de a tela aparecer
    provideAppInitializer(() => inject(AuthService).carregarSessao())
  ]
};
