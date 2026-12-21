import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { debounceTime, switchMap } from 'rxjs';
import { AssinaturasService } from '../../core/services/assinaturas.service';
import { PublicoService } from '../../core/services/painel-publico.service';
import { SpacesService, estimarValorLocal } from '../../core/services/spaces.service';
import { EstatisticasPublicas, PlanosResposta } from '../../shared/models/api.models';
import { Espaco } from '../../shared/models/espaco.model';
import { CarrosselComponent, CarrosselSlide } from '../../shared/components/carrossel/carrossel';
import { EspacoCardComponent } from '../../shared/components/espaco-card/espaco-card';
import { formatarMoeda, formatarValorMensal } from '../../shared/utils/format.util';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [RouterLink, CarrosselComponent, EspacoCardComponent],
  templateUrl: './home.html',
  styleUrl: './home.css'
})
export class HomeComponent {
  private readonly spaces = inject(SpacesService);
  private readonly publico = inject(PublicoService);
  private readonly assinaturas = inject(AssinaturasService);

  protected readonly destaques = signal<Espaco[]>([]);
  protected readonly carregando = signal(true);
  protected readonly erro = signal(false);
  protected readonly stats = signal<EstatisticasPublicas | null>(null);
  protected readonly planos = signal<PlanosResposta | null>(null);

  // Simulador do hero: estimativa instantânea; o valor oficial vem da API (debounce de 300 ms).
  protected readonly area = signal(18);
  protected readonly fluxo = signal(1240);
  private readonly valorApi = signal<number | null>(null);
  protected readonly valor = computed(() => this.valorApi() ?? estimarValorLocal(this.area(), this.fluxo()));

  protected readonly slides = computed<CarrosselSlide[]>(() =>
    this.destaques()
      .filter((e) => !!e.imagemUrl)
      .map((e) => ({ src: e.imagemUrl!, alt: `Foto do espaço: ${e.titulo}`, titulo: e.titulo, legenda: e.local }))
  );

  protected readonly pro = computed(() => this.planos()?.planos.find((p) => p.codigo === 'Pro') ?? null);
  protected readonly free = computed(() => this.planos()?.planos.find((p) => p.codigo === 'Free') ?? null);

  protected readonly formatarMoeda = formatarMoeda;
  protected readonly formatarValorMensal = formatarValorMensal;

  constructor() {
    this.spaces.destaques(6).subscribe({
      next: (lista) => {
        this.destaques.set(lista);
        this.carregando.set(false);
      },
      error: () => {
        this.erro.set(true);
        this.carregando.set(false);
      }
    });
    this.publico.estatisticas().subscribe({ next: (s) => this.stats.set(s), error: () => this.stats.set(null) });
    this.assinaturas.planos().subscribe({ next: (p) => this.planos.set(p), error: () => this.planos.set(null) });

    toObservable(computed(() => [this.area(), this.fluxo()] as const))
      .pipe(
        debounceTime(300),
        switchMap(([a, f]) => this.spaces.sugerirValor(a, f)),
        takeUntilDestroyed()
      )
      .subscribe((v) => this.valorApi.set(v));
  }

  protected definirArea(evento: Event): void {
    this.valorApi.set(null);
    this.area.set(this.limitar(evento, 1, 10_000));
  }

  protected definirFluxo(evento: Event): void {
    this.valorApi.set(null);
    this.fluxo.set(this.limitar(evento, 0, 1_000_000));
  }

  private limitar(evento: Event, min: number, max: number): number {
    const n = Number((evento.target as HTMLInputElement).value);
    return Number.isFinite(n) ? Math.min(Math.max(n, min), max) : min;
  }

  protected recarregar(): void {
    this.erro.set(false);
    this.carregando.set(true);
    this.spaces.destaques(6).subscribe({
      next: (l) => { this.destaques.set(l); this.carregando.set(false); },
      error: () => { this.erro.set(true); this.carregando.set(false); }
    });
  }
}
