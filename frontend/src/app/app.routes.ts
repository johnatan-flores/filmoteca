import { Routes } from '@angular/router';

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
    loadComponent: () => import('./paginas/em-construcao').then(m => m.EmConstrucao),
    data: { titulo: 'Detalhes do filme' }
  },
  {
    path: 'adicionar',
    title: 'Adicionar filme · Filmoteca',
    loadComponent: () => import('./paginas/em-construcao').then(m => m.EmConstrucao),
    data: { titulo: 'Adicionar filme' }
  },
  {
    path: 'estatisticas',
    title: 'Estatísticas · Filmoteca',
    loadComponent: () => import('./paginas/em-construcao').then(m => m.EmConstrucao),
    data: { titulo: 'Estatísticas' }
  },
  { path: '**', redirectTo: 'filmes' }
];
