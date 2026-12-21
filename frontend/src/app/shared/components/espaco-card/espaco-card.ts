import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Espaco } from '../../models/espaco.model';
import {
  formatarArea,
  formatarFluxo,
  formatarValorMensal,
  labelDisponibilidade,
  labelTipo
} from '../../utils/format.util';

const IMAGEM_PLACEHOLDER = 'images/placeholder-espaco.svg';

/** Cartão "planta baixa" de um espaço, usado na Home e no catálogo. O título é o link (o cartão todo é clicável). */
@Component({
  selector: 'app-espaco-card',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './espaco-card.html',
  styleUrl: './espaco-card.css'
})
export class EspacoCardComponent {
  readonly espaco = input.required<Espaco>();

  protected readonly formatarFluxo = formatarFluxo;
  protected readonly formatarArea = formatarArea;
  protected readonly formatarValorMensal = formatarValorMensal;
  protected readonly labelDisponibilidade = labelDisponibilidade;
  protected readonly labelTipo = labelTipo;

  protected onImgError(evento: Event): void {
    (evento.target as HTMLImageElement).src = IMAGEM_PLACEHOLDER;
  }

  protected imagem(): string {
    return this.espaco().imagemUrl || IMAGEM_PLACEHOLDER;
  }
}
