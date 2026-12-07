import { ChangeDetectorRef, Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { catchError, of } from 'rxjs';
import { OrderService } from '../../Services/order-service';
import { BusinessService } from '../../Services/business-service';
import { PackageService } from '../../Services/package-service';
import { GeocodingService } from '../../Services/geocoding-service';
import { Order } from '../../Models/order-model';
import { BusinessProfile, ProfileData } from '../../Models/profile-model';
import { LookupItem } from '../../Models/lookup-model';
import { API_BASE_URL } from '../../app/api-config';

interface BusinessForm {
  name: string;
  description: string;
  address: string;
  imageURL: string;
  businessType: string;
  latitude: number | null;
  longitude: number | null;
}

interface PackageForm {
  packageTypeID: string;
  name: string;
  description: string;
  price: number | null;
  availableQuantity: number | null;
  pickupStart: string; // value of <input type="datetime-local">
  pickupEnd: string;
  imageURL: string;
}

const emptyBusinessForm = (): BusinessForm => ({
  name: '', description: '', address: '', imageURL: '',
  businessType: '', latitude: null, longitude: null,
});

const emptyPackageForm = (): PackageForm => ({
  packageTypeID: '', name: '', description: '',
  price: null, availableQuantity: null,
  pickupStart: '', pickupEnd: '', imageURL: '',
});

@Component({
  selector: 'app-profile',
  imports: [CommonModule, FormsModule],
  styleUrl: './profile.css',
  templateUrl: './profile.html',
})
export class ProfileComponent implements OnInit {
  private cdr = inject(ChangeDetectorRef);
  private businessService = inject(BusinessService);
  private packageService = inject(PackageService);
  private geocoding = inject(GeocodingService);

  profile: ProfileData | null = null;
  isLoading = true;
  customerFilter: 'ALL' | 'ACTIVE' | 'PAST' = 'ALL';
  businessPastFilter: string = 'ALL';
  processingOrderId: string | null = null;

  // owner: add business
  showBusinessForm = false;
  businessTypes: LookupItem[] = [];
  businessForm: BusinessForm = emptyBusinessForm();
  businessFormError: string | null = null;
  locationStatus: string | null = null;
  savingBusiness = false;

  // owner: add package (one form open at a time)
  packageFormBusinessId: string | null = null;
  packageTypes: LookupItem[] = [];
  packageForm: PackageForm = emptyPackageForm();
  packageFormError: string | null = null;
  savingPackage = false;

  successMessage: string | null = null;

  private readonly profileUrl = `${API_BASE_URL}/profile`;

  constructor(
    private http: HttpClient,
    private orderService: OrderService
  ) {}

  ngOnInit(): void {
    this.loadProfile();

    this.businessService.getBusinessTypes().subscribe({
      next: (types) => {
        this.businessTypes = types;
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Failed to load business types', err),
    });

    this.packageService.getPackageTypes().subscribe({
      next: (types) => {
        this.packageTypes = types;
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Failed to load package types', err),
    });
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

  // A business account sees the owner view even before it has created a business
  get isBusiness(): boolean {
    return (
      this.profile?.roleName?.toLowerCase() === 'business' ||
      (this.profile?.businesses?.length ?? 0) > 0
    );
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

  // ---------- add business ----------
  toggleBusinessForm(): void {
    this.showBusinessForm = !this.showBusinessForm;
    this.businessFormError = null;
    this.locationStatus = null;
    this.successMessage = null;
  }

  findLocation(): void {
    const address = this.businessForm.address.trim();
    if (!address) {
      this.locationStatus = 'Enter an address first.';
      return;
    }

    this.locationStatus = 'Looking up address...';
    this.geocoding.geocode(address).subscribe({
      next: (point) => {
        if (point) {
          this.businessForm.latitude = point.lat;
          this.businessForm.longitude = point.lng;
          this.locationStatus = `Location found: ${point.lat.toFixed(5)}, ${point.lng.toFixed(5)}`;
        } else {
          this.locationStatus = 'Address not found. Try adding the city, or enter coordinates manually.';
        }
        this.cdr.detectChanges();
      },
      error: () => {
        this.locationStatus = 'Location lookup failed. You can enter coordinates manually.';
        this.cdr.detectChanges();
      },
    });
  }

  saveBusiness(): void {
    const f = this.businessForm;

    if (!f.name.trim() || !f.address.trim() || !f.businessType) {
      this.businessFormError = 'Name, address and business type are required.';
      return;
    }

    this.businessFormError = null;
    this.savingBusiness = true;

    // No coordinates yet: try to derive them from the address so the map can show it
    if (f.latitude == null || f.longitude == null) {
      this.geocoding
        .geocode(f.address.trim())
        .pipe(catchError(() => of(null)))
        .subscribe((point) => {
          if (point) {
            f.latitude = point.lat;
            f.longitude = point.lng;
          }
          this.postBusiness();
        });
    } else {
      this.postBusiness();
    }
  }

  private postBusiness(): void {
    const f = this.businessForm;

    this.businessService
      .createBusiness({
        name: f.name.trim(),
        description: f.description.trim() || null,
        address: f.address.trim(),
        imageURL: f.imageURL.trim() || null,
        businessType: f.businessType,
        latitude: f.latitude,
        longitude: f.longitude,
      })
      .subscribe({
        next: (created) => {
          this.savingBusiness = false;
          this.showBusinessForm = false;
          this.businessForm = emptyBusinessForm();
          this.locationStatus = null;
          this.successMessage = `"${created.name}" was created.`;
          this.loadProfile();
        },
        error: (err: HttpErrorResponse) => {
          this.savingBusiness = false;
          this.businessFormError = this.extractError(err, 'Could not create the business.');
          this.cdr.detectChanges();
        },
      });
  }

  // ---------- add package ----------
  togglePackageForm(biz: BusinessProfile): void {
    this.packageFormBusinessId = this.packageFormBusinessId === biz.id ? null : biz.id;
    this.packageForm = emptyPackageForm();
    this.packageFormError = null;
    this.successMessage = null;
  }

  savePackage(biz: BusinessProfile): void {
    const f = this.packageForm;

    if (
      !f.packageTypeID || !f.name.trim() ||
      f.price == null || f.availableQuantity == null ||
      !f.pickupStart || !f.pickupEnd
    ) {
      this.packageFormError = 'Type, name, price, quantity and both pickup times are required.';
      return;
    }

    const start = new Date(f.pickupStart); // datetime-local is interpreted as local time
    const end = new Date(f.pickupEnd);

    if (end <= start) {
      this.packageFormError = 'Pickup end must be after pickup start.';
      return;
    }
    if (end <= new Date()) {
      this.packageFormError = 'Pickup end must be in the future.';
      return;
    }

    this.packageFormError = null;
    this.savingPackage = true;

    this.packageService
      .createPackage({
        businessID: biz.id,
        packageTypeID: f.packageTypeID,
        name: f.name.trim(),
        description: f.description.trim() || null,
        price: f.price,
        availableQuantity: f.availableQuantity,
        pickupStart: start.toISOString(), // UTC, as the API compares against UtcNow
        pickupEnd: end.toISOString(),
        imageURL: f.imageURL.trim() || null,
      })
      .subscribe({
        next: (created) => {
          this.savingPackage = false;
          this.packageFormBusinessId = null;
          this.packageForm = emptyPackageForm();
          this.successMessage = `"${created.name}" was added to ${biz.name}. It now shows on the Packages page.`;
          this.cdr.detectChanges();
        },
        error: (err: HttpErrorResponse) => {
          this.savingPackage = false;
          this.packageFormError = this.extractError(err, 'Could not add the package.');
          this.cdr.detectChanges();
        },
      });
  }

  private extractError(err: HttpErrorResponse, fallback: string): string {
    if (err.status === 403) {
      return 'Your account is not allowed to do this. Only business accounts can.';
    }
    const body = err.error;
    if (body?.message) return body.message;
    if (body?.errors) {
      return (Object.values(body.errors) as string[][]).flat().join(' ');
    }
    return fallback;
  }
}