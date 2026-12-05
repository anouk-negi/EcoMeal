import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { PackageModel } from '../../Models/package-model';
import { PackageService } from '../../Services/package-service';
import { OrderService } from '../../Services/order-service';
import { AuthService } from '../../Services/auth-service';
import { Router } from '@angular/router';

interface PackageTypeOption {
  id: string;
  name: string;
}

interface PackageGroup {
  typeId: string;
  typeName: string;
  items: PackageModel[];
}

@Component({
  selector: 'app-packages',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './packages.html',
  styleUrl: './packages.css',
})
export class PackagesPage implements OnInit {
  private readonly packageService = inject(PackageService);
  private readonly orderService = inject(OrderService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly cdr = inject(ChangeDetectorRef);

  packages: PackageModel[] = [];
  packageTypes: PackageTypeOption[] = [];
  groupedPackages: PackageGroup[] = [];
  selectedTypeId = 'ALL';

  addingId: string | null = null;
  feedback: Record<string, { type: 'success' | 'error'; text: string }> = {};

  ngOnInit(): void {
    this.packageService.getPackages().subscribe({
      next: (data) => {
        this.packages = data ?? [];
        this.extractPackageTypes();
        this.rebuildGroups();
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Failed to load packages:', err);
        this.packages = [];
        this.groupedPackages = [];
        this.cdr.detectChanges();
      },
    });
  }

  selectType(typeId: string): void {
    this.selectedTypeId = typeId;
    this.rebuildGroups();
    this.cdr.detectChanges();
  }

  openDetails(id: string): void {
    this.router.navigate(['/packages', id]);
  }

  canOrder(pkg: PackageModel): boolean {
    return (pkg.availableQuantity ?? 0) > 0 && new Date(pkg.pickupEnd) > new Date();
  }

  unavailableReason(pkg: PackageModel): string {
    if ((pkg.availableQuantity ?? 0) <= 0) return 'Sold out';
    return 'Pickup ended';
  }

  addToCart(pkg: PackageModel, event: Event): void {
    event.stopPropagation(); // don't trigger the card's navigation

    if (!this.authService.isAuthenticated()) {
      this.router.navigate(['/login']);
      return;
    }

    this.addingId = pkg.id;
    delete this.feedback[pkg.id];

    this.orderService.addPackageToCart({ packageID: pkg.id, quantity: 1 }).subscribe({
      next: () => {
        this.addingId = null;
        this.showFeedback(pkg.id, 'success', 'Added to cart');
      },
      error: (err) => {
        this.addingId = null;
        if (err?.status === 401) {
          this.router.navigate(['/login']);
          return;
        }
        this.showFeedback(
          pkg.id,
          'error',
          err?.error?.message || err?.error?.detail || err?.error?.title || 'Could not add to cart'
        );
      },
    });
  }

  private showFeedback(id: string, type: 'success' | 'error', text: string): void {
    this.feedback[id] = { type, text };
    this.cdr.detectChanges();

    setTimeout(() => {
      delete this.feedback[id];
      this.cdr.detectChanges();
    }, 3000);
  }


  private extractPackageTypes(): void {
    const map = new Map<string, string>();

    for (const pkg of this.packages) {
      const id = pkg.packageTypeID || 'uncategorized';
      const name = pkg.packageTypeName || 'Other Packages';
      if (!map.has(id)) {
        map.set(id, name);
      }
    }

    this.packageTypes = Array.from(map.entries()).map(([id, name]) => ({ id, name }));
  }

  private rebuildGroups(): void {
    const filtered =
      this.selectedTypeId === 'ALL'
        ? this.packages
        : this.packages.filter((p) => (p.packageTypeID || 'uncategorized') === this.selectedTypeId);

    const groupsMap = new Map<string, PackageGroup>();

    for (const pkg of filtered) {
      const typeId = pkg.packageTypeID || 'uncategorized';
      const typeName = pkg.packageTypeName || 'Other Packages';

      if (!groupsMap.has(typeId)) {
        groupsMap.set(typeId, { typeId, typeName, items: [] });
      }
      groupsMap.get(typeId)!.items.push(pkg);
    }

    this.groupedPackages = Array.from(groupsMap.values());
  }
}