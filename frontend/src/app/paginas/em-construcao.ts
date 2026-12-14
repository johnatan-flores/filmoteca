import { Component, input } from '@angular/core';

// Provisória: substituída nas partes 5B, 5C e 5D
@Component({
  selector: 'app-em-construcao',
  template: `
    <h1>{{ titulo() }}</h1>
    <p class="info">Em construção: esta página chega nas próximas partes da etapa 5.</p>
  `
})
export class EmConstrucao {
  readonly titulo = input(''); // vem do "data" da rota
}
