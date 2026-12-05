export interface AddPackageToCartRequest {
  orderID?: string;
  userID?: string;
  packageID: string;
  quantity: number;
}