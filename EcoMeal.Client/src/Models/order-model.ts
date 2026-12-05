import { OrderPackageItem } from "./order-package-model";

export interface Order {
  id: string;
  userID: string;
  customerName?: string;
  customerEmail?: string;
  businessID: string;
  businessName?: string;
  businessAddress?: string;
  statusID: string;
  statusName?: string;
  totalQuantity: number;
  totalPrice: number;
  packages: OrderPackageItem[];
}