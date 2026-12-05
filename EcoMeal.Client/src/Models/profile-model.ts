import { Order } from "./order-model";

export interface BusinessProfile {
  id: string;
  name?: string;
  description?: string;
  address?: string;
  imageURL?: string;
  pendingOrders: Order[];
  pastOrders: Order[];
}

export interface ProfileData {
  userID: string;
  name?: string;
  email?: string;
  roleName?: string;
  customerPastOrders: Order[];
  businesses: BusinessProfile[];
}