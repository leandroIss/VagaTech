import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { lerErro } from '../../shared/utils/erro.util';

/** Só aceita destinos internos (evita open redirect via ?redirect=). */
export function destinoSeguro(valor: string | null, padrao = '/painel'): string {
  return valor && valor.startsWith('/') && !valor.startsWith('//') ? valor : padrao;
}

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly enviando = signal(false);
  protected readonly mostrarSenha = signal(false);
  protected readonly erroLogin = signal<string | null>(null);
  protected readonly sessaoExpirada = this.route.snapshot.queryParamMap.get('sessao') === 'expirada';
  protected readonly redirect = this.route.snapshot.queryParamMap.get('redirect');

  protected readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    senha: ['', [Validators.required]]
  });

  protected get emailInvalido(): boolean {
    const c = this.form.controls.email;
    return c.invalid && (c.dirty || c.touched);
  }

  protected get senhaInvalida(): boolean {
    const c = this.form.controls.senha;
    return c.invalid && (c.dirty || c.touched);
  }

  protected toggleMostrarSenha(): void {
    this.mostrarSenha.update((v) => !v);
  }

  protected onSubmit(): void {
    this.erroLogin.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.enviando.set(true);
    const { email, senha } = this.form.getRawValue();
    this.auth.login(email, senha).subscribe({
      next: () => this.router.navigateByUrl(destinoSeguro(this.redirect)),
      error: (e) => {
        this.erroLogin.set(lerErro(e).mensagem);
        this.enviando.set(false);
      }
    });
  }
}
