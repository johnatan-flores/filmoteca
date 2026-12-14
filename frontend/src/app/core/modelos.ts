// Espelham os DTOs da API (.NET devolve camelCase)

export type StatusFilme = 'QueroAssistir' | 'Assistido';
export type OrdenacaoFilmes = 'Recentes' | 'Titulo' | 'Ano' | 'Nota' | 'DataAssistido';
export type DirecaoOrdenacao = 'Asc' | 'Desc';

export interface Filme {
  id: number;
  tmdbId: number | null;
  titulo: string;
  tituloOriginal: string | null;
  ano: number | null;
  sinopse: string | null;
  posterPath: string | null;
  generos: string[];
  status: StatusFilme;
  nota: number | null;
  review: string | null;
  dataAssistido: string | null; // "2026-12-14"
  criadoEm: string;
  atualizadoEm: string;
}

export interface FilmeEntrada {
  titulo: string;
  tituloOriginal?: string | null;
  ano?: number | null;
  sinopse?: string | null;
  posterPath?: string | null;
  generos: string[];
  tmdbId?: number | null;
  status: StatusFilme;
  nota?: number | null;
  review?: string | null;
  dataAssistido?: string | null;
}

export interface MarcarAssistido {
  nota?: number | null;
  review?: string | null;
  dataAssistido?: string | null;
}

export interface FiltroFilmes {
  status?: StatusFilme | null;
  termo?: string | null;
  genero?: string | null;
  anoDe?: number | null;
  anoAte?: number | null;
  notaMinima?: number | null;
  ordenarPor?: OrdenacaoFilmes;
  direcao?: DirecaoOrdenacao;
  pagina?: number;
  tamanhoPagina?: number;
}

export interface Pagina<T> {
  itens: T[];
  pagina: number;
  tamanhoPagina: number;
  totalItens: number;
  totalPaginas: number;
}

export interface TmdbResultado {
  tmdbId: number;
  titulo: string;
  tituloOriginal: string | null;
  ano: number | null;
  sinopse: string | null;
  posterUrl: string | null;
  jaCadastrado: boolean;
}

export interface TmdbBusca {
  pagina: number;
  totalPaginas: number;
  totalResultados: number;
  resultados: TmdbResultado[];
}

export interface Estatisticas {
  totalFilmes: number;
  totalAssistidos: number;
  totalQueroAssistir: number;
  notaMedia: number | null;
  distribuicaoNotas: { nota: number; quantidade: number }[];
  topGeneros: { genero: string; quantidade: number; notaMedia: number | null }[];
  assistidosPorMes: { mes: string; quantidade: number }[];
  ultimoAssistido: {
    id: number;
    titulo: string;
    posterPath: string | null;
    nota: number | null;
    dataAssistido: string | null;
  } | null;
}

// A API guarda só o caminho do pôster ("/abc.jpg"); a URL completa é montada aqui
const POSTER_BASE = 'https://image.tmdb.org/t/p/w342';

export function posterUrl(posterPath: string | null | undefined): string | null {
  return posterPath ? POSTER_BASE + posterPath : null;
}
