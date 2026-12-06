import {
  AfterViewInit, ChangeDetectorRef, Component, ElementRef, NgZone, OnDestroy, OnInit, ViewChild, inject,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import * as L from 'leaflet';
import { Subject, Subscription, catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { BusinessService } from '../../Services/business-service';
import { Business } from '../../Models/business-model';
import { LookupItem } from '../../Models/lookup-model';

const DEFAULT_CENTER: L.LatLngTuple = [45.7489, 21.2087]; // map centre when nothing to show
const MARKER_STYLE: L.CircleMarkerOptions = {
  radius: 10, color: '#ffffff', weight: 2, fillColor: '#15803d', fillOpacity: 1,
};
const ACTIVE_STYLE: L.CircleMarkerOptions = {
  radius: 14, color: '#ffffff', weight: 3, fillColor: '#1f2937', fillOpacity: 1,
};

@Component({
  selector: 'app-businesses',
  standalone: true,
  imports: [CommonModule, FormsModule],
  styleUrl: './businesses.css',
  templateUrl: './businesses.html',
})
export class Businesses implements OnInit, AfterViewInit, OnDestroy {
  private readonly businessService = inject(BusinessService);
  private readonly router = inject(Router);
  private readonly zone = inject(NgZone);
  private readonly cdr = inject(ChangeDetectorRef);


  @ViewChild('mapEl') mapEl!: ElementRef<HTMLDivElement>;

  businesses: Business[] = [];
  businessTypes: LookupItem[] = [];
  loading = true;

  // filters
  search = '';
  selectedTypeId = '';
  onlyAvailable = false;

  // marker / card highlighting
  hoverId: string | null = null;
  selectedId: string | null = null;

  private map?: L.Map;
  private readonly markerLayer = L.layerGroup();
  private readonly markers = new Map<string, L.CircleMarker>();
  private readonly query$ = new Subject<void>();
  private readonly sub = new Subscription();

  get hasFilters(): boolean {
    return !!this.search.trim() || !!this.selectedTypeId || this.onlyAvailable;
  }

  get withoutLocation(): number {
    return this.businesses.filter((b) => b.latitude == null || b.longitude == null).length;
  }

  ngOnInit(): void {
    this.sub.add(
    this.businessService.getBusinessTypes().subscribe({
      next: (types) => {
        this.businessTypes = types;
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Failed to load business types', err),
    })
  );

    // One pipeline for every filter change: debounce, cancel stale requests, reload
    this.sub.add(
      this.query$
        .pipe(
          debounceTime(250),
          tap(() => (this.loading = true)),
          switchMap(() =>
            this.businessService
              .getBusinesses({
                search: this.search,
                businessTypeId: this.selectedTypeId,
                onlyAvailable: this.onlyAvailable,
              })
              .pipe(
                catchError((err) => {
                  console.error('Failed to load businesses', err);
                  return of([] as Business[]);
                })
              )
          )
        )
        .subscribe((data) => {
          this.businesses = Array.isArray(data) ? data : [];
          this.loading = false;
          this.cdr.detectChanges(); // paint the list first

          try {
            this.renderMarkers();
          } catch (e) {
            console.error('Map error', e); // a map problem can no longer block the list
          }
        })
    );
  }

  ngAfterViewInit(): void {
    this.initMap();
    this.query$.next(); // first load, after the map exists
  }

  ngOnDestroy(): void {
    this.sub.unsubscribe();
    this.map?.remove();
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
    this.selectedTypeId = '';
    this.onlyAvailable = false;
    this.query$.next();
  }

  // ---------- navigation ----------
  openDetails(id: string): void {
    this.router.navigate(['/business', id]);
  }

  // ---------- card <-> map interaction ----------
  setHover(id: string | null): void {
    this.hoverId = id;
    this.applyMarkerStyles();
  }

  showOnMap(business: Business, event: Event): void {
    event.stopPropagation(); // don't open the details page
    const marker = this.markers.get(business.id);
    if (!marker || !this.map) return;

    this.selectedId = business.id;
    this.zone.runOutsideAngular(() => {
      this.map!.flyTo(marker.getLatLng(), 16, { duration: 0.6 });
      marker.openPopup();
    });
    this.applyMarkerStyles();
    this.mapEl.nativeElement.scrollIntoView({ behavior: 'smooth', block: 'center' });
  }

  // ---------- Leaflet ----------
  private initMap(): void {
    // Leaflet attaches lots of mouse listeners; keep them out of Angular's change detection
    this.zone.runOutsideAngular(() => {
      this.map = L.map(this.mapEl.nativeElement, { center: DEFAULT_CENTER, zoom: 12 });

      L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution:
          '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
      }).addTo(this.map);

      this.markerLayer.addTo(this.map);
    });
  }

  private renderMarkers(): void {
    if (!this.map) return;

    this.selectedId = null;

    this.zone.runOutsideAngular(() => {
      this.markerLayer.clearLayers();
      this.markers.clear();

      const points: L.LatLngTuple[] = [];

      for (const b of this.businesses) {
        if (b.latitude == null || b.longitude == null) continue;

        const latlng: L.LatLngTuple = [b.latitude, b.longitude];
        const marker = L.circleMarker(latlng, MARKER_STYLE).bindPopup(this.buildPopup(b));

        marker.on('click', () =>
          this.zone.run(() => {
            this.selectedId = b.id;
            this.applyMarkerStyles();
          })
        );

        marker.addTo(this.markerLayer);
        this.markers.set(b.id, marker);
        points.push(latlng);
      }

      if (points.length === 0) {
        this.map!.setView(DEFAULT_CENTER, 12);
      } else if (points.length === 1) {
        this.map!.setView(points[0], 15);
      } else {
        this.map!.fitBounds(L.latLngBounds(points), { padding: [40, 40], maxZoom: 16 });
      }
    });
  }

  private applyMarkerStyles(): void {
    this.markers.forEach((marker, id) => {
      const active = id === this.hoverId || id === this.selectedId;
      marker.setStyle(active ? ACTIVE_STYLE : MARKER_STYLE);
      if (active) marker.bringToFront();
    });
  }

  // Built with DOM APIs (textContent), never innerHTML, so business names can't inject HTML
  private buildPopup(b: Business): HTMLElement {
    const root = document.createElement('div');
    root.className = 'eco-map-popup';

    const title = document.createElement('strong');
    title.textContent = b.name ?? 'Business';
    root.appendChild(title);

    if (b.businessTypeName) {
      const type = document.createElement('span');
      type.className = 'muted';
      type.textContent = b.businessTypeName;
      root.appendChild(type);
    }

    if (b.address) {
      const address = document.createElement('span');
      address.textContent = b.address;
      root.appendChild(address);
    }

    const count = document.createElement('span');
    count.className = 'muted';
    count.textContent = `${b.availablePackages ?? 0} package(s) available`;
    root.appendChild(count);

    const button = document.createElement('button');
    button.type = 'button';
    button.textContent = 'View details';
    button.addEventListener('click', () => this.zone.run(() => this.openDetails(b.id)));
    root.appendChild(button);

    return root;
  }
}