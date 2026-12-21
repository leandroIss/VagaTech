export type Disponibilidade = 'disponivel' | 'poucos-dias' | 'ocupado';

export type TipoEspaco =
  | 'Corredor'
  | 'Hall'
  | 'PracaDeCirculacao'
  | 'Quiosque'
  | 'SalaComercial'
  | 'Coworking';

/** Espaço como a API devolve (listagem, destaques e detalhe). */
export interface Espaco {
  id: string;
  titulo: string;
  local: string;
  cidade: string;
  uf: string;
  tipo: TipoEspaco;
  areaM2: number;
  fluxoDiario: number;
  valorMensal: number;
  imagemUrl: string | null;
  isDestaque: boolean;
  seloVerificado: boolean;
  disponibilidade: Disponibilidade;
  disponivelAPartirDe: string | null; // yyyy-MM-dd
}

export interface PeriodoOcupado {
  inicio: string;
  fim: string;
}

export interface EspacoDetalhe {
  espaco: Espaco;
  proprietarioNome: string;
  periodosOcupados: PeriodoOcupado[];
  mesesMinimo: number;
  mesesMaximo: number;
}

export interface MeuEspaco {
  espaco: Espaco;
  reservasPendentes: number;
  destaqueAte: string | null;
}

export interface EspacoRequest {
  titulo: string;
  local: string;
  cidade: string;
  uf: string;
  tipo: TipoEspaco;
  areaM2: number;
  fluxoDiario: number;
  valorMensal: number;
  imagemUrl: string | null;
}

export interface FiltroEspacos {
  busca?: string;
  cidade?: string;
  tipo?: TipoEspaco | '';
  valorMax?: number | null;
  apenasDestaques?: boolean;
  pagina?: number;
  tamanho?: number;
}
