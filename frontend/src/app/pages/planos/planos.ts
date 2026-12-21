import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';
import { AssinaturasService } from '../../core/services/assinaturas.service';
import { AuthService } from '../../core/services/auth.service';
import { PeriodoCobranca, PlanoInfo, PlanosResposta } from '../../shared/models/api.models';
import { lerErro } from '../../shared/utils/erro.util';
import { formatarData, formatarMoeda } from '../../shared/utils/format.util';

@Component({
  selector: 'app-planos',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './planos.html',
  styleUrl: './planos.css'
})
export class PlanosComponent {
  private readonly assinaturas = inject(AssinaturasService);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);

  protected readonly dados = signal<PlanosResposta | null>(null);
  protected readonly carregando = signal(true);
  protected readonly erro = signal(false);
  protected readonly periodo = signal<PeriodoCobranca>('Anual');
  protected readonly processando = signal(false);
  protected readonly mensagem = signal<{ tipo: 'ok' | 'erro'; texto: string } | null>(null);

  protected readonly precosAvulso = computed(() =>
    Object.entries(this.dados()?.precoDestaqueAvulso ?? {}).map(([dias, valor]) => ({ dias: Number(dias), valor }))
  );
  protected readonly menorAvulso = computed(() => Math.min(...this.precosAvulso().map((p) => p.valor)));

  protected readonly formatarMoeda = formatarMoeda;
  protected readonly formatarData = formatarData;

  constructor() {
    this.carregar();
  }

  protected carregar(): void {
    this.carregando.set(true);
    this.erro.set(false);
    this.assinaturas.planos().subscribe({
      next: (d) => { this.dados.set(d); this.carregando.set(false); },
      error: () => { this.erro.set(true); this.carregando.set(false); }
    });
  }

  protected precoMensal(p: PlanoInfo): number {
    return this.periodo() === 'Anual' ? p.precoAnualEquivalenteMensal : p.precoMensal;
  }

  protected beneficios(p: PlanoInfo): string[] {
    const lista = [
      p.limiteEspacos === null ? 'Espaços ilimitados' : `${p.limiteEspacos} espaço ativo`,
      `Taxa de ${p.taxaPercentual}% por reserva fechada`
    ];
    lista.push(
      p.destaqueIncluso
        ? `Destaque incluso, até ${p.limiteDestaques} espaços ao mesmo tempo`
        : `${p.limiteDestaques} destaque por vez, comprado à parte`
    );
    if (p.seloVerificado) lista.push('Selo de proprietário verificado');
    lista.push(p.destaqueIncluso ? 'Prioridade na ordem dos destaques' : 'Painel com faturamento e reservas');
    return lista;
  }

  protected assinar(): void {
    if (!this.auth.isAuthenticated()) {
      this.router.navigate(['/registro'], { queryParams: { redirect: '/planos' } });
      return;
    }
    this.processando.set(true);
    this.mensagem.set(null);
    this.assinaturas
      .upgrade(this.periodo())
      .pipe(switchMap(() => this.auth.atualizarPerfil()))
      .subscribe({
        next: () => {
          this.processando.set(false);
          this.mensagem.set({ tipo: 'ok', texto: 'Plano Pro ativado. Você já pode anunciar quantos espaços quiser.' });
        },
        error: (e) => {
          this.processando.set(false);
          this.mensagem.set({ tipo: 'erro', texto: lerErro(e).mensagem });
        }
      });
  }
}
