import { Component, input, model } from '@angular/core';

@Component({
  selector: 'app-estrelas',
  template: `
    <span class="estrelas" [class.editavel]="editavel()"
          role="img" [attr.aria-label]="(nota() ?? 0) + ' de 5 estrelas'">
      @for (n of [1, 2, 3, 4, 5]; track n) {
        @if (editavel()) {
          <button type="button" [class.cheia]="n <= (nota() ?? 0)"
                  (click)="selecionar(n)" [attr.aria-label]="n + ' estrela(s)'">★</button>
        } @else {
          <span [class.cheia]="n <= (nota() ?? 0)">★</span>
        }
      }
    </span>
  `,
  styles: `
    .estrelas { display: inline-flex; gap: 2px; line-height: 1; }
    span, button { color: var(--borda); font-size: 1.05rem; }
    .cheia { color: var(--estrela); }
    button { background: none; border: 0; padding: 0; cursor: pointer; font-size: 1.8rem;
             transition: transform .1s; }
    button:hover { transform: scale(1.15); }
  `
})
export class Estrelas {
  // model(): permite [(nota)] — o pai lê e o componente altera
  readonly nota = model<number | null>(null);
  readonly editavel = input(false);

  selecionar(n: number): void {
    // Clicar na mesma estrela de novo remove a nota
    this.nota.set(this.nota() === n ? null : n);
  }
}
