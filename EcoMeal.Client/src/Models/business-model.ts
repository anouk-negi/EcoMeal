export interface Business {
  id: string;
  name?: string | null;
  description?: string | null;
  address?: string | null;
  imageURL?: string | null;
  businessTypeID: string;
  businessTypeName?: string | null;
  latitude?: number | null;
  longitude?: number | null;
  availablePackages?: number;
}

export interface BusinessFilters {
  search?: string;
  businessTypeId?: string;
  onlyAvailable?: boolean;
}