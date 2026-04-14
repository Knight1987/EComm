import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-checkout',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <h1>Checkout</h1>
    @if (!auth.isLoggedIn()) {
      <p>Sign in from the catalog page first.</p>
    } @else {
      <label>Product ID</label>
      <input [(ngModel)]="productId" name="productId" />
      <label>Qty</label>
      <input type="number" [(ngModel)]="qty" name="qty" min="1" />
      <fieldset>
        <legend>Payment</legend>
        <label><input type="radio" name="pay" [value]="0" [(ngModel)]="paymentProvider" /> Stripe</label>
        <label><input type="radio" name="pay" [value]="1" [(ngModel)]="paymentProvider" /> PayPal</label>
      </fieldset>
      <label>Provider payment method ref (token from Stripe.js / PayPal)</label>
      <input [(ngModel)]="pmRef" name="pm" />
      <fieldset>
        <legend>Shipping</legend>
        <label><input type="radio" name="car" [value]="0" [(ngModel)]="carrier" /> FedEx</label>
        <label><input type="radio" name="car" [value]="1" [(ngModel)]="carrier" /> UPS</label>
      </fieldset>
      <button type="button" (click)="place()" [disabled]="busy">Place order</button>
      @if (message) {
        <p>{{ message }}</p>
      }
    }
  `,
  styles: [
    `
      input {
        display: block;
        width: 100%;
        max-width: 420px;
        margin: 0.25rem 0 0.75rem;
        padding: 0.4rem 0.5rem;
      }
      fieldset {
        margin: 1rem 0;
        max-width: 420px;
      }
    `
  ]
})
export class CheckoutPageComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly auth = inject(AuthService);

  productId = '';
  qty = 1;
  paymentProvider = 0;
  carrier = 0;
  pmRef = 'tok_demo_visa';
  busy = false;
  message = '';

  ngOnInit(): void {
    const pid = this.route.snapshot.queryParamMap.get('productId');
    if (pid) this.productId = pid;
  }

  place(): void {
    this.busy = true;
    this.message = '';
    const body = {
      lines: [{ productId: this.productId, qty: this.qty }],
      paymentProvider: this.paymentProvider,
      providerPaymentMethodRef: this.pmRef,
      preferredCarrier: this.carrier
    };
    this.http
      .post<{ orderId: string }>('/api/orders', body, {
        headers: { 'Idempotency-Key': crypto.randomUUID() }
      })
      .subscribe({
        next: (r) => {
          this.busy = false;
          void this.router.navigate(['/orders', r.orderId]);
        },
        error: (err) => {
          this.busy = false;
          this.message = err.error?.error ?? 'Order failed';
        }
      });
  }
}
