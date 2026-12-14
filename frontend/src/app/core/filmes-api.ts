import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  Estatisticas, Filme, FilmeEntrada, FiltroFilmes, MarcarAssistido,
  Pagina, StatusFilme, TmdbBusca
} from './modelos';

@Injectable({ providedIn: 'root' })
export class FilmesApi {
  private readonly http = inject(HttpClient);

  listar(filtro: FiltroFilmes): Observable<Pagina<Filme>> {
    // Só envia os filtros preenchidos
    let params = new HttpParams();
    for (const [chave, valor] of Object.entries(filtro)) {
      if (valor !== null && valor !== undefined && valor !== '') {
        params = params.set(chave, String(valor));
      }
    }
    return this.http.get<Pagina<Filme>>('/api/filmes', { params });
  }

  generos(): Observable<string[]> {
    return this.http.get<string[]>('/api/filmes/generos');
  }

  obter(id: number): Observable<Filme> {
    return this.http.get<Filme>(`/api/filmes/${id}`);
  }

  criar(dto: FilmeEntrada): Observable<Filme> {
    return this.http.post<Filme>('/api/filmes', dto);
  }

  atualizar(id: number, dto: FilmeEntrada): Observable<Filme> {
    return this.http.put<Filme>(`/api/filmes/${id}`, dto);
  }

  marcarAssistido(id: number, dto: MarcarAssistido): Observable<Filme> {
    return this.http.patch<Filme>(`/api/filmes/${id}/assistir`, dto);
  }

  remover(id: number): Observable<void> {
    return this.http.delete<void>(`/api/filmes/${id}`);
  }

  buscarTmdb(termo: string, pagina = 1): Observable<TmdbBusca> {
    return this.http.get<TmdbBusca>('/api/tmdb/buscar', { params: { termo, pagina } });
  }

  importarTmdb(tmdbId: number, status: StatusFilme): Observable<Filme> {
    return this.http.post<Filme>(`/api/tmdb/importar/${tmdbId}`, null, { params: { status } });
  }

  estatisticas(): Observable<Estatisticas> {
    return this.http.get<Estatisticas>('/api/estatisticas');
  }
}
