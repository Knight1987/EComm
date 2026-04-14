import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import * as signalR from '@microsoft/signalr';
import { TokenKey } from '../core/auth.interceptor';

@Component({
  selector: 'app-order',
  standalone: true,
  imports: [CommonModule],
  template: `
    <h1>Order</h1>
    @if (error) {
      <p>{{ error }}</p>
    } @else if (order) {
      <p><strong>Status:</strong> {{ liveStatus ?? order.status }}</p>
      <p><strong>Total:</strong> {{ (order.totalCents / 100) | currency: order.currency }}</p>
      <h3>Lines</h3>
      <ul>
        @for (l of order.lines; track l.productId) {
          <li>{{ l.title }} × {{ l.qty }} — {{ (l.unitPriceCents / 100) | currency: order.currency }}</li>
        }
      </ul>
      @if (order.shipments?.length) {
        <h3>Shipments</h3>
        <ul>
          @for (s of order.shipments; track $index) {
            <li>{{ s.carrier }} — {{ s.trackingNumber }}</li>
          }
        </ul>
      }
    }
  `
})
export class OrderPageComponent implements OnInit, OnDestroy {
  private readonly http = inject(HttpClient);
  private readonly route = inject(ActivatedRoute);
  private hub: signalR.HubConnection | null = null;

  order: any = null;
  error: string | null = null;
  liveStatus: string | null = null;

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.error = 'Missing order id';
      return;
    }
    this.http.get(`/api/orders/${id}`).subscribe({
      next: (o) => {
        this.order = o;
        this.startHub(id);
      },
      error: () => (this.error = 'Not found or forbidden')
    });
  }

  private startHub(orderId: string): void {
    const token = localStorage.getItem(TokenKey) ?? '';
    this.hub = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/order-status', { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .build();
    this.hub.on('orderStatusChanged', (payload: { orderId: string; status: string }) => {
      if (payload.orderId?.toLowerCase() === orderId.toLowerCase()) this.liveStatus = payload.status;
    });
    void this.hub
      .start()
      .then(() => this.hub!.invoke('SubscribeOrder', orderId))
      .catch((e) => console.error(e));
  }

  ngOnDestroy(): void {
    void this.hub?.stop();
  }
}
