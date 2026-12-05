import { API_BASE_URL } from '../app/api-config';
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { AddPackageToCartRequest } from '../Models/add-to-card-request-model';
import { Order } from '../Models/order-model';
import { UpdateOrderPackageQuantityRequest } from '../Models/update-package-quantity-request-model';

@Injectable({
  providedIn: 'root'
})
export class OrderService {
  private readonly apiUrl = `${API_BASE_URL}/orders`;

  private cartOrdersSubject = new BehaviorSubject<Order[]>([]);
  public cartOrders$ = this.cartOrdersSubject.asObservable();

  constructor(private http: HttpClient) {}

  clearCart(): void {
    this.cartOrdersSubject.next([]);
  }

  loadCart(): Observable<Order[]> {
    return this.http.get<Order[]>(`${this.apiUrl}/cart`).pipe(
      tap((orders) => this.cartOrdersSubject.next(orders))
    );
  }

  getOrderHistory(): Observable<Order[]> {
    return this.http.get<Order[]>(`${this.apiUrl}/my`);
  }

  addPackageToCart(payload: AddPackageToCartRequest): Observable<Order> {
     return this.http.post<Order>(this.apiUrl, payload).pipe( 
      tap(() => this.loadCart().subscribe())
    );
  }

  updatePackageQuantity(payload: UpdateOrderPackageQuantityRequest): Observable<Order> {
    return this.http.patch<Order>(`${this.apiUrl}/package-quantity`, payload).pipe(
      tap(() => this.loadCart().subscribe())
    );
  }

  placeOrder(orderId: string): Observable<Order> {
    return this.http.post<Order>(`${this.apiUrl}/${orderId}/place`, {}).pipe(
      tap(() => this.loadCart().subscribe())
    );
  }

  cancelOrder(orderId: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${orderId}`).pipe(
      tap(() => this.loadCart().subscribe())
    );
  }

  completeOrder(orderId: string): Observable<Order> {
    return this.http.post<Order>(`${this.apiUrl}/${orderId}/complete`, {});
  }
}