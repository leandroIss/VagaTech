import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { PublicoService } from '../../core/services/painel-publico.service';
import { lerErro } from '../../shared/utils/erro.util';

@Component({
  selector: 'app-contato',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './contato.html',
  styleUrl: './contato.css'
})
export class ContatoComponent {
  private readonly fb = inject(FormBuilder);
  private readonly publico = inject(PublicoService);

  protected readonly erroEnvio = signal<string | null>(null);

  protected readonly enviando = signal(false);
  protected readonly enviado = signal(false);

  protected readonly form = this.fb.group({
    nome: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
    perfil: ['empreendedor', [Validators.required]],
    mensagem: ['', [Validators.required, Validators.minLength(10)]]
  });

  campoInvalido(nome: 'nome' | 'email' | 'mensagem'): boolean {
    const campo = this.form.controls[nome];
    return campo.invalid && (campo.dirty || campo.touched);
  }

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.enviando.set(true);
    this.erroEnvio.set(null);
    const v = this.form.getRawValue();
    this.publico.enviarContato(v.nome ?? '', v.email ?? '', v.perfil ?? '', v.mensagem ?? '').subscribe({
      next: () => {
        this.enviando.set(false);
        this.enviado.set(true);
        this.form.reset({ perfil: 'empreendedor' });
      },
      error: (e) => {
        this.enviando.set(false);
        this.erroEnvio.set(lerErro(e).mensagem);
      }
    });
  }
}
