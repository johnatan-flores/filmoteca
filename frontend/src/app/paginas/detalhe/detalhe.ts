import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { catchError, of, switchMap, tap } from 'rxjs';
import { Estrelas } from '../../componentes/estrelas';
import { AuthService } from '../../core/auth';
import { mensagemDeErro } from '../../core/erros';
import { FilmesApi } from '../../core/filmes-api';
import { Filme, FilmeEntrada, StatusFilme, posterUrl } from '../../core/modelos';

// Data de hoje no fuso local, no formato do <input type="date"> (2026-12-14)
function hojeIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-detalhe',
  imports: [RouterLink, DatePipe, Estrelas],
  templateUrl: './detalhe.html',
  styleUrl: './detalhe.css'
})
export class DetalhePagina {
  private readonly api = inject(FilmesApi);
  private readonly router = inject(Router);
  readonly admin = inject(AuthService).admin;

  // ":id" da rota chega aqui (withComponentInputBinding), convertido para número
  readonly id = input.required({ transform: numberAttribute });

  readonly filme = signal<Filme | null>(null);
  readonly carregando = signal(true);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly mensagem = signal<string | null>(null);

  // Estado do formulário
  readonly status = signal<StatusFilme>('QueroAssistir');
  readonly nota = signal<number | null>(null);
  readonly dataAssistido = signal('');
  readonly review = signal('');

  readonly hoje = hojeIso();
  readonly poster = computed(() => posterUrl(this.filme()?.posterPath));
  readonly assistido = computed(() => this.status() === 'Assistido');

  // Salvar só fica ativo se algo mudou em relação ao que está salvo
  readonly alterado = computed(() => {
    const f = this.filme();
    if (!f) return false;
    return f.status !== this.status()
      || f.nota !== this.nota()
      || (f.dataAssistido ?? '') !== this.dataAssistido()
      || (f.review ?? '') !== this.review();
  });

  constructor() {
    // Recarrega se o id mudar (ex.: navegar de um filme para outro)
    toObservable(this.id).pipe(
      tap(() => { this.carregando.set(true); this.erro.set(null); }),
      switchMap(id => this.api.obter(id).pipe(
        catchError(e => {
          const naoEncontrado = e instanceof HttpErrorResponse && e.status === 404;
          this.erro.set(naoEncontrado ? 'Filme não encontrado.' : mensagemDeErro(e));
          return of(null);
        })
      )),
      takeUntilDestroyed()
    ).subscribe(f => {
      this.carregando.set(false);
      if (f) this.preencher(f);
    });
  }

  private preencher(f: Filme): void {
    this.filme.set(f);
    this.status.set(f.status);
    this.nota.set(f.nota);
    this.dataAssistido.set(f.dataAssistido ?? '');
    this.review.set(f.review ?? '');
  }

  definirStatus(status: StatusFilme): void {
    this.status.set(status);
    this.mensagem.set(null);

    // Mesma regra da API: "Quero assistir" não tem nota nem data
    if (status === 'QueroAssistir') {
      this.nota.set(null);
      this.dataAssistido.set('');
    } else if (!this.dataAssistido()) {
      this.dataAssistido.set(this.hoje);
    }
  }

  salvar(): void {
    const f = this.filme();
    if (!f) return;

    const dto: FilmeEntrada = {
      titulo: f.titulo,
      tituloOriginal: f.tituloOriginal,
      ano: f.ano,
      sinopse: f.sinopse,
      posterPath: f.posterPath,
      generos: f.generos,
      tmdbId: f.tmdbId,
      status: this.status(),
      nota: this.assistido() ? this.nota() : null,
      dataAssistido: this.assistido() ? (this.dataAssistido() || null) : null,
      review: this.review().trim() || null
    };

    this.salvando.set(true);
    this.erro.set(null);
    this.mensagem.set(null);

    this.api.atualizar(f.id, dto).subscribe({
      next: atualizado => {
        this.preencher(atualizado);
        this.salvando.set(false);
        this.mensagem.set('Alterações salvas.');
      },
      error: e => {
        this.salvando.set(false);
        this.erro.set(mensagemDeErro(e));
      }
    });
  }

  descartar(): void {
    const f = this.filme();
    if (f) this.preencher(f);
    this.mensagem.set(null);
  }

  remover(): void {
    const f = this.filme();
    if (!f || !confirm(`Remover "${f.titulo}" da sua filmoteca?`)) return;

    this.api.remover(f.id).subscribe({
      next: () => this.router.navigate(['/filmes']),
      error: e => this.erro.set(mensagemDeErro(e))
    });
  }
}
