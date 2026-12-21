import { Component, Input, OnDestroy, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';

export interface CarrosselSlide {
  src: string;
  alt: string;
  titulo?: string;
  legenda?: string;
}

const IMAGEM_PLACEHOLDER = 'images/placeholder-espaco.svg';

@Component({
  selector: 'app-carrossel',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './carrossel.html',
  styleUrl: './carrossel.css'
})
export class CarrosselComponent implements OnInit, OnDestroy {
  @Input() slides: CarrosselSlide[] = [];
  @Input() autoplayMs = 5000;

  protected readonly indiceAtual = signal(0);
  private intervalId?: ReturnType<typeof setInterval>;

  ngOnInit(): void {
    this.iniciarAutoplay();
  }

  ngOnDestroy(): void {
    this.pararAutoplay();
  }

  protected irPara(indice: number): void {
    this.indiceAtual.set(indice);
    this.reiniciarAutoplay();
  }

  protected proximoManual(): void {
    this.avancar();
    this.reiniciarAutoplay();
  }

  protected anteriorManual(): void {
    this.voltar();
    this.reiniciarAutoplay();
  }

  protected onImgError(evento: Event): void {
    const img = evento.target as HTMLImageElement;
    img.src = IMAGEM_PLACEHOLDER;
  }

  private avancar(): void {
    if (this.slides.length === 0) return;
    this.indiceAtual.update((i) => (i + 1) % this.slides.length);
  }

  private voltar(): void {
    if (this.slides.length === 0) return;
    this.indiceAtual.update((i) => (i - 1 + this.slides.length) % this.slides.length);
  }

  private iniciarAutoplay(): void {
    if (this.slides.length <= 1) return;
    this.intervalId = setInterval(() => this.avancar(), this.autoplayMs);
  }

  private pararAutoplay(): void {
    if (this.intervalId) {
      clearInterval(this.intervalId);
      this.intervalId = undefined;
    }
  }

  private reiniciarAutoplay(): void {
    this.pararAutoplay();
    this.iniciarAutoplay();
  }
}
