import { Espaco, TipoEspaco } from '../models/espaco.model';

export function formatarFluxo(fluxoDiario: number): string {
  return `${fluxoDiario.toLocaleString('pt-BR')} pessoas/dia`;
}

export function formatarArea(area: number): string {
  return `${area.toLocaleString('pt-BR')} m²`;
}

export function formatarMoeda(valor: number): string {
  return valor.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
}

export function formatarValorMensal(valor: number): string {
  return `${formatarMoeda(valor)}/mês`;
}

/** Converte "2027-03-21" em "21/03/2027" sem passar por Date (evita erro de fuso). */
export function formatarData(iso: string | null | undefined): string {
  if (!iso) return '';
  const [ano, mes, dia] = iso.slice(0, 10).split('-');
  return `${dia}/${mes}/${ano}`;
}

export const TIPO_LABEL: Record<TipoEspaco, string> = {
  Corredor: 'Corredor',
  Hall: 'Hall de entrada',
  PracaDeCirculacao: 'Praça de circulação',
  Quiosque: 'Quiosque',
  SalaComercial: 'Sala comercial',
  Coworking: 'Coworking'
};

export function labelTipo(tipo: TipoEspaco): string {
  return TIPO_LABEL[tipo] ?? tipo;
}

/** "yyyy-MM-dd" de hoje no fuso local do navegador. */
export function hojeIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

export function diasEntre(deIso: string, ateIso: string): number {
  const [a1, m1, d1] = deIso.split('-').map(Number);
  const [a2, m2, d2] = ateIso.split('-').map(Number);
  return Math.round((Date.UTC(a2, m2 - 1, d2) - Date.UTC(a1, m1 - 1, d1)) / 86_400_000);
}

/** Texto de disponibilidade calculado pela API (antes era "Vago em 12 dias" fixo). */
export function labelDisponibilidade(e: Pick<Espaco, 'disponibilidade' | 'disponivelAPartirDe'>): string {
  switch (e.disponibilidade) {
    case 'disponivel':
      return 'Disponível agora';
    case 'poucos-dias': {
      const dias = e.disponivelAPartirDe ? Math.max(diasEntre(hojeIso(), e.disponivelAPartirDe), 0) : 0;
      return dias <= 1 ? 'Vaga amanhã' : `Vago em ${dias} dias`;
    }
    default:
      return e.disponivelAPartirDe ? `Livre a partir de ${formatarData(e.disponivelAPartirDe)}` : 'Ocupado';
  }
}

/** Soma de meses a uma data "yyyy-MM-dd" menos um dia (último dia do contrato). */
export function fimDoContrato(inicioIso: string, meses: number): string {
  const [a, m, d] = inicioIso.split('-').map(Number);
  const fim = new Date(a, m - 1 + meses, d - 1);
  return `${fim.getFullYear()}-${String(fim.getMonth() + 1).padStart(2, '0')}-${String(fim.getDate()).padStart(2, '0')}`;
}
