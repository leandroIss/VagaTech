import { HttpErrorResponse } from '@angular/common/http';

export interface ErroApi {
  status: number;
  /** Código estável da API (ex.: LIMITE_PLANO_FREE, PERIODO_INDISPONIVEL). */
  codigo: string;
  mensagem: string;
  campos: Record<string, string[]>;
}

/** Traduz qualquer erro HTTP na mensagem que o usuário deve ler. */
export function lerErro(erro: unknown): ErroApi {
  if (erro instanceof HttpErrorResponse) {
    if (erro.status === 0) {
      return {
        status: 0,
        codigo: 'SEM_CONEXAO',
        mensagem: 'Não conseguimos falar com o servidor. Confira sua conexão e tente de novo.',
        campos: {}
      };
    }
    if (erro.status === 429) {
      return { status: 429, codigo: 'MUITAS_TENTATIVAS', mensagem: 'Muitas tentativas seguidas. Aguarde um minuto e tente de novo.', campos: {} };
    }
    const corpo = (erro.error ?? {}) as { codigo?: string; title?: string; errors?: Record<string, string[]> };
    return {
      status: erro.status,
      codigo: corpo.codigo ?? 'ERRO',
      mensagem: corpo.title ?? 'Algo deu errado. Tente novamente.',
      campos: corpo.errors ?? {}
    };
  }
  return { status: -1, codigo: 'ERRO', mensagem: 'Algo deu errado. Tente novamente.', campos: {} };
}
