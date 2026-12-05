export interface OrderPackageItem {
  orderID: string;
  packageID: string;
  packageName?: string;
  imageURL?: string;
  unitPrice: number;
  quantity: number;
  availableStock: number;
}