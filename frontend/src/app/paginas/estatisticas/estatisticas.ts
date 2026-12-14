import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';
import { Estrelas } from '../../componentes/estrelas';
import { AuthService } from '../../core/auth';
import { mensagemDeErro } from '../../core/erros';
import { FilmesApi } from '../../core/filmes-api';
import { posterUrl } from '../../core/modelos';

@Component({
  selector: 'app-estatisticas',
  imports: [RouterLink, DatePipe, DecimalPipe, Estrelas],
  templateUrl: './estatisticas.html',
  styleUrl: './estatisticas.css'
})
export class EstatisticasPagina {
  private readonly api = inject(FilmesApi);
  readonly admin = inject(AuthService).admin;

  readonly erro = signal<string | null>(null);

  // undefined = carregando | null = erro | objeto = dados
  readonly dados = toSignal(
    this.api.estatisticas().pipe(
      catchError(e => { this.erro.set(mensagemDeErro(e)); return of(null); })
    ),
    { initialValue: undefined }
  );

  readonly carregando = computed(() => this.dados() === undefined);

  // Maiores valores: base para calcular o tamanho proporcional de cada barra
  readonly maxMes = computed(() =>
    Math.max(1, ...(this.dados()?.assistidosPorMes.map(m => m.quantidade) ?? [])));
  readonly maxNota = computed(() =>
    Math.max(1, ...(this.dados()?.distribuicaoNotas.map(n => n.quantidade) ?? [])));
  readonly maxGenero = computed(() =>
    Math.max(1, ...(this.dados()?.topGeneros.map(g => g.quantidade) ?? [])));

  // Notas de 5 para 1 (a maior em cima)
  readonly notasDesc = computed(() => [...(this.dados()?.distribuicaoNotas ?? [])].reverse());

  readonly notaMediaArredondada = computed(() => Math.round(this.dados()?.notaMedia ?? 0));
  readonly posterUltimo = computed(() => posterUrl(this.dados()?.ultimoAssistido?.posterPath));

  percentual(valor: number, maximo: number): number {
    return (valor / maximo) * 100;
  }
}
