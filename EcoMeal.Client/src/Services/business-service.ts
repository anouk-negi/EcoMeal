import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Business, BusinessFilters } from '../Models/business-model';
import { LookupItem } from '../Models/lookup-model';
import { catchError, Observable, throwError } from 'rxjs';
import { API_BASE_URL } from '../app/api-config';
import { CreateBusinessRequest } from '../Models/create-business-model';

@Injectable({
  providedIn: 'root'
})
export class BusinessService {
  private apiUrl = `${API_BASE_URL}/businesses`;

  constructor(private http: HttpClient) {}

  getBusinesses(filters?: BusinessFilters): Observable<Business[]> {
    let params = new HttpParams();

    if (filters?.search?.trim()) {
      params = params.set('search', filters.search.trim());
    }
    if (filters?.businessTypeId) {
      params = params.set('businessTypeId', filters.businessTypeId);
    }
    if (filters?.onlyAvailable) {
      params = params.set('hasAvailablePackages', 'true');
    }

    return this.http.get<Business[]>(this.apiUrl, { params }).pipe(
      catchError((error) => {
        console.error('Error fetching businesses:', error);
        return throwError(() => error);
      })
    );
  }

  getBusinessTypes(): Observable<LookupItem[]> {
    return this.http.get<LookupItem[]>(`${this.apiUrl}/types`);
  }

  getBusinessById(id: string): Observable<Business> {
    return this.http.get<Business>(`${this.apiUrl}/${id}`);
  }

  createBusiness(payload: CreateBusinessRequest): Observable<Business> {
    return this.http.post<Business>(this.apiUrl, payload);
  }

  updateBusiness(id: string, payload: CreateBusinessRequest): Observable<Business> {
    return this.http.put<Business>(`${this.apiUrl}/${id}`, payload);
  }

  deleteBusiness(id: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
  }