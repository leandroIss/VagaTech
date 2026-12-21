import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SpacesService } from '../../core/services/spaces.service';
import { Disponibilidade, Espaco, TipoEspaco } from '../../shared/models/espaco.model';
import { EspacoCardComponent } from '../../shared/components/espaco-card/espaco-card';
import { TIPO_LABEL } from '../../shared/utils/format.util';

type FiltroDisponibilidade = Disponibilidade | 'todos';

@Component({
  selector: 'app-espacos',
  standalone: true,
  imports: [RouterLink, EspacoCardComponent],
  templateUrl: './espacos.html',
  styleUrl: './espacos.css'
})
export class EspacosComponent {
  private readonly spaces = inject(SpacesService);

  protected readonly tipos = Object.entries(TIPO_LABEL) as [TipoEspaco, string][];
  protected readonly itens = signal<Espaco[]>([]);
  protected readonly total = signal(0);
  protected readonly pagina = signal(1);
  protected readonly carregando = signal(true);
  protected readonly erro = signal(false);

  protected readonly busca = signal('');
  protected readonly tipo = signal<TipoEspaco | ''>('');
  protected readonly valorMax = signal<number | null>(null);
  protected readonly disponibilidade = signal<FiltroDisponibilidade>('todos');

  /** A disponibilidade é derivada das reservas, então este filtro age sobre os itens já carregados. */
  protected readonly visiveis = computed(() => {
    const filtro = this.disponibilidade();
    return filtro === 'todos' ? this.itens() : this.itens().filter((e) => e.disponibilidade === filtro);
  });
  protected readonly temMais = computed(() => this.itens().length < this.total());

  private temporizador?: ReturnType<typeof setTimeout>;

  constructor() {
    this.carregar(true);
  }

  protected aoDigitarBusca(evento: Event): void {
    this.busca.set((evento.target as HTMLInputElement).value);
    clearTimeout(this.temporizador);
    this.temporizador = setTimeout(() => this.carregar(true), 350);
  }

  protected aoMudarTipo(evento: Event): void {
    this.tipo.set((evento.target as HTMLSelectElement).value as TipoEspaco | '');
    this.carregar(true);
  }

  protected aoMudarValor(evento: Event): void {
    const v = (evento.target as HTMLSelectElement).value;
    this.valorMax.set(v ? Number(v) : null);
    this.carregar(true);
  }

  protected definirDisponibilidade(valor: FiltroDisponibilidade): void {
    this.disponibilidade.set(valor);
  }

  protected limpar(): void {
    this.busca.set('');
    this.tipo.set('');
    this.valorMax.set(null);
    this.disponibilidade.set('todos');
    this.carregar(true);
  }

  protected carregarMais(): void {
    this.pagina.update((p) => p + 1);
    this.carregar(false);
  }

  protected carregar(reiniciar: boolean): void {
    if (reiniciar) this.pagina.set(1);
    this.carregando.set(true);
    this.erro.set(false);
    this.spaces
      .listar({ busca: this.busca().trim(), tipo: this.tipo(), valorMax: this.valorMax(), pagina: this.pagina(), tamanho: 12 })
      .subscribe({
        next: (r) => {
          this.itens.update((atual) => (reiniciar ? r.itens : [...atual, ...r.itens]));
          this.total.set(r.total);
          this.carregando.set(false);
        },
        error: () => {
          this.erro.set(true);
          this.carregando.set(false);
        }
      });
  }

  protected temFiltro(): boolean {
    return !!(this.busca() || this.tipo() || this.valorMax() || this.disponibilidade() !== 'todos');
  }
}
