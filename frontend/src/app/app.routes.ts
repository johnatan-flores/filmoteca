import { Routes } from '@angular/router';
import { adminGuard } from './core/auth';

// loadComponent = lazy loading: cada página só é baixada quando acessada
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'filmes' },
  {
    path: 'filmes',
    title: 'Minha filmoteca · Filmoteca',
    loadComponent: () => import('./paginas/filmes/filmes').then(m => m.FilmesPagina)
  },
  {
    path: 'filmes/:id',
    title: 'Filme · Filmoteca',
    loadComponent: () => import('./paginas/detalhe/detalhe').then(m => m.DetalhePagina)
  },
  {
    path: 'adicionar',
    title: 'Adicionar filme · Filmoteca',
    canActivate: [adminGuard],
    loadComponent: () => import('./paginas/adicionar/adicionar').then(m => m.AdicionarPagina)
  },
  {
    path: 'estatisticas',
    title: 'Estatísticas · Filmoteca',
    loadComponent: () => import('./paginas/estatisticas/estatisticas').then(m => m.EstatisticasPagina)
  },
  {
    path: 'entrar',
    title: 'Entrar · Filmoteca',
    loadComponent: () => import('./paginas/entrar/entrar').then(m => m.EntrarPagina)
  },
  { path: '**', redirectTo: 'filmes' }
];
