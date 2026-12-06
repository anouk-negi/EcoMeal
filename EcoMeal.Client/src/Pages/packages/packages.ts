import { ChangeDetectorRef, Component, OnDestroy, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Subject, Subscription, catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { PackageModel } from '../../Models/package-model';
import { LookupItem } from '../../Models/lookup-model';
import { PackageService } from '../../Services/package-service';
import { BusinessService } from '../../Services/business-service';
import { OrderService } from '../../Services/order-service';
import { AuthService } from '../../Services/auth-service';

interface PackageGroup {
  typeId: string;
  typeName: string;
  items: PackageModel[];
}

@Component({
  selector: 'app-packages',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './packages.html',
  styleUrl: './packages.css',
})
export class PackagesPage implements OnInit, OnDestroy {
  private readonly packageService = inject(PackageService);
  private readonly businessService = inject(BusinessService);
  private readonly orderService = inject(OrderService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly cdr = inject(ChangeDetectorRef);

  packages: PackageModel[] = [];
  packageTypes: LookupItem[] = [];
  businessOptions: LookupItem[] = [];
  groupedPackages: PackageGroup[] = [];
  loading = true;

  // filters
  search = '';
  selectedTypeId = 'ALL';
  selectedBusinessId = '';
  maxPrice: number | null = null;
  onlyAvailable = false;

  addingId: string | null = null;
  feedback: Record<string, { type: 'success' | 'error'; text: string }> = {};

  private readonly query$ = new Subject<void>();
  private readonly sub = new Subscription();

  get hasFilters(): boolean {
    return (
      !!this.search.trim() ||
      this.selectedTypeId !== 'ALL' ||
      !!this.selectedBusinessId ||
      this.maxPrice != null ||
      this.onlyAvailable
    );
  }

  ngOnInit(): void {
    this.packageService.getPackageTypes().subscribe({
      next: (types) => {
        this.packageTypes = types;
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Failed to load package types', err),
    });

    this.businessService.getBusinesses().subscribe({
      next: (list) => {
        this.businessOptions = list.map((b) => ({ id: b.id, name: b.name }));
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Failed to load businesses', err),
    });

    this.sub.add(
      this.query$
        .pipe(
          debounceTime(250),
          tap(() => (this.loading = true)),
          switchMap(() =>
            this.packageService
              .getPackages({
                search: this.search,
                packageTypeId: this.selectedTypeId === 'ALL' ? undefined : this.selectedTypeId,
                businessId: this.selectedBusinessId || undefined,
                maxPrice: this.maxPrice,
                onlyAvailable: this.onlyAvailable,
              })
              .pipe(
                catchError((err) => {
                  console.error('Failed to load packages:', err);
                  return of([] as PackageModel[]);
                })
              )
          )
        )
        .subscribe((data) => {
          this.packages = data ?? [];
          this.loading = false;
          this.rebuildGroups();
          this.cdr.detectChanges();
        })
    );

    this.query$.next(); // first load
  }

  ngOnDestroy(): void {
    this.sub.unsubscribe();
  }

  // ---------- filter handlers ----------
  onFiltersChanged(): void {
    this.query$.next();
  }

  selectType(typeId: string): void {
    this.selectedTypeId = typeId;
    this.query$.next();
  }

  clearFilters(): void {
    this.search = '';
    this.selectedTypeId = 'ALL';
    this.selectedBusinessId = '';
    this.maxPrice = null;
    this.onlyAvailable = false;
    this.query$.next();
  }

  // ---------- unchanged behaviour ----------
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

  // Filtering is done by the API now, so this only groups the results by type
  private rebuildGroups(): void {
    const groups = new Map<string, PackageGroup>();

    for (const pkg of this.packages) {
      const typeId = pkg.packageTypeID || 'uncategorized';
      const typeName = pkg.packageTypeName || 'Other Packages';

      if (!groups.has(typeId)) {
        groups.set(typeId, { typeId, typeName, items: [] });
      }
      groups.get(typeId)!.items.push(pkg);
    }

    this.groupedPackages = Array.from(groups.values());
  }
}