import { Component, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth';
import { mensagemDeErro } from '../../core/erros';

@Component({
  selector: 'app-entrar',
  template: `
    <div class="caixa">
      <h1>Área do administrador</h1>

      @if (auth.admin()) {
        <p class="sucesso">✓ Você já está conectado como administrador.</p>
        <button type="button" class="botao secundario" (click)="sair()">Sair</button>
      } @else {
        <p class="info">Visitantes navegam livremente. O login libera adicionar, avaliar e remover filmes.</p>

        <form (submit)="entrar($event)">
          <label class="campo">
            <span class="rotulo">Senha</span>
            <input type="password" autocomplete="current-password" autofocus
                   [value]="senha()" (input)="senha.set($any($event.target).value)" />
          </label>

          @if (erro(); as m) {
            <p class="erro">{{ m }}</p>
          }

          <button type="submit" class="botao" [disabled]="!senha() || enviando()">
            {{ enviando() ? 'Entrando...' : 'Entrar' }}
          </button>
        </form>
      }
    </div>
  `,
  styles: `
    .caixa { max-width: 420px; margin: 2rem auto; background: var(--superficie);
             border: 1px solid var(--borda); border-radius: var(--raio); padding: 2rem;
             display: flex; flex-direction: column; gap: 1rem; }
    h1 { margin: 0; font-size: 1.4rem; }
    form { display: flex; flex-direction: column; gap: 1rem; }
    .campo { display: flex; flex-direction: column; gap: .35rem; }
    .rotulo { font-size: .85rem; font-weight: 600; color: var(--texto-suave); }
  `
})
export class EntrarPagina {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly voltar = input<string>(); // ?voltar=/adicionar (vem da rota)

  readonly senha = signal('');
  readonly enviando = signal(false);
  readonly erro = signal<string | null>(null);

  entrar(evento: Event): void {
    evento.preventDefault();
    this.enviando.set(true);
    this.erro.set(null);

    this.auth.entrar(this.senha()).subscribe({
      next: () => this.router.navigateByUrl(this.destinoSeguro()),
      error: e => {
        this.enviando.set(false);
        this.senha.set('');
        this.erro.set(mensagemDeErro(e));
      }
    });
  }

  sair(): void {
    this.auth.sair().subscribe(() => this.router.navigate(['/filmes']));
  }

  // Só aceita caminhos internos: impede usar o ?voltar= para mandar o usuário a outro site
  private destinoSeguro(): string {
    const destino = this.voltar();
    return destino && destino.startsWith('/') && !destino.startsWith('//') ? destino : '/filmes';
  }
}
