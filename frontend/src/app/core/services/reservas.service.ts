import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Paginado, Reserva } from '../../shared/models/api.models';

@Injectable({ providedIn: 'root' })
export class ReservasService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/reservas`;

  criar(espacoId: string, dataInicio: string, meses: number): Observable<Reserva> {
    return this.http.post<Reserva>(this.base, { espacoId, dataInicio, meses });
  }

  minhas(pagina = 1): Observable<Paginado<Reserva>> {
    return this.http.get<Paginado<Reserva>>(`${this.base}/minhas`, { params: new HttpParams().set('pagina', pagina) });
  }

  recebidas(pagina = 1): Observable<Paginado<Reserva>> {
    return this.http.get<Paginado<Reserva>>(`${this.base}/recebidas`, { params: new HttpParams().set('pagina', pagina) });
  }

  confirmar(id: string): Observable<Reserva> {
    return this.http.post<Reserva>(`${this.base}/${id}/confirmar`, {});
  }

  recusar(id: string, motivo?: string): Observable<Reserva> {
    return this.http.post<Reserva>(`${this.base}/${id}/recusar`, { motivo: motivo ?? null });
  }

  cancelar(id: string, motivo?: string): Observable<Reserva> {
    return this.http.post<Reserva>(`${this.base}/${id}/cancelar`, { motivo: motivo ?? null });
  }
}
