import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, debounceTime, distinctUntilChanged, of, switchMap, tap } from 'rxjs';
import { mensagemDeErro } from '../../core/erros';
import { FilmesApi } from '../../core/filmes-api';
import { StatusFilme, TmdbBusca, TmdbResultado } from '../../core/modelos';

@Component({
  selector: 'app-adicionar',
  imports: [RouterLink],
  templateUrl: './adicionar.html',
  styleUrl: './adicionar.css'
})
export class AdicionarPagina {
  private readonly api = inject(FilmesApi);

  readonly termo = signal('');
  readonly pagina = signal(1);

  readonly carregando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly mensagem = signal<string | null>(null);
  readonly resultado = signal<TmdbBusca | null>(null);

  readonly importando = signal<number | null>(null);               // tmdbId sendo importado
  readonly importados = signal<Record<number, number>>({});        // tmdbId -> id na filmoteca

  private readonly busca = computed(() => ({ termo: this.termo().trim(), pagina: this.pagina() }));

  constructor() {
    toObservable(this.busca).pipe(
      debounceTime(400),
      distinctUntilChanged((a, b) => a.termo === b.termo && a.pagina === b.pagina),
      tap(() => this.erro.set(null)),
      switchMap(({ termo, pagina }) => {
        if (termo.length < 2) {
          this.carregando.set(false);
          return of(null);
        }
        this.carregando.set(true);
        return this.api.buscarTmdb(termo, pagina).pipe(
          catchError(e => { this.erro.set(mensagemDeErro(e)); return of(null); })
        );
      }),
      takeUntilDestroyed()
    ).subscribe(r => {
      this.resultado.set(r);
      this.carregando.set(false);
    });
  }

  definirTermo(valor: string): void {
    this.termo.set(valor);
    this.pagina.set(1);
    this.mensagem.set(null);
  }

  irPara(pagina: number): void {
    this.pagina.set(pagina);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  idNaFilmoteca(filme: TmdbResultado): number | null {
    return this.importados()[filme.tmdbId] ?? null;
  }

  importar(filme: TmdbResultado, status: StatusFilme): void {
    this.importando.set(filme.tmdbId);
    this.mensagem.set(null);
    this.erro.set(null);

    this.api.importarTmdb(filme.tmdbId, status).subscribe({
      next: criado => {
        // Atualiza a tela na hora, sem refazer a busca
        this.importados.update(m => ({ ...m, [filme.tmdbId]: criado.id }));
        this.importando.set(null);
        const destino = status === 'Assistido' ? 'aos assistidos' : 'à lista "Quero assistir"';
        this.mensagem.set(`"${criado.titulo}" foi adicionado ${destino}.`);
      },
      error: e => {
        this.importando.set(null);
        this.erro.set(mensagemDeErro(e));
      }
    });
  }
}
