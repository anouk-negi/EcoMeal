import { ChangeDetectorRef, Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { OrderService } from '../../Services/order-service';
import { Order } from '../../Models/order-model';
import { OrderPackageItem } from '../../Models/order-package-model';
import { AuthService } from '../../Services/auth-service';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive],
  templateUrl: './nav-bar.html',
  styleUrl: './nav-bar.css'
})
export class NavBarComponent implements OnInit{
   private cdr = inject(ChangeDetectorRef);
  private authService = inject(AuthService);
  private router = inject(Router);
  cartOrders: Order[] = [];
  isCartOpen = false;
  loadingOrderId: string | null = null;
  errorMessage: string | null = null;
  currentUser$ = this.authService.currentUser$;

  constructor(private orderService: OrderService) {}

  ngOnInit(): void {
    this.orderService.cartOrders$.subscribe((orders) => {
      this.cartOrders = orders;
      this.cdr.detectChanges();
    });
    
    this.authService.currentUser$.subscribe((user) => {
      if (user) {
        this.orderService.loadCart().subscribe({ error: () => this.orderService.clearCart() });
      } else {
        this.orderService.clearCart();
      }
    });
  }

  handleAuthAction(isLoggedIn: boolean): void {
    if (isLoggedIn) {
      this.authService.logout();
      this.router.navigate(['/login']); // or ['/']
    } else {
      this.router.navigate(['/login']);
    }
  }

  get totalCartItems(): number {
    return this.cartOrders.reduce((sum, order) => sum + order.totalQuantity, 0);
  }

  toggleCart(): void {
    this.isCartOpen = !this.isCartOpen;
    this.errorMessage = null;
    if (this.isCartOpen) {
      this.orderService.loadCart().subscribe();
    }
  }

  changeQuantity(item: OrderPackageItem, delta: number): void {
    this.errorMessage = null;
    const nextQty = item.quantity + delta;
    this.orderService
      .updatePackageQuantity({
        orderID: item.orderID,
        packageID: item.packageID,
        quantity: nextQty
      })
      .subscribe({
        error: (err) => {
          this.errorMessage = err?.error?.detail || err?.error?.message || 'Could not update quantity.';
        }
      });
  }

  placeBusinessOrder(orderId: string): void {
    this.loadingOrderId = orderId;
    this.errorMessage = null;

    this.orderService.placeOrder(orderId).subscribe({
      next: () => {
        this.loadingOrderId = null;
      },
      error: (err) => {
        this.loadingOrderId = null;
        this.errorMessage =
          err?.error?.detail ||
          err?.error?.title ||
          err?.error?.message ||
          'Failed to place order.';
      }
    });
  }

  removeDraftOrder(orderId: string): void {
    this.loadingOrderId = orderId;
    this.orderService.cancelOrder(orderId).subscribe({
      next: () => (this.loadingOrderId = null),
      error: () => (this.loadingOrderId = null)
    });
  }
}