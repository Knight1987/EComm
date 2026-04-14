import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../core/auth.service';

export interface ProductDto {
  id: string;
  sku: string;
  title: string;
  description: string | null;
  basePriceCents: number;
  currency: string;
}

@Component({
  selector: 'app-shop',
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    <h1>Catalog</h1>
    <p class="muted">Browse products, add to cart (session), then checkout.</p>
    <div class="row">
      <button type="button" (click)="demoLogin()" [disabled]="auth.isLoggedIn()">
        {{ auth.isLoggedIn() ? 'Signed in' : 'Sign in (demo user)' }}
      </button>
    </div>
    <ul class="grid">
      @for (p of products; track p.id) {
        <li class="card">
          <h3>{{ p.title }}</h3>
          <p class="muted">{{ p.sku }}</p>
          <p>{{ (p.basePriceCents / 100) | currency: p.currency }}</p>
          <a [routerLink]="['/checkout']" [queryParams]="{ productId: p.id }">Buy</a>
        </li>
      }
    </ul>
  `,
  styles: [
    `
      .grid {
        list-style: none;
        padding: 0;
        display: grid;
        gap: 1rem;
        grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
      }
      .card {
        background: #fff;
        border-radius: 8px;
        padding: 1rem;
        box-shadow: 0 1px 3px rgb(0 0 0 / 0.08);
      }
      .muted {
        color: #64748b;
        font-size: 0.9rem;
      }
      .row {
        margin-bottom: 1rem;
      }
    `
  ]
})
export class ShopPageComponent implements OnInit {
  private readonly http = inject(HttpClient);
  readonly auth = inject(AuthService);
  products: ProductDto[] = [];

  ngOnInit(): void {
    this.http.get<ProductDto[]>('/api/catalog/products').subscribe((data) => (this.products = data));
  }

  demoLogin(): void {
    this.auth.demoLogin().subscribe({
      error: (e) => console.error(e)
    });
  }
}
