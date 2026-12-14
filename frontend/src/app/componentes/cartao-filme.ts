import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Filme, posterUrl } from '../core/modelos';
import { Estrelas } from './estrelas';

@Component({
  selector: 'app-cartao-filme',
  imports: [RouterLink, Estrelas],
  template: `
    <a class="cartao" [routerLink]="['/filmes', filme().id]">
      <div class="poster">
        @if (poster(); as url) {
          <img [src]="url" [alt]="'Pôster de ' + filme().titulo" loading="lazy" />
        } @else {
          <div class="sem-poster">🎬</div>
        }
        <span class="selo" [class.assistido]="assistido()">
          {{ assistido() ? 'Assistido' : 'Quero assistir' }}
        </span>
      </div>
      <div class="info">
        <h3 [title]="filme().titulo">{{ filme().titulo }}</h3>
        <p class="meta">{{ filme().ano ?? '—' }} · {{ generos() }}</p>
        @if (assistido()) {
          <app-estrelas [nota]="filme().nota" />
        }
      </div>
    </a>
  `,
  styles: `
    :host { display: block; }
    .cartao { display: flex; flex-direction: column; height: 100%; text-decoration: none;
              background: var(--superficie); border: 1px solid var(--borda);
              border-radius: var(--raio); overflow: hidden; transition: transform .15s, border-color .15s; }
    .cartao:hover { transform: translateY(-3px); border-color: var(--destaque); }
    .poster { position: relative; aspect-ratio: 2 / 3; background: var(--superficie-2); }
    .poster img { width: 100%; height: 100%; object-fit: cover; display: block; }
    .sem-poster { display: grid; place-items: center; height: 100%; font-size: 3rem; opacity: .4; }
    .selo { position: absolute; top: .5rem; left: .5rem; font-size: .7rem; font-weight: 700;
            padding: .2rem .55rem; border-radius: 999px; background: #000b; }
    .selo.assistido { background: var(--ok); color: #04120a; }
    .info { padding: .75rem; display: flex; flex-direction: column; gap: .3rem; }
    h3 { margin: 0; font-size: .95rem; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
    .meta { margin: 0; font-size: .8rem; color: var(--texto-suave);
            white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
  `
})
export class CartaoFilme {
  readonly filme = input.required<Filme>();

  readonly poster = computed(() => posterUrl(this.filme().posterPath));
  readonly assistido = computed(() => this.filme().status === 'Assistido');
  readonly generos = computed(() => this.filme().generos.slice(0, 2).join(', ') || 'Sem gênero');
}
