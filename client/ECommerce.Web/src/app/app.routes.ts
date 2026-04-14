import { Routes } from '@angular/router';
import { ShopPageComponent } from './pages/shop-page.component';
import { CheckoutPageComponent } from './pages/checkout-page.component';
import { OrderPageComponent } from './pages/order-page.component';
import { AdminPageComponent } from './pages/admin-page.component';

export const routes: Routes = [
  { path: '', component: ShopPageComponent },
  { path: 'checkout', component: CheckoutPageComponent },
  { path: 'orders/:id', component: OrderPageComponent },
  { path: 'admin', component: AdminPageComponent }
];
