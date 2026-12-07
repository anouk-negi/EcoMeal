export interface CreatePackageRequest {
  businessID: string;
  packageTypeID: string;
  name: string;
  description?: string | null;
  price: number;
  availableQuantity: number;
  pickupStart: string;
  pickupEnd: string;
  imageURL?: string | null;
}