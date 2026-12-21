import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./pages/home/home').then((m) => m.HomeComponent),
    title: 'VagaTech: espaços comerciais ociosos, prontos para gerar renda'
  },
  {
    path: 'espacos',
    loadComponent: () => import('./pages/espacos/espacos').then((m) => m.EspacosComponent),
    title: 'Espaços disponíveis | VagaTech'
  },
  {
    path: 'espacos/:id',
    loadComponent: () => import('./pages/espaco-detalhe/espaco-detalhe').then((m) => m.EspacoDetalheComponent),
    title: 'Detalhes do espaço | VagaTech'
  },
  {
    path: 'planos',
    loadComponent: () => import('./pages/planos/planos').then((m) => m.PlanosComponent),
    title: 'Planos Free e Pro | VagaTech'
  },
  {
    path: 'login',
    loadComponent: () => import('./pages/login/login').then((m) => m.LoginComponent),
    title: 'Entrar | VagaTech'
  },
  {
    path: 'registro',
    loadComponent: () => import('./pages/registro/registro').then((m) => m.RegistroComponent),
    title: 'Criar conta grátis | VagaTech'
  },
  {
    path: 'contato',
    loadComponent: () => import('./pages/contato/contato').then((m) => m.ContatoComponent),
    title: 'Contato | VagaTech'
  },
  {
    path: 'privacidade',
    loadComponent: () => import('./pages/privacidade/privacidade').then((m) => m.PrivacidadeComponent),
    title: 'Política de Privacidade (LGPD) | VagaTech'
  },
  {
    path: 'termos',
    loadComponent: () => import('./pages/termos/termos').then((m) => m.TermosComponent),
    title: 'Termos de Uso | VagaTech'
  },
  {
    path: 'painel',
    loadComponent: () => import('./pages/painel/painel').then((m) => m.PainelComponent),
    canActivate: [authGuard],
    title: 'Painel | VagaTech'
  },
  {
    path: 'painel/anunciar',
    loadComponent: () =>
      import('./pages/anunciar-espaco/anunciar-espaco').then((m) => m.AnunciarEspacoComponent),
    canActivate: [authGuard],
    title: 'Anunciar espaço | VagaTech'
  },
  {
    path: '**',
    redirectTo: ''
  }
];
