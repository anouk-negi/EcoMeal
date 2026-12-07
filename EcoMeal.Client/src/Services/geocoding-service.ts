import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';

export interface GeoPoint {
  lat: number;
  lng: number;
}

@Injectable({ providedIn: 'root' })
export class GeocodingService {
  private readonly http = inject(HttpClient);

  geocode(address: string): Observable<GeoPoint | null> {
    const params = new HttpParams()
      .set('format', 'json')
      .set('limit', '1')
      .set('q', address);

    return this.http
      .get<{ lat: string; lon: string }[]>('https://nominatim.openstreetmap.org/search', { params })
      .pipe(
        map((results) =>
          results.length
            ? { lat: parseFloat(results[0].lat), lng: parseFloat(results[0].lon) }
            : null
        )
      );
  }
}