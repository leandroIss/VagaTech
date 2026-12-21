export type Plano = 'Free' | 'Pro';
export type StatusReserva = 'Pendente' | 'Confirmada' | 'Recusada' | 'Cancelada';
export type PeriodoCobranca = 'Mensal' | 'Anual';

export interface Usuario {
  id: string;
  nome: string;
  email: string;
  plano: Plano;
  planoExpiraEm: string | null;
  perfil: 'Usuario' | 'Admin';
}

export interface AuthResponse {
  token: string;
  expiraEm: string;
  usuario: Usuario;
}

export interface Paginado<T> {
  itens: T[];
  pagina: number;
  tamanho: number;
  total: number;
}

export interface Reserva {
  id: string;
  espacoId: string;
  espacoTitulo: string;
  dataInicio: string;
  dataFim: string;
  meses: number;
  valorBruto: number;
  taxaPercentual: number;
  valorTaxa: number;
  valorLiquido: number;
  status: StatusReserva;
  concluida: boolean;
  locatarioNome: string | null;
  criadaEm: string;
}

export interface DestaqueResposta {
  destaqueAte: string;
  origem: 'IncluidoNoPro' | 'Avulso';
  valorCobrado: number;
}

export interface PlanoInfo {
  codigo: Plano;
  nome: string;
  precoMensal: number;
  precoAnualTotal: number;
  precoAnualEquivalenteMensal: number;
  limiteEspacos: number | null;
  limiteDestaques: number;
  taxaPercentual: number;
  destaqueIncluso: boolean;
  seloVerificado: boolean;
  maisPopular: boolean;
}

export interface PlanosResposta {
  planos: PlanoInfo[];
  precoDestaqueAvulso: Record<string, number>;
  mesesMinimo: number;
  mesesMaximo: number;
  descontoAnualPercentual: number;
}

export interface Assinatura {
  id: string;
  plano: Plano;
  status: string;
  periodo: PeriodoCobranca;
  valorMensal: number;
  valorCobrado: number;
  inicioEm: string;
  fimEm: string | null;
}

export interface PainelResumo {
  plano: { plano: Plano; expiraEm: string | null; espacosAtivos: number; limiteEspacos: number | null; taxaPercentual: number };
  faturamentoBruto: number;
  taxasDescontadas: number;
  faturamentoLiquido: number;
  reservasAtivas: number;
  reservasPendentes: number;
  espacosDestacados: number;
  gastoComDestaques: number;
}

export interface EstatisticasPublicas {
  espacosAtivos: number;
  cidades: number;
  fluxoTotalDiario: number;
  reservasConfirmadas: number;
}
