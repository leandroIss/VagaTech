import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, map, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse, Usuario } from '../../shared/models/api.models';

const STORAGE_KEY = 'vagatech_auth';

interface Sessao {
  token: string;
  expiraEm: string;
  usuario: Usuario;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/auth`;
  private readonly _sessao = signal<Sessao | null>(this.carregarSessao());

  readonly usuario = computed(() => this._sessao()?.usuario ?? null);
  readonly token = computed(() => this._sessao()?.token ?? null);

  isAuthenticated(): boolean {
    const sessao = this._sessao();
    if (!sessao) return false;
    if (new Date(sessao.expiraEm) <= new Date()) {
      this.logout();
      return false;
    }
    return true;
  }

  login(email: string, senha: string): Observable<Usuario> {
    return this.http
      .post<AuthResponse>(`${this.base}/login`, { email, senha })
      .pipe(tap((r) => this.salvar(r)), map((r) => r.usuario));
  }

  registrar(nome: string, email: string, senha: string, aceitouTermos: boolean): Observable<Usuario> {
    return this.http
      .post<AuthResponse>(`${this.base}/registro`, { nome, email, senha, aceitouTermos })
      .pipe(tap((r) => this.salvar(r)), map((r) => r.usuario));
  }

  /** Recarrega plano e dados do usuário (use depois de upgrade ou quando a assinatura mudar). */
  atualizarPerfil(): Observable<Usuario> {
    return this.http.get<Usuario>(`${this.base}/me`).pipe(
      tap((usuario) => {
        const atual = this._sessao();
        if (atual) this.persistir({ ...atual, usuario });
      })
    );
  }

  logout(): void {
    this._sessao.set(null);
    try {
      localStorage.removeItem(STORAGE_KEY);
    } catch {
      /* localStorage indisponível: ignora */
    }
  }

  private salvar(r: AuthResponse): void {
    this.persistir({ token: r.token, expiraEm: r.expiraEm, usuario: r.usuario });
  }

  private persistir(sessao: Sessao): void {
    this._sessao.set(sessao);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(sessao));
    } catch {
      /* localStorage indisponível: a sessão vale só até recarregar a página */
    }
  }

  private carregarSessao(): Sessao | null {
    try {
      const bruto = localStorage.getItem(STORAGE_KEY);
      return bruto ? (JSON.parse(bruto) as Sessao) : null;
    } catch {
      return null;
    }
  }
}
