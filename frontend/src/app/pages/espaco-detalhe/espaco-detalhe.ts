import { Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { ReservasService } from '../../core/services/reservas.service';
import { SpacesService } from '../../core/services/spaces.service';
import { Reserva } from '../../shared/models/api.models';
import { EspacoDetalhe } from '../../shared/models/espaco.model';
import { lerErro } from '../../shared/utils/erro.util';
import {
  fimDoContrato, formatarArea, formatarData, formatarFluxo, formatarMoeda,
  formatarValorMensal, hojeIso, labelDisponibilidade, labelTipo
} from '../../shared/utils/format.util';

@Component({
  selector: 'app-espaco-detalhe',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './espaco-detalhe.html',
  styleUrl: './espaco-detalhe.css'
})
export class EspacoDetalheComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly spaces = inject(SpacesService);
  private readonly reservasSvc = inject(ReservasService);
  protected readonly auth = inject(AuthService);

  private readonly id = this.route.snapshot.paramMap.get('id') ?? '';
  protected readonly detalhe = signal<EspacoDetalhe | null>(null);
  protected readonly carregando = signal(true);
  protected readonly naoEncontrado = signal(false);
  protected readonly erroCarga = signal(false);

  protected readonly hoje = hojeIso();
  protected readonly inicio = signal(hojeIso());
  protected readonly meses = signal(2);
  protected readonly reservando = signal(false);
  protected readonly erroReserva = signal<string | null>(null);
  protected readonly reservaFeita = signal<Reserva | null>(null);

  protected readonly opcoesMeses = computed(() => {
    const d = this.detalhe();
    if (!d) return [];
    return Array.from({ length: d.mesesMaximo - d.mesesMinimo + 1 }, (_, i) => d.mesesMinimo + i);
  });
  protected readonly fim = computed(() => (this.inicio() ? fimDoContrato(this.inicio(), this.meses()) : ''));
  protected readonly total = computed(() => (this.detalhe()?.espaco.valorMensal ?? 0) * this.meses());

  /** Aviso antecipado; quem decide de verdade é o servidor (e a constraint do banco). */
  protected readonly conflito = computed(() => {
    const d = this.detalhe();
    const i = this.inicio();
    if (!d || !i) return false;
    const f = this.fim();
    return d.periodosOcupados.some((p) => p.inicio <= f && p.fim >= i);
  });
  protected readonly dataInvalida = computed(() => !this.inicio() || this.inicio() < this.hoje);

  protected readonly formatarArea = formatarArea;
  protected readonly formatarData = formatarData;
  protected readonly formatarFluxo = formatarFluxo;
  protected readonly formatarMoeda = formatarMoeda;
  protected readonly formatarValorMensal = formatarValorMensal;
  protected readonly labelDisponibilidade = labelDisponibilidade;
  protected readonly labelTipo = labelTipo;

  constructor() {
    this.spaces.obter(this.id).subscribe({
      next: (d) => {
        this.detalhe.set(d);
        this.meses.set(d.mesesMinimo);
        const livre = d.espaco.disponivelAPartirDe;
        if (d.espaco.disponibilidade !== 'disponivel' && livre) this.inicio.set(livre);
        this.carregando.set(false);
      },
      error: (e) => {
        this.naoEncontrado.set(lerErro(e).status === 404);
        this.erroCarga.set(lerErro(e).status !== 404);
        this.carregando.set(false);
      }
    });
  }

  protected aoMudarInicio(e: Event): void {
    this.inicio.set((e.target as HTMLInputElement).value);
    this.erroReserva.set(null);
  }

  protected aoMudarMeses(e: Event): void {
    this.meses.set(Number((e.target as HTMLSelectElement).value));
    this.erroReserva.set(null);
  }

  protected imagem(): string {
    return this.detalhe()?.espaco.imagemUrl || 'images/placeholder-espaco.svg';
  }

  protected reservar(): void {
    if (!this.auth.isAuthenticated()) {
      this.router.navigate(['/login'], { queryParams: { redirect: `/espacos/${this.id}` } });
      return;
    }
    if (this.dataInvalida() || this.conflito()) return;
    this.reservando.set(true);
    this.erroReserva.set(null);
    this.reservasSvc.criar(this.id, this.inicio(), this.meses()).subscribe({
      next: (r) => {
        this.reservaFeita.set(r);
        this.reservando.set(false);
        this.spaces.obter(this.id).subscribe((d) => this.detalhe.set(d));
      },
      error: (e) => {
        this.erroReserva.set(lerErro(e).mensagem);
        this.reservando.set(false);
      }
    });
  }
}
