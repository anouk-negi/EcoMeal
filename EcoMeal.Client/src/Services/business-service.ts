import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Business } from '../Models/business-model';
import { catchError, Observable, of, throwError } from 'rxjs';
import { API_BASE_URL } from '../app/api-config';

@Injectable({
  providedIn: 'root'
})
export class BusinessService {
    private apiUrl = `${API_BASE_URL}/businesses`;
    
    constructor(private http: HttpClient) {}
    
    getBusinesses(): Observable<any>{
        return this.http.get(this.apiUrl).pipe(
            catchError(error => {
                console.error('Error fetching businesses:', error);
                return throwError(() => error);
            })
        );
    }

    getBusinessById(id: string): Observable<Business> {
    return this.http.get<Business>(`${this.apiUrl}/${id}`);
}
}

