import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { EstatisticasPublicas, PainelResumo } from '../../shared/models/api.models';

@Injectable({ providedIn: 'root' })
export class PainelService {
  private readonly http = inject(HttpClient);

  resumo(): Observable<PainelResumo> {
    return this.http.get<PainelResumo>(`${environment.apiUrl}/painel/resumo`);
  }
}

@Injectable({ providedIn: 'root' })
export class PublicoService {
  private readonly http = inject(HttpClient);

  estatisticas(): Observable<EstatisticasPublicas> {
    return this.http.get<EstatisticasPublicas>(`${environment.apiUrl}/estatisticas/publicas`);
  }

  enviarContato(nome: string, email: string, perfil: string, mensagem: string): Observable<void> {
    return this.http.post<void>(`${environment.apiUrl}/contato`, { nome, email, perfil, mensagem });
  }
}
