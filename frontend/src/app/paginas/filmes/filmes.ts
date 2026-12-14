import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { CartaoFilme } from '../../componentes/cartao-filme';
import { AuthService } from '../../core/auth';
import { mensagemDeErro } from '../../core/erros';
import { FilmesApi } from '../../core/filmes-api';
import {
  DirecaoOrdenacao, Filme, FiltroFilmes, OrdenacaoFilmes, Pagina, StatusFilme
} from '../../core/modelos';

type FiltroStatus = '' | StatusFilme;

@Component({
  selector: 'app-filmes',
  imports: [RouterLink, CartaoFilme],
  templateUrl: './filmes.html',
  styleUrl: './filmes.css'
})
export class FilmesPagina {
  private readonly api = inject(FilmesApi);
  readonly admin = inject(AuthService).admin;

  readonly abas: readonly { valor: FiltroStatus; rotulo: string }[] = [
    { valor: '', rotulo: 'Todos' },
    { valor: 'Assistido', rotulo: 'Assistidos' },
    { valor: 'QueroAssistir', rotulo: 'Quero assistir' }
  ];

  readonly ordenacoes = [
    { valor: 'Recentes-Desc', rotulo: 'Adicionados recentemente' },
    { valor: 'DataAssistido-Desc', rotulo: 'Assistidos recentemente' },
    { valor: 'Nota-Desc', rotulo: 'Maior nota' },
    { valor: 'Titulo-Asc', rotulo: 'Título (A–Z)' },
    { valor: 'Ano-Desc', rotulo: 'Lançamento (mais novos)' }
  ] as const;

  // Estado dos filtros
  readonly termo = signal('');
  readonly status = signal<FiltroStatus>('');
  readonly genero = signal('');
  readonly ordenacao = signal<string>('Recentes-Desc');
  readonly pagina = signal(1);

  // Estado da tela
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly resultado = signal<Pagina<Filme> | null>(null);

  readonly generos = toSignal(
    this.api.generos().pipe(catchError(() => of<string[]>([]))),
    { initialValue: [] as string[] }
  );

  // Junta todos os filtros num objeto; muda sempre que qualquer um deles mudar
  private readonly filtro = computed<FiltroFilmes>(() => {
    const [ordenarPor, direcao] = this.ordenacao().split('-') as [OrdenacaoFilmes, DirecaoOrdenacao];
    return {
      termo: this.termo().trim() || null,
      status: this.status() || null,
      genero: this.genero() || null,
      ordenarPor,
      direcao,
      pagina: this.pagina(),
      tamanhoPagina: 12
    };
  });

  constructor() {
    // Filtro mudou -> espera 300 ms -> chama a API (cancelando a chamada anterior, se houver)
    toObservable(this.filtro).pipe(
      debounceTime(300),
      tap(() => { this.carregando.set(true); this.erro.set(null); }),
      switchMap(f => this.api.listar(f).pipe(
        catchError(e => { this.erro.set(mensagemDeErro(e)); return of(null); })
      )),
      takeUntilDestroyed()
    ).subscribe(r => {
      this.resultado.set(r);
      this.carregando.set(false);
    });
  }

  // Qualquer filtro novo volta para a página 1
  definirTermo(valor: string): void { this.termo.set(valor); this.pagina.set(1); }
  definirStatus(valor: FiltroStatus): void { this.status.set(valor); this.pagina.set(1); }
  definirGenero(valor: string): void { this.genero.set(valor); this.pagina.set(1); }
  definirOrdenacao(valor: string): void { this.ordenacao.set(valor); this.pagina.set(1); }

  irPara(pagina: number): void {
    this.pagina.set(pagina);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }
}
