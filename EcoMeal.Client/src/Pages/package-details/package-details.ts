import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { PackageModel } from '../../Models/package-model';
import { PackageService } from '../../Services/package-service';
import { OrderService } from '../../Services/order-service';
import { AuthService } from '../../Services/auth-service';

@Component({
  selector: 'app-package-details',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './package-details.html',
  styleUrl: './package-details.css',
})
export class PackageDetailsPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly packageService = inject(PackageService);
  private readonly orderService = inject(OrderService);
  private readonly authService = inject(AuthService);
  private readonly cdr = inject(ChangeDetectorRef);

  pkg: PackageModel | null = null;
  isLoading = true;
  notFound = false;

  quantity = 1;
  isAdding = false;
  message: { type: 'success' | 'error'; text: string } | null = null;

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const id = params.get('id');
      if (id) {
        this.load(id);
      }
    });
  }

  private load(id: string): void {
    this.isLoading = true;
    this.notFound = false;
    this.quantity = 1;
    this.message = null;

    this.packageService.getPackageById(id).subscribe({
      next: (pkg) => {
        this.pkg = pkg;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.pkg = null;
        this.notFound = true;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  get maxQuantity(): number {
    return this.pkg?.availableQuantity ?? 0;
  }

  get isExpired(): boolean {
    return !!this.pkg && new Date(this.pkg.pickupEnd) <= new Date();
  }

  get canOrder(): boolean {
    return this.maxQuantity > 0 && !this.isExpired;
  }

  get totalPrice(): number {
    return (this.pkg?.price ?? 0) * this.quantity;
  }

  increase(): void {
    if (this.quantity < this.maxQuantity) {
      this.quantity++;
    }
  }

  decrease(): void {
    if (this.quantity > 1) {
      this.quantity--;
    }
  }

  addToCart(): void {
    if (!this.pkg || !this.canOrder) return;

    if (!this.authService.isAuthenticated()) {
      this.router.navigate(['/login']);
      return;
    }

    this.isAdding = true;
    this.message = null;

    this.orderService.addPackageToCart({ packageID: this.pkg.id, quantity: this.quantity }).subscribe({
      next: () => {
        this.isAdding = false;
        this.message = {
          type: 'success',
          text: `Added ${this.quantity} to your cart.`,
        };
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.isAdding = false;
        if (err?.status === 401) {
          this.router.navigate(['/login']);
          return;
        }
        this.message = {
          type: 'error',
          text:
            err?.error?.message || err?.error?.detail || err?.error?.title || 'Could not add to cart.',
        };
        this.cdr.detectChanges();
      },
    });
  }
}