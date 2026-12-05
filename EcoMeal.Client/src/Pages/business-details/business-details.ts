import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Business } from '../../Models/business-model';
import { PackageModel } from '../../Models/package-model';
import { BusinessService } from '../../Services/business-service';
import { PackageService } from '../../Services/package-service';

@Component({
  selector: 'app-business-details',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './business-details.html',
  styleUrl: './business-details.css',
})
export class BusinessDetailsPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly businessService = inject(BusinessService);
  private readonly packageService = inject(PackageService);
  private readonly cdr = inject(ChangeDetectorRef);

  business: Business | null = null;
  packages: PackageModel[] = [];
  isLoading = true;
  notFound = false;
  packagesLoading = true;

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
    this.packagesLoading = true;
    this.packages = [];

    this.businessService.getBusinessById(id).subscribe({
      next: (business) => {
        this.business = business;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.business = null;
        this.notFound = true;
        this.isLoading = false;
        this.packagesLoading = false;
        this.cdr.detectChanges();
      },
    });

    this.packageService.getPackages({ businessId: id, onlyAvailable: true }).subscribe({
      next: (packages) => {
        this.packages = packages ?? [];
        this.packagesLoading = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.packages = [];
        this.packagesLoading = false;
        this.cdr.detectChanges();
      },
    });
  }

  openPackage(id: string): void {
    this.router.navigate(['/packages', id]);
  }
}