import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, of } from 'rxjs';
import { AssinaturasService } from '../../core/services/assinaturas.service';
import { AuthService } from '../../core/services/auth.service';
import { PainelService } from '../../core/services/painel-publico.service';
import { ReservasService } from '../../core/services/reservas.service';
import { SpacesService } from '../../core/services/spaces.service';
import { PainelResumo, PlanosResposta, Reserva } from '../../shared/models/api.models';
import { MeuEspaco } from '../../shared/models/espaco.model';
import { lerErro } from '../../shared/utils/erro.util';
import {
  formatarArea, formatarData, formatarMoeda, formatarValorMensal, labelDisponibilidade, labelTipo
} from '../../shared/utils/format.util';

type Dias = 7 | 15 | 30;

@Component({
  selector: 'app-painel',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './painel.html',
  styleUrl: './painel.css'
})
export class PainelComponent {
  protected readonly auth = inject(AuthService);
  private readonly painelSvc = inject(PainelService);
  private readonly spaces = inject(SpacesService);
  private readonly reservasSvc = inject(ReservasService);
  private readonly assinaturas = inject(AssinaturasService);

  protected readonly carregando = signal(true);
  protected readonly falhou = signal(false);
  protected readonly resumo = signal<PainelResumo | null>(null);
  protected readonly meus = signal<MeuEspaco[]>([]);
  protected readonly recebidas = signal<Reserva[]>([]);
  protected readonly minhas = signal<Reserva[]>([]);
  protected readonly planos = signal<PlanosResposta | null>(null);
  protected readonly mensagem = signal<{ tipo: 'ok' | 'erro'; texto: string } | null>(null);
  protected readonly ocupado = signal<string | null>(null);
  private readonly diasEscolhidos = signal<Record<string, Dias>>({});

  protected readonly ehPro = computed(() => this.resumo()?.plano.plano === 'Pro');
  protected readonly pendentes = computed(() => this.recebidas().filter((r) => r.status === 'Pendente'));
  protected readonly usoPlano = computed(() => {
    const p = this.resumo()?.plano;
    return p && p.limiteEspacos ? Math.min(100, (p.espacosAtivos / p.limiteEspacos) * 100) : 0;
  });

  protected readonly formatarMoeda = formatarMoeda;
  protected readonly formatarData = formatarData;
  protected readonly formatarArea = formatarArea;
  protected readonly formatarValorMensal = formatarValorMensal;
  protected readonly labelDisponibilidade = labelDisponibilidade;
  protected readonly labelTipo = labelTipo;

  constructor() {
    this.carregar();
  }

  protected carregar(): void {
    this.carregando.set(true);
    forkJoin({
      resumo: this.painelSvc.resumo().pipe(catchError(() => of(null))),
      meus: this.spaces.meus().pipe(catchError(() => of(null))),
      recebidas: this.reservasSvc.recebidas().pipe(catchError(() => of(null))),
      minhas: this.reservasSvc.minhas().pipe(catchError(() => of(null))),
      planos: this.assinaturas.planos().pipe(catchError(() => of(null)))
    }).subscribe((r) => {
      this.falhou.set(!r.resumo && !r.meus);
      this.resumo.set(r.resumo);
      this.meus.set(r.meus ?? []);
      this.recebidas.set(r.recebidas?.itens ?? []);
      this.minhas.set(r.minhas?.itens ?? []);
      this.planos.set(r.planos);
      this.carregando.set(false);
    });
    this.auth.atualizarPerfil().subscribe({ error: () => undefined });
  }

  // ---------- reservas
  protected confirmar(r: Reserva): void {
    this.executar(`conf-${r.id}`, this.reservasSvc.confirmar(r.id), 'Reserva confirmada.');
  }

  protected recusar(r: Reserva): void {
    if (!confirm(`Recusar o pedido de ${r.locatarioNome ?? 'reserva'} para "${r.espacoTitulo}"?`)) return;
    this.executar(`rec-${r.id}`, this.reservasSvc.recusar(r.id), 'Reserva recusada.');
  }

  protected cancelar(r: Reserva): void {
    if (!confirm(`Cancelar a reserva de "${r.espacoTitulo}"?`)) return;
    this.executar(`can-${r.id}`, this.reservasSvc.cancelar(r.id), 'Reserva cancelada.');
  }

  protected statusReserva(r: Reserva): string {
    if (r.status === 'Pendente') return 'Aguardando confirmação';
    if (r.status === 'Confirmada') return r.concluida ? 'Concluída' : 'Confirmada';
    return r.status === 'Recusada' ? 'Recusada' : 'Cancelada';
  }

  protected podeCancelar(r: Reserva): boolean {
    return r.status === 'Pendente' || (r.status === 'Confirmada' && !r.concluida && r.dataInicio > new Date().toISOString().slice(0, 10));
  }

  // ---------- espaços
  protected dias(m: MeuEspaco): Dias {
    return this.diasEscolhidos()[m.espaco.id] ?? (this.ehPro() ? 30 : 7);
  }

  protected escolherDias(m: MeuEspaco, evento: Event): void {
    const valor = Number((evento.target as HTMLSelectElement).value) as Dias;
    this.diasEscolhidos.update((d) => ({ ...d, [m.espaco.id]: valor }));
  }

  protected precoDestaque(m: MeuEspaco): number {
    return this.planos()?.precoDestaqueAvulso[String(this.dias(m))] ?? 0;
  }

  protected destacar(m: MeuEspaco): void {
    this.executar(`dest-${m.espaco.id}`, this.spaces.destacar(m.espaco.id, this.dias(m)), 'Espaço em destaque.');
  }

  protected removerDestaque(m: MeuEspaco): void {
    this.executar(`rdest-${m.espaco.id}`, this.spaces.removerDestaque(m.espaco.id), 'Destaque removido.');
  }

  protected excluir(m: MeuEspaco): void {
    if (!confirm(`Apagar o anúncio "${m.espaco.titulo}"? O histórico financeiro é mantido.`)) return;
    this.executar(`del-${m.espaco.id}`, this.spaces.excluir(m.espaco.id), 'Anúncio apagado.');
  }

  protected cancelarPlano(): void {
    if (!confirm('Cancelar a renovação do Pro? Você mantém os benefícios até o fim do período já pago.')) return;
    this.executar('plano', this.assinaturas.cancelar(), 'Renovação cancelada. O Pro continua até o fim do período pago.');
  }

  private executar(chave: string, chamada: import('rxjs').Observable<unknown>, sucesso: string): void {
    this.ocupado.set(chave);
    this.mensagem.set(null);
    chamada.subscribe({
      next: () => {
        this.ocupado.set(null);
        this.mensagem.set({ tipo: 'ok', texto: sucesso });
        this.carregar();
      },
      error: (e) => {
        this.ocupado.set(null);
        this.mensagem.set({ tipo: 'erro', texto: lerErro(e).mensagem });
      }
    });
  }
}
