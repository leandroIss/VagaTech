import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { combineLatest, debounceTime, startWith, switchMap } from 'rxjs';
import { SpacesService } from '../../core/services/spaces.service';
import { TipoEspaco } from '../../shared/models/espaco.model';
import { ErroApi, lerErro } from '../../shared/utils/erro.util';
import { TIPO_LABEL, formatarValorMensal } from '../../shared/utils/format.util';

@Component({
  selector: 'app-anunciar-espaco',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './anunciar-espaco.html',
  styleUrl: './anunciar-espaco.css'
})
export class AnunciarEspacoComponent {
  private readonly fb = inject(FormBuilder);
  private readonly spaces = inject(SpacesService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly tipos = Object.entries(TIPO_LABEL) as [TipoEspaco, string][];
  protected readonly formatarValorMensal = formatarValorMensal;

  protected readonly enviando = signal(false);
  protected readonly erro = signal<ErroApi | null>(null);
  protected readonly valorSugerido = signal<number | null>(null);
  private valorEditado = false;

  protected readonly form = this.fb.nonNullable.group({
    titulo: ['', [Validators.required, Validators.minLength(4), Validators.maxLength(120)]],
    local: ['', [Validators.required, Validators.minLength(4), Validators.maxLength(200)]],
    cidade: ['', [Validators.required, Validators.maxLength(80)]],
    uf: ['', [Validators.required, Validators.pattern(/^[A-Za-z]{2}$/)]],
    tipo: ['Corredor' as TipoEspaco],
    areaM2: [18, [Validators.required, Validators.min(1), Validators.max(10000)]],
    fluxoDiario: [1000, [Validators.required, Validators.min(0), Validators.max(1000000)]],
    imagemUrl: ['', [Validators.pattern(/^$|^https:\/\/.+/)]],
    valorMensal: [0, [Validators.required, Validators.min(1)]]
  });

  constructor() {
    const c = this.form.controls;
    combineLatest([c.areaM2.valueChanges.pipe(startWith(c.areaM2.value)), c.fluxoDiario.valueChanges.pipe(startWith(c.fluxoDiario.value))])
      .pipe(
        debounceTime(300),
        switchMap(([area, fluxo]) => this.spaces.sugerirValor(Number(area) || 1, Number(fluxo) || 0)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((valor) => {
        this.valorSugerido.set(valor);
        if (!this.valorEditado) c.valorMensal.setValue(valor);
      });
  }

  protected campoInvalido(nome: keyof typeof this.form.controls): boolean {
    const campo = this.form.controls[nome];
    return campo.invalid && (campo.dirty || campo.touched);
  }

  protected aoEditarValor(): void {
    this.valorEditado = true;
  }

  protected usarSugestao(): void {
    const v = this.valorSugerido();
    if (v === null) return;
    this.valorEditado = false;
    this.form.controls.valorMensal.setValue(v);
  }

  protected onSubmit(): void {
    this.erro.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.enviando.set(true);
    const v = this.form.getRawValue();
    this.spaces
      .criar({ ...v, uf: v.uf.toUpperCase(), imagemUrl: v.imagemUrl.trim() || null })
      .subscribe({
        next: () => this.router.navigate(['/painel']),
        error: (e) => {
          this.erro.set(lerErro(e));
          this.enviando.set(false);
        }
      });
  }
}
