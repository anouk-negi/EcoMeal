import { ChangeDetectorRef, Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { OrderService } from '../../Services/order-service';
import { Order } from '../../Models/order-model';
import { BusinessProfile, ProfileData } from '../../Models/profile-model';
import { HttpClient } from '@angular/common/http';

@Component({
  selector: 'app-profile',
  imports: [CommonModule],
  styleUrl: './profile.css',
  templateUrl: './profile.html',
})
export class ProfileComponent implements OnInit {
  private cdr = inject(ChangeDetectorRef);
  profile: ProfileData | null = null;
  isLoading = true;
  customerFilter: 'ALL' | 'ACTIVE' | 'PAST' = 'ALL';
  businessPastFilter: string = 'ALL';
  processingOrderId: string | null = null;

  private readonly profileUrl = 'http://localhost:5041/api/profile';

  constructor(
    private http: HttpClient,
    private orderService: OrderService
  ) {}

  ngOnInit(): void {
    this.loadProfile();
  }

  loadProfile(): void {
    this.isLoading = true;
    this.http.get<ProfileData>(this.profileUrl).subscribe({
      next: (data) => {
        this.profile = data;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Profile load failed', err);
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  get isBusiness(): boolean {
    return (this.profile?.businesses?.length ?? 0) > 0;
  }

  get totalPackagesRescued(): number {
    if (!this.profile) return 0;
    return this.profile.customerPastOrders
      .filter((o) => o.statusName?.toLowerCase() !== 'cancelled')
      .reduce((sum, o) => sum + o.totalQuantity, 0);
  }

  get totalCustomerSpent(): number {
    if (!this.profile) return 0;
    return this.profile.customerPastOrders
      .filter((o) => o.statusName?.toLowerCase() !== 'cancelled')
      .reduce((sum, o) => sum + o.totalPrice, 0);
  }

  get filteredCustomerOrders(): Order[] {
    const orders = this.profile?.customerPastOrders ?? [];
    if (this.customerFilter === 'ACTIVE') {
      return orders.filter((o) =>
        ['placed', 'confirmed'].includes((o.statusName ?? '').toLowerCase())
      );
    }
    if (this.customerFilter === 'PAST') {
      return orders.filter((o) =>
        ['completed', 'pickedup', 'cancelled'].includes((o.statusName ?? '').toLowerCase())
      );
    }
    return orders;
  }

  reorder(order: Order): void {
    for (const item of order.packages) {
      this.orderService
        .addPackageToCart({ packageID: item.packageID, quantity: item.quantity })
        .subscribe();
    }
  }

  filteredPastOrders(biz: BusinessProfile): Order[] {
    if (this.businessPastFilter === 'ALL') return biz.pastOrders;
    return biz.pastOrders.filter(
      (o) => (o.statusName ?? '').toLowerCase() === this.businessPastFilter.toLowerCase()
    );
  }

  markOrderAsServed(orderId: string): void {
    this.processingOrderId = orderId;
    this.orderService.completeOrder(orderId).subscribe({
      next: () => {
        this.processingOrderId = null;
        this.loadProfile();
      },
      error: () => {
        this.processingOrderId = null;
        this.cdr.detectChanges();
      }
    });
  }
}