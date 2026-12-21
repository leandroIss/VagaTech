import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-termos',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './termos.html',
  styleUrl: './termos.css'
})
export class TermosComponent {
  protected readonly atualizadoEm = '09 de julho de 2026';
}
