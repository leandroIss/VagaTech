import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of } from 'rxjs';
import { environment } from '../../../environments/environment';
import { DestaqueResposta, Paginado } from '../../shared/models/api.models';
import { Espaco, EspacoDetalhe, EspacoRequest, FiltroEspacos, MeuEspaco } from '../../shared/models/espaco.model';

/**
 * Pré-visualização local do valor sugerido, usada só enquanto a API responde (ou se estiver fora do ar).
 * A regra oficial mora no back-end: GET /api/espacos/sugestao-valor.
 */
export function estimarValorLocal(areaM2: number, fluxoDiario: number): number {
  return Math.round((areaM2 * 75 + fluxoDiario * 0.9) / 10) * 10;
}

@Injectable({ providedIn: 'root' })
export class SpacesService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/espacos`;

  listar(filtro: FiltroEspacos = {}): Observable<Paginado<Espaco>> {
    let params = new HttpParams();
    for (const [chave, valor] of Object.entries(filtro)) {
      if (valor !== undefined && valor !== null && valor !== '') params = params.set(chave, String(valor));
    }
    return this.http.get<Paginado<Espaco>>(this.base, { params });
  }

  destaques(limite = 6): Observable<Espaco[]> {
    return this.listar({ apenasDestaques: true, tamanho: limite }).pipe(map((p) => p.itens));
  }

  obter(id: string): Observable<EspacoDetalhe> {
    return this.http.get<EspacoDetalhe>(`${this.base}/${id}`);
  }

  meus(): Observable<MeuEspaco[]> {
    return this.http.get<MeuEspaco[]>(`${this.base}/meus`);
  }

  criar(dados: EspacoRequest): Observable<Espaco> {
    return this.http.post<Espaco>(this.base, dados);
  }

  atualizar(id: string, dados: EspacoRequest): Observable<Espaco> {
    return this.http.put<Espaco>(`${this.base}/${id}`, dados);
  }

  excluir(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }

  destacar(id: string, dias: 7 | 15 | 30): Observable<DestaqueResposta> {
    return this.http.post<DestaqueResposta>(`${this.base}/${id}/destaque`, { dias });
  }

  removerDestaque(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}/destaque`);
  }

  sugerirValor(areaM2: number, fluxoDiario: number): Observable<number> {
    const params = new HttpParams().set('areaM2', areaM2).set('fluxoDiario', fluxoDiario);
    return this.http.get<{ valorSugerido: number }>(`${this.base}/sugestao-valor`, { params }).pipe(
      map((r) => r.valorSugerido),
      catchError(() => of(estimarValorLocal(areaM2, fluxoDiario)))
    );
  }
}
