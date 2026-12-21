import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-privacidade',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './privacidade.html',
  styleUrl: './privacidade.css'
})
export class PrivacidadeComponent {
  protected readonly atualizadoEm = '09 de julho de 2026';
}
