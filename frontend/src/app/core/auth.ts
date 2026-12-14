import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Observable, catchError, finalize, firstValueFrom, tap, throwError } from 'rxjs';

export interface Sessao {
  admin: boolean;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly _admin = signal(false);

  // Somente leitura para o resto do app; só este serviço altera
  readonly admin = this._admin.asReadonly();

  // Chamado antes de a tela aparecer (provideAppInitializer)
  async carregarSessao(): Promise<void> {
    try {
      const sessao = await firstValueFrom(this.http.get<Sessao>('/api/auth/sessao'));
      this._admin.set(sessao.admin);
    } catch {
      this._admin.set(false); // API fora do ar não impede o app de abrir
    }
  }

  entrar(senha: string): Observable<Sessao> {
    return this.http.post<Sessao>('/api/auth/entrar', { senha }).pipe(
      tap(sessao => this._admin.set(sessao.admin))
    );
  }

  sair(): Observable<void> {
    return this.http.post<void>('/api/auth/sair', null).pipe(
      finalize(() => this._admin.set(false))
    );
  }

  sessaoExpirou(): void {
    this._admin.set(false);
  }
}

// Bloqueia rotas de admin e manda para o login, lembrando de onde o usuário veio
export const adminGuard: CanActivateFn = (_rota, estado) =>
  inject(AuthService).admin()
    ? true
    : inject(Router).createUrlTree(['/entrar'], { queryParams: { voltar: estado.url } });

// Qualquer 401 fora do login significa sessão expirada: atualiza o estado do front
export const sessaoInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  return next(req).pipe(
    catchError(erro => {
      if (erro instanceof HttpErrorResponse && erro.status === 401 && !req.url.includes('/api/auth/')) {
        auth.sessaoExpirou();
      }
      return throwError(() => erro);
    })
  );
};
