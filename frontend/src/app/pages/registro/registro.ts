import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { lerErro } from '../../shared/utils/erro.util';
import { destinoSeguro } from '../login/login';

function senhasIguais(grupo: AbstractControl): ValidationErrors | null {
  return grupo.get('senha')?.value === grupo.get('confirmar')?.value ? null : { senhasDiferentes: true };
}

@Component({
  selector: 'app-registro',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './registro.html',
  styleUrl: '../login/login.css'
})
export class RegistroComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly enviando = signal(false);
  protected readonly mostrarSenha = signal(false);
  protected readonly erro = signal<string | null>(null);
  protected readonly redirect = this.route.snapshot.queryParamMap.get('redirect');

  protected readonly form = this.fb.nonNullable.group(
    {
      nome: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
      email: ['', [Validators.required, Validators.email]],
      senha: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(72)]],
      confirmar: ['', [Validators.required]],
      termos: [false, [Validators.requiredTrue]]
    },
    { validators: senhasIguais }
  );

  protected invalido(nome: 'nome' | 'email' | 'senha' | 'confirmar' | 'termos'): boolean {
    const c = this.form.controls[nome];
    return c.invalid && (c.dirty || c.touched);
  }

  protected toggleMostrarSenha(): void {
    this.mostrarSenha.update((v) => !v);
  }

  protected onSubmit(): void {
    this.erro.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.enviando.set(true);
    const v = this.form.getRawValue();
    this.auth.registrar(v.nome, v.email, v.senha, v.termos).subscribe({
      next: () => this.router.navigateByUrl(destinoSeguro(this.redirect, '/painel/anunciar')),
      error: (e) => {
        this.erro.set(lerErro(e).mensagem);
        this.enviando.set(false);
      }
    });
  }
}
