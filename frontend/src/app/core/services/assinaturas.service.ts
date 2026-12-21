import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Assinatura, PeriodoCobranca, PlanosResposta } from '../../shared/models/api.models';

@Injectable({ providedIn: 'root' })
export class AssinaturasService {
  private readonly http = inject(HttpClient);

  planos(): Observable<PlanosResposta> {
    return this.http.get<PlanosResposta>(`${environment.apiUrl}/planos`);
  }

  upgrade(periodo: PeriodoCobranca): Observable<Assinatura> {
    return this.http.post<Assinatura>(`${environment.apiUrl}/assinaturas/upgrade`, { plano: 'Pro', periodo });
  }

  cancelar(): Observable<Assinatura> {
    return this.http.post<Assinatura>(`${environment.apiUrl}/assinaturas/cancelar`, {});
  }
}
